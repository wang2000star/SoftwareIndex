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
        WriteIndented = false,
    };

    public DataStore()
    {
        var localRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SoftIndex");
        var portableRoot = TryPreparePortableRoot();
        RootDirectory = portableRoot ?? localRoot;
        IsPortable = portableRoot is not null;
        IconsDirectory = Path.Combine(RootDirectory, "icons");
        WebViewDataDirectory = Path.Combine(RootDirectory, "WebView2");
        CachePath = Path.Combine(RootDirectory, "apps.json");
        SettingsPath = Path.Combine(RootDirectory, "settings.json");
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(IconsDirectory);
    }

    public string RootDirectory { get; }
    public bool IsPortable { get; }
    public string IconsDirectory { get; }
    public string WebViewDataDirectory { get; }
    public string CachePath { get; }
    public string SettingsPath { get; }

    public CacheDocument? LoadCache()
    {
        try
        {
            if (!File.Exists(CachePath))
            {
                return null;
            }

            var json = File.ReadAllText(CachePath, Encoding.UTF8);
            var cache = JsonSerializer.Deserialize<CacheDocument>(json, _jsonOptions);
            if (cache is null || cache.Version != 1)
            {
                return null;
            }

            return cache;
        }
        catch
        {
            return null;
        }
    }

    public void SaveCache(CacheDocument cache)
    {
        WriteAtomic(CachePath, JsonSerializer.Serialize(cache, _jsonOptions));
    }

    public AppSettings LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return new AppSettings();
            }

            var json = File.ReadAllText(SettingsPath, Encoding.UTF8);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions) ?? new AppSettings();
            settings.Favorites = new Dictionary<string, bool>(
                settings.Favorites ?? new Dictionary<string, bool>(), StringComparer.OrdinalIgnoreCase);
            settings.CategoryOverrides = new Dictionary<string, string>(
                settings.CategoryOverrides ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            settings.Recent ??= new List<RecentApp>();
            settings.Recent = settings.Recent
                .Where(r => !string.IsNullOrWhiteSpace(r.Id))
                .OrderByDescending(r => r.UsedAt)
                .Take(24)
                .ToList();
            if (string.IsNullOrWhiteSpace(settings.Sort))
            {
                settings.Sort = "name";
            }
            return settings;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void SaveSettings(AppSettings settings)
    {
        WriteAtomic(SettingsPath, JsonSerializer.Serialize(settings, _jsonOptions));
    }

    private static string? TryPreparePortableRoot()
    {
        try
        {
            var baseDirectory = AppContext.BaseDirectory;
            if (!File.Exists(Path.Combine(baseDirectory, "portable.flag")))
            {
                return null;
            }

            var candidate = Path.Combine(baseDirectory, "data");
            Directory.CreateDirectory(candidate);
            var probe = Path.Combine(candidate, ".write-test");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return candidate;
        }
        catch
        {
            // A read-only USB stick or a protected folder falls back to the
            // normal per-user data directory.
            return null;
        }
    }

    private static void WriteAtomic(string path, string content)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var temp = path + ".tmp";
            File.WriteAllText(temp, content, new UTF8Encoding(false));
            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            // Settings and cache are conveniences; launching must still work.
        }
    }
}
