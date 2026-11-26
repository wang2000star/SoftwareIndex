using System.Reflection;
using SoftIndex.Models;

namespace SoftIndex.Services;

public sealed class AppRepository
{
    private readonly DataStore _store = new();
    private readonly object _sync = new();

    public AppRepository()
    {
        Settings = _store.LoadSettings();
        var cache = _store.LoadCache();
        if (cache is not null)
        {
            Apps = cache.Apps ?? new List<AppEntry>();
            CachedAt = cache.ScannedAt;
        }

        foreach (var app in Apps)
        {
            app.Aliases ??= new List<string>();
            if (string.IsNullOrWhiteSpace(app.Id))
            {
                app.Id = AppIdentity.CreateId(app);
            }
            ApplyCategoryOverride(app);
            AppEnricher.RecalculateSearch(app);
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
    public string AppVersion =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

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
            var registry = await Task.Run(RegistryScanner.Scan, cancellationToken);

            progress?.Report(new ScanProgress("startmenu", "正在整理开始菜单与商店应用…", 26));
            var inventory = await Task.Run(WindowsInventoryScanner.Scan, cancellationToken);

            progress?.Report(new ScanProgress("merge", "正在合并重复项目并分类…", 48));
            var merged = await Task.Run(() => AppMerger.Merge(registry, inventory), cancellationToken);

            foreach (var app in merged)
            {
                ApplyCategoryOverride(app);
            }

            progress?.Report(new ScanProgress("icons", "正在提取应用图标…", 58));
            await Task.Run(() =>
                IconService.EnsureIcons(merged, _store.IconsDirectory, progress, cancellationToken),
                cancellationToken);

            lock (_sync)
            {
                Apps = merged;
                CachedAt = DateTime.Now;
                _store.SaveCache(new CacheDocument
                {
                    Version = 1,
                    ScannedAt = CachedAt.Value,
                    Apps = Apps,
                });
                _store.SaveSettings(Settings);
            }

            progress?.Report(new ScanProgress("done", "整理完成", 100));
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
        if (result.Ok)
        {
            RecordRecent(app.Id);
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

    public void RecordRecent(string id)
    {
        Settings.Recent.RemoveAll(r => r.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        Settings.Recent.Insert(0, new RecentApp { Id = id, UsedAt = DateTime.UtcNow });
        if (Settings.Recent.Count > 24)
        {
            Settings.Recent.RemoveRange(24, Settings.Recent.Count - 24);
        }
        _store.SaveSettings(Settings);
    }

    public bool ToggleFavorite(string id, bool favorite)
    {
        if (favorite)
        {
            Settings.Favorites[id] = true;
        }
        else
        {
            Settings.Favorites.Remove(id);
        }
        _store.SaveSettings(Settings);
        return favorite;
    }

    public AppEntry? SetCategory(string id, string category)
    {
        var app = Find(id);
        if (app is null)
        {
            return null;
        }

        if (category.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(category))
        {
            Settings.CategoryOverrides.Remove(id);
            AppEnricher.Enrich(app);
        }
        else if (CategoryCatalog.Exists(category))
        {
            Settings.CategoryOverrides[id] = category;
            app.Category = category;
            AppEnricher.RecalculateSearch(app);
        }
        else
        {
            return null;
        }

        _store.SaveSettings(Settings);
        _store.SaveCache(new CacheDocument
        {
            Version = 1,
            ScannedAt = CachedAt ?? DateTime.Now,
            Apps = Apps,
        });
        return app;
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
