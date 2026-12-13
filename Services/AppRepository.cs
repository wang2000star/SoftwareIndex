using System.Reflection;
using SoftIndex.Models;

namespace SoftIndex.Services;

public sealed class AppRepository
{
    private readonly DataStore _store;
    private readonly Func<CancellationToken, List<RegistryAppInfo>?> _scanRegistry;
    private readonly Func<CancellationToken, Task<InventoryResult>> _scanInventory;
    private ScanSources? _sources;
    private Dictionary<string, string>? _lastMigration;
    private bool _pendingSettingsSave;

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
            Apps = (cache.Apps ?? []).Where(app => app is not null && app.Name is not null &&
                app.LaunchTarget is not null && app.Arguments is not null && app.LaunchKind is not null).ToList();
            CachedAt = cache.ScannedAt;
            _sources = cache.Sources;
            if (cache.SettingsRedirects is { Count: > 0 } redirects)
            {
                var active = Apps.Select(app => app.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var valid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var (from, to) in redirects)
                {
                    if (!active.Contains(from) && !string.IsNullOrEmpty(to) && active.Contains(to))
                        valid[from] = to;
                }
                _lastMigration = valid;
                if (MigratedSettings(valid) is { } recovered)
                {
                    Settings = recovered;
                    _pendingSettingsSave = true;
                }
            }
        }

        var refreshMetadata = _sources is null || cache?.IndexedBy != AppVersion;
        foreach (var app in Apps)
        {
            // A missing optional field in an older cache must not discard a valid launch identity.
            app.Aliases ??= [];
            app.Publisher ??= "";
            app.Version ??= "";
            app.InstallPath ??= "";
            app.ExePath ??= "";
            app.EpicLaunchTarget ??= "";
            app.ProductName ??= "";
            if (refreshMetadata || app.GameGenres is null || app.CategoryReviewReason is null ||
                string.IsNullOrWhiteSpace(app.Id) || string.IsNullOrEmpty(app.SearchKey))
            {
                // Refresh legacy classifications before applying the user's saved overrides.
                AppEnricher.Enrich(app);
            }
            AppEnricher.EnsureEnglishDescription(app);
            ApplyCategoryOverride(app);
        }
    }

    public List<AppEntry> Apps { get; private set; } = new();
    public AppSettings Settings { get; private set; }
    public DateTime? CachedAt { get; private set; }
    public bool IsScanning { get; private set; }
    private LocalizedText? ScanError { get; set; }
    public string? LastError => ScanError?.Chinese;
    public string Language => AppLanguage.Resolve(Settings.Language);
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
        ScanError = null;

        try
        {
            progress?.Report(new ScanProgress("registry", new("正在读取已安装软件…", "Reading installed apps…"), 5));
            var registry = await Task.Run(() => _scanRegistry(cancellationToken), cancellationToken);

            progress?.Report(new ScanProgress("startmenu", new("正在整理开始菜单与商店应用…", "Reading Start menu and Microsoft Store apps…"), 26));
            var inventory = await _scanInventory(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var missing = new List<LocalizedText>();
            if (registry is null) missing.Add(new("注册表", "registry"));
            if (inventory.Shortcuts is null) missing.Add(new("开始菜单", "Start menu"));
            if (inventory.StartApps is null) missing.Add(new("商店应用", "Microsoft Store apps"));

            if (missing.Count > 0)
            {
                ScanError = new($"本次扫描未完成（{string.Join("、", missing.Select(item => item.Chinese))}）。",
                    $"Scan incomplete ({string.Join(", ", missing.Select(item => item.English))}).");
                if (_sources is not null || Apps.Count > 0)
                {
                    ScanError = new(ScanError.Chinese + "已保留可用的上次结果。",
                        ScanError.English + " Available results from the previous scan were kept.");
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

            progress?.Report(new ScanProgress("merge", new("正在合并重复项目并分类…", "Merging and categorizing apps…"), 48));
            var merged = await Task.Run(() => AppMerger.Merge(sources), cancellationToken);

            progress?.Report(new ScanProgress("icons", new("正在提取应用图标…", "Extracting app icons…"), 58));
            await Task.Run(() =>
                IconService.EnsureIcons(merged, _store.IconsDirectory, progress, cancellationToken),
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var scannedAt = missing.Count == 0 ? DateTime.Now : CachedAt;
            var cache = new CacheDocument
            {
                IndexedBy = AppVersion, ScannedAt = scannedAt, Apps = merged, Sources = sources,
                SettingsRedirects = _lastMigration,
            };
            var redirects = AppIdentity.GetRedirects(Apps, merged);
            if ((_store.SettingsReadBlocked && Apps.Count > 0) || (_pendingSettingsSave && !TrySaveSettings(Settings)))
            {
                ScanError = MigrationError;
                return;
            }
            if (MigratedSettings(redirects) is { } migrated)
            {
                var savedIds = Settings.Favorites.Keys.Concat(Settings.CategoryOverrides.Keys)
                    .Concat(Settings.Recent.Select(item => item.Id)).ToHashSet(StringComparer.OrdinalIgnoreCase);
                cache.SettingsRedirects = redirects.Where(pair => savedIds.Contains(pair.Key))
                    .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
                if (!_store.SaveMigratedIndex(cache, migrated))
                {
                    ScanError = MigrationError;
                    return;
                }
                Settings = migrated;
                _lastMigration = cache.SettingsRedirects;
            }
            else if (!_store.SaveCache(cache))
            {
                ScanError = ScanError is null
                    ? new("扫描结果未能保存，下次启动将重新扫描。", "Scan results could not be saved. The app will scan again on startup.")
                    : new(ScanError.Chinese + " 本次结果未能保存。", ScanError.English + " New results could not be saved.");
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
            ScanError = ToFriendlyError(ex);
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
            return new LaunchResult(false, new("没有找到这个应用，请重新扫描。", "This app could not be found. Scan again and retry."));
        }

        var result = LaunchService.Launch(app);
        if (result.Ok && !RecordRecent(app.Id))
        {
            return result with { Warning = new("应用已启动，但未能保存最近使用记录。", "The app opened, but its recent activity could not be saved.") };
        }
        return result;
    }

    public LaunchResult OpenFolder(string id)
    {
        var app = Find(id);
        return app is null
            ? new LaunchResult(false, new("没有找到这个应用，请重新扫描。", "This app could not be found. Scan again and retry."))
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

    public bool SetLanguage(string language)
    {
        if (!AppLanguage.IsPreference(language)) return false;
        if (language == Settings.Language) return true;

        var next = CopySettings();
        next.Language = language;
        return TrySaveSettings(next);
    }

    private AppSettings CopySettings() => new()
    {
        Favorites = new Dictionary<string, bool>(Settings.Favorites, StringComparer.OrdinalIgnoreCase),
        CategoryOverrides = new Dictionary<string, string>(Settings.CategoryOverrides, StringComparer.OrdinalIgnoreCase),
        Recent = new List<RecentApp>(Settings.Recent),
        Sort = Settings.Sort,
        Language = Settings.Language,
    };

    private bool TrySaveSettings(AppSettings settings)
    {
        if (!_store.SaveSettings(settings))
        {
            return false;
        }

        Settings = settings;
        _pendingSettingsSave = false;
        return true;
    }

    private static readonly LocalizedText MigrationError = new(
        "无法同时保存应用设置和扫描结果，已保留上次索引。请检查数据目录后重新扫描。",
        "Could not save both settings and scan results. The previous index was kept. Check the data folder and scan again.");

    private AppSettings? MigratedSettings(Dictionary<string, string> redirects)
    {
        if (!Settings.Favorites.Keys.Any(redirects.ContainsKey) &&
            !Settings.CategoryOverrides.Keys.Any(redirects.ContainsKey) &&
            !Settings.Recent.Any(item => redirects.ContainsKey(item.Id)))
        {
            return null;
        }

        var next = CopySettings();
        foreach (var (oldId, currentId) in redirects)
        {
            if (next.Favorites.Remove(oldId, out var favorite) && favorite)
            {
                next.Favorites[currentId] = true;
            }
            if (next.CategoryOverrides.Remove(oldId, out var category))
            {
                next.CategoryOverrides.TryAdd(currentId, category);
            }
        }
        next.Recent = next.Recent
            .Select(item => redirects.TryGetValue(item.Id, out var currentId)
                ? new RecentApp { Id = currentId, UsedAt = item.UsedAt }
                : item)
            .OrderByDescending(item => item.UsedAt)
            .DistinctBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return next;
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
            language = Language,
            error = ScanError?.For(Language),
            settingsWarning = _store.SettingsWarning?.For(Language),
            appVersion = AppVersion,
            dataPath = DataPath,
            portable = IsPortable,
            categories = CategoryCatalog.All,
            gameGenres = GameCatalog.Genres,
        };
    }

    private void ApplyCategoryOverride(AppEntry app)
    {
        if (Settings.CategoryOverrides.TryGetValue(app.Id, out var category) &&
            CategoryCatalog.Exists(category))
        {
            // Keep app-specific descriptions, but replace generic text from a rejected category.
            if (category != app.Category && (app.Description == KnowledgeBase.CategoryFallback(app.Category).Chinese ||
                app.CategoryReviewReason == "storeOnly"))
            {
                var description = KnowledgeBase.CategoryFallback(category);
                app.Description = description.Chinese;
                app.EnglishDescription = description.English;
            }
            app.Category = category;
            AppEnricher.RecalculateSearch(app);
        }
    }

    private static LocalizedText ToFriendlyError(Exception ex)
    {
        if (ex is UnauthorizedAccessException)
        {
            return new("部分目录没有读取权限，索引可能不完整。", "Some folders could not be read. The index may be incomplete.");
        }
        if (ex is IOException)
        {
            return new("读取软件信息时遇到问题，请稍后重试。", "There was a problem reading app information. Try again later.");
        }
        return new("扫描时遇到问题：" + ex.Message, "Scan error: " + ex.Message);
    }
}
