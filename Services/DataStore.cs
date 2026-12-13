using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using SoftIndex.Models;

namespace SoftIndex.Services;

public sealed class DataStore
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly Encoding Utf8WithoutBom = new UTF8Encoding(false);

    private bool _settingsReadBlocked;
    private bool _preserveUnreadableSettings;

    public DataStore() : this(TryPreparePortableRoot())
    {
    }

    internal DataStore(string? portableRoot)
    {
        RootDirectory = portableRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SoftIndex");
        IsPortable = portableRoot is not null;
        IconsDirectory = Path.Combine(RootDirectory, "icons");
        WebViewDataDirectory = Path.Combine(RootDirectory, "WebView2");
        CachePath = Path.Combine(RootDirectory, "apps.json");
        SettingsPath = Path.Combine(RootDirectory, "settings.json");
        Directory.CreateDirectory(IconsDirectory);
    }

    public string RootDirectory { get; }
    public bool IsPortable { get; }
    public string IconsDirectory { get; }
    public string WebViewDataDirectory { get; }
    public string CachePath { get; }
    public string SettingsPath { get; }
    public LocalizedText? SettingsWarning { get; private set; }
    internal bool SettingsReadBlocked => _settingsReadBlocked;
    public string? SettingsLoadWarning => SettingsWarning?.Chinese;

    public CacheDocument? LoadCache()
    {
        try
        {
            var cache = JsonSerializer.Deserialize<CacheDocument>(File.ReadAllText(CachePath), _jsonOptions);
            return cache?.Version == 1 ? cache : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public bool SaveCache(CacheDocument cache) =>
        TryWriteAtomic(CachePath, JsonSerializer.Serialize(cache, _jsonOptions));

    internal bool SaveMigratedIndex(CacheDocument cache, AppSettings settings)
    {
        // Never retire the user's old IDs until the corresponding index is on disk.
        var previous = CachePath + $".{Guid.NewGuid():N}.bak";
        if (!TryWriteAtomic(CachePath, JsonSerializer.Serialize(cache, _jsonOptions), previous))
            return false;

        var saved = SaveSettings(settings);
        try
        {
            if (saved) File.Delete(previous);
            else if (File.Exists(previous)) File.Move(previous, CachePath, overwrite: true);
            else File.Delete(CachePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The cache also carries the redirects, so the old settings can still be read.
        }
        return saved;
    }

    public AppSettings LoadSettings()
    {
        try
        {
            return ReadSettings(SettingsPath);
        }
        catch (Exception failure) when (failure is FileNotFoundException or JsonException)
        {
            _preserveUnreadableSettings = failure is JsonException;
            try
            {
                var recovered = ReadSettings(SettingsPath + ".bak");
                SettingsWarning = new("设置文件缺失或已损坏，已读取上次备份。", "The settings file is missing or damaged. The last backup was loaded.");
                return recovered;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                if (_preserveUnreadableSettings)
                    SettingsWarning = new("设置文件已损坏。保存新设置时会备份原文件。", "The settings file is damaged. A copy will be kept when you save new settings.");
                return new AppSettings();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _settingsReadBlocked = true;
            SettingsWarning = new("无法读取设置文件。请检查文件权限或占用情况，再重启软件。", "The settings file could not be read. Check its permissions and whether it is in use, then restart SoftwareIndex.");
            return new AppSettings();
        }
    }

    public bool SaveSettings(AppSettings settings)
    {
        if (_settingsReadBlocked)
        {
            return false;
        }

        var backup = _preserveUnreadableSettings
            ? SettingsPath + $".unreadable-{Guid.NewGuid():N}.bak"
            : SettingsPath + ".bak";
        if (!TryWriteAtomic(SettingsPath, JsonSerializer.Serialize(settings, _jsonOptions), backup))
        {
            return false;
        }

        _preserveUnreadableSettings = false;
        SettingsWarning = null;
        return true;
    }

    private AppSettings ReadSettings(string path)
    {
        var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), _jsonOptions)
            ?? throw new JsonException("The settings document is null.");
        settings.Favorites = CaseInsensitive(settings.Favorites);
        settings.CategoryOverrides = CaseInsensitive(settings.CategoryOverrides);
        foreach (var (id, category) in settings.CategoryOverrides.ToArray())
        {
            if (!CategoryCatalog.Exists(category)) settings.CategoryOverrides.Remove(id);
        }
        settings.Recent = (settings.Recent ?? [])
            .Where(item => item is not null && !string.IsNullOrWhiteSpace(item.Id))
            .OrderByDescending(item => item.UsedAt)
            .DistinctBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
            .Take(24)
            .ToList();
        if (string.IsNullOrWhiteSpace(settings.Sort))
        {
            settings.Sort = "name";
        }
        if (!AppLanguage.IsPreference(settings.Language)) settings.Language = "system";
        return settings;
    }

    private static Dictionary<string, T> CaseInsensitive<T>(Dictionary<string, T>? entries)
    {
        var result = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in entries ?? [])
        {
            result[key] = value;
        }
        return result;
    }

    private static string? TryPreparePortableRoot()
    {
        var baseDirectory = AppContext.BaseDirectory;
        if (!File.Exists(Path.Combine(baseDirectory, "portable.flag")))
        {
            return null;
        }

        try
        {
            var candidate = Path.Combine(baseDirectory, "data");
            Directory.CreateDirectory(candidate);
            var probe = Path.Combine(candidate, $".write-test-{Guid.NewGuid():N}");
            using var stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 1, FileOptions.DeleteOnClose);
            return candidate;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool TryWriteAtomic(string path, string content, string? backup = null)
    {
        var temp = path + $".{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temp, content, Utf8WithoutBom);
            if (backup is not null && File.Exists(path))
            {
                File.Replace(temp, path, backup);
            }
            else
            {
                File.Move(temp, path, overwrite: backup is null);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            try { File.Delete(temp); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
