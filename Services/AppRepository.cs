using System.Reflection;
using SoftIndex.Models;

namespace SoftIndex.Services;

public sealed class AppRepository
{
    private readonly DataStore _store;
    private readonly Func<CancellationToken, List<RegistryAppInfo>?> _scanRegistry;
    private readonly Func<CancellationToken, Task<InventoryResult>> _scanInventory;
    private ScanSources? _sources;

    public AppRepository() : this(new DataStore(), RegistryScanner.Scan, WindowsInventoryScanner.ScanAsync)
    {
    }

    internal AppRepository(DataStore store, Func<CancellationToken, List<RegistryAppInfo>?> scanRegistry,
        Func<CancellationToken, Task<InventoryResult>> scanInventory)
    {
        _store = store;
        _scanRegistry = scanRegistry;
        _scanInventory = scanInventory;

        Settings = _store.LoadSettings();
        var cache = _store.LoadCache();
        if (cache is not null)
        {
            Apps = (cache.Apps ?? []).Where(app => app is not null).ToList();
            CachedAt = cache.ScannedAt;
            _sources = cache.Sources;
        }

        foreach (var app in Apps)
        {
            app.Aliases ??= [];
            if (_sources is null)
            {
                // Version 1.0.0 wrote category overrides into the cache as well as settings.
                AppEnricher.Enrich(app);
            }
            ApplyCategoryOverride(app);
        }
    }

    public List<AppEntry> Apps { get; private set; } = new();
    public AppSettings Settings { get; private set; }
    public DateTime? CachedAt { get; private set; }
    public bool IsScanning { get; private set; }
    public string? LastError { get; private set; }
    public string DataPath => _store.RootDirectory;
    public string IconsDirectory => _store.IconsDirectory;
    public string WebViewDataDirectory => _store.WebViewDataDirectory;
    public bool IsPortable => _store.IsPortable;
    public static string AppVersion =>
        typeof(AppRepository).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split('+', 2)[0]
        ?? typeof(AppRepository).Assembly.GetName().Version?.ToString(3)
        ?? "未知";

    public async Task RefreshAsync(IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        if (IsScanning)
        {
            return;
        }

        IsScanning = true;
        LastError = null;

        try
        {
            progress?.Report(new ScanProgress("registry", "正在读取已安装软件…", 5));
            var registry = await Task.Run(() => _scanRegistry(cancellationToken), cancellationToken);

            progress?.Report(new ScanProgress("startmenu", "正在整理开始菜单与商店应用…", 26));
            var inventory = await _scanInventory(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var missing = new List<string>();
            if (registry is null) missing.Add("注册表");
            if (inventory.Shortcuts is null) missing.Add("开始菜单");
            if (inventory.StartApps is null) missing.Add("商店应用");

            if (missing.Count > 0)
            {
                LastError = $"本次扫描未完成（{string.Join("、", missing)}）。";
                if (_sources is not null || Apps.Count > 0)
                {
                    LastError += "已保留可用的上次结果。";
                }
                // Older releases saved only the merged index. Keep it until a complete scan can replace it.
                if (missing.Count == 3 || (_sources is null && Apps.Count > 0))
                {
                    return;
                }
            }

            var sources = new ScanSources
            {
                Registry = registry ?? _sources?.Registry,
                Shortcuts = inventory.Shortcuts ?? _sources?.Shortcuts,
                StartApps = inventory.StartApps ?? _sources?.StartApps,
            };

            progress?.Report(new ScanProgress("merge", "正在合并重复项目并分类…", 48));
            var merged = await Task.Run(() => AppMerger.Merge(sources), cancellationToken);

            progress?.Report(new ScanProgress("icons", "正在提取应用图标…", 58));
            await Task.Run(() =>
                IconService.EnsureIcons(merged, _store.IconsDirectory, progress, cancellationToken),
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var scannedAt = missing.Count == 0 ? DateTime.Now : CachedAt;
            if (!_store.SaveCache(new CacheDocument { ScannedAt = scannedAt, Apps = merged, Sources = sources }))
            {
                LastError = LastError is null ? "扫描结果未能保存，下次启动将重新扫描。" :
                    LastError + " 本次结果未能保存。";
            }

            // Apply the latest overrides after awaiting icon extraction. The saved index keeps automatic categories.
            foreach (var app in merged)
            {
                ApplyCategoryOverride(app);
            }

            _sources = sources;
            Apps = merged;
            CachedAt = scannedAt;
        }
        catch (OperationCanceledException)
        {
            // Closing the app cancels the scan.
        }
        catch (Exception ex)
        {
            LastError = ToFriendlyError(ex);
        }
        finally
        {
            IsScanning = false;
        }
    }

    public AppEntry? Find(string id)
    {
        return Apps.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    }

    public LaunchResult Launch(string id)
    {
        var app = Find(id);
        if (app is null)
        {
            return new LaunchResult(false, "没有找到这个应用，请重新扫描。");
        }

        var result = LaunchService.Launch(app);
        if (result.Ok && !RecordRecent(app.Id))
        {
            return result with { Warning = "应用已启动，但未能保存最近使用记录。" };
        }
        return result;
    }

    public LaunchResult OpenFolder(string id)
    {
        var app = Find(id);
        return app is null
            ? new LaunchResult(false, "没有找到这个应用，请重新扫描。")
            : LaunchService.OpenFolder(app);
    }

    private bool RecordRecent(string id)
    {
        var next = CopySettings();
        next.Recent.RemoveAll(item => item.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        next.Recent.Insert(0, new RecentApp { Id = id, UsedAt = DateTime.UtcNow });
        next.Recent = next.Recent.Take(24).ToList();
        return TrySaveSettings(next);
    }

    public bool ToggleFavorite(string id, bool favorite)
    {
        if (Find(id) is null)
        {
            return false;
        }

        var next = CopySettings();
        if (favorite)
        {
            next.Favorites[id] = true;
        }
        else
        {
            next.Favorites.Remove(id);
        }
        return TrySaveSettings(next);
    }

    public AppEntry? SetCategory(string id, string category)
    {
        var app = Find(id);
        var useAutomaticCategory = string.IsNullOrWhiteSpace(category) ||
            category.Equals("auto", StringComparison.OrdinalIgnoreCase);
        if (app is null || (!useAutomaticCategory && !CategoryCatalog.Exists(category)))
        {
            return null;
        }

        var next = CopySettings();
        if (useAutomaticCategory)
        {
            next.CategoryOverrides.Remove(id);
        }
        else
        {
            next.CategoryOverrides[id] = category;
        }

        if (!TrySaveSettings(next))
        {
            return null;
        }

        if (useAutomaticCategory)
        {
            AppEnricher.Enrich(app);
        }
        else
        {
            ApplyCategoryOverride(app);
        }
        return app;
    }

    private AppSettings CopySettings() => new()
    {
        Favorites = new Dictionary<string, bool>(Settings.Favorites, StringComparer.OrdinalIgnoreCase),
        CategoryOverrides = new Dictionary<string, string>(Settings.CategoryOverrides, StringComparer.OrdinalIgnoreCase),
        Recent = new List<RecentApp>(Settings.Recent),
        Sort = Settings.Sort,
    };

    private bool TrySaveSettings(AppSettings settings)
    {
        if (!_store.SaveSettings(settings))
        {
            return false;
        }

        Settings = settings;
        return true;
    }

    public object BuildState()
    {
        return new
        {
            type = "state",
            apps = Apps,
            settings = Settings,
            scanning = IsScanning,
            cachedAt = CachedAt,
            error = LastError,
            settingsWarning = _store.SettingsLoadWarning,
            appVersion = AppVersion,
            dataPath = DataPath,
            portable = IsPortable,
            categories = CategoryCatalog.All,
        };
    }

    private void ApplyCategoryOverride(AppEntry app)
    {
        if (Settings.CategoryOverrides.TryGetValue(app.Id, out var category) &&
            CategoryCatalog.Exists(category))
        {
            app.Category = category;
            AppEnricher.RecalculateSearch(app);
        }
    }

    private static string ToFriendlyError(Exception ex)
    {
        if (ex is UnauthorizedAccessException)
        {
            return "部分目录没有读取权限，索引可能不完整。";
        }
        if (ex is IOException)
        {
            return "读取软件信息时遇到问题，请稍后重试。";
        }
        return "扫描时遇到问题：" + ex.Message;
    }
}
