using System.Text.Json;
using System.Text.RegularExpressions;
using SoftIndex.Models;

namespace SoftIndex.Services;

internal static class EpicGameScanner
{
    private static readonly Regex LaunchUri = new(
        @"\Acom\.epicgames\.launcher://apps/[a-z0-9_.-]+%3a[a-z0-9_.-]+%3a[a-z0-9_.-]+\?action=launch&silent=true\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static List<RegistryAppInfo> Scan(CancellationToken cancellationToken)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Epic", "EpicGamesLauncher", "Data", "Manifests");
        var apps = new List<RegistryAppInfo>();
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.item"))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    using var stream = File.OpenRead(file);
                    using var json = JsonDocument.Parse(stream);
                    var app = ReadManifest(json.RootElement);
                    if (app is not null) apps.Add(app);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
                {
                    // An unreadable or incomplete manifest does not block the rest of the scan.
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Epic's default manifest directory is absent on PCs without the launcher.
        }
        return apps;
    }

    internal static RegistryAppInfo? ReadManifest(JsonElement manifest)
    {
        if (manifest.ValueKind != JsonValueKind.Object) return null;
        if (manifest.TryGetProperty("bIsIncompleteInstall", out var incomplete) && incomplete.ValueKind == JsonValueKind.True)
        {
            return null;
        }

        var name = ReadString(manifest, "DisplayName");
        var artifact = ReadString(manifest, "AppName");
        var mainArtifact = ReadString(manifest, "MainGameAppName");
        if (JunkFilter.IsJunkName(name) || artifact.Length == 0 ||
            artifact.StartsWith("UE_", StringComparison.OrdinalIgnoreCase) ||
            (mainArtifact.Length > 0 && !mainArtifact.Equals(artifact, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var location = ReadString(manifest, "InstallLocation");
        var executable = ReadString(manifest, "LaunchExecutable");
        if (!Path.IsPathFullyQualified(location) || Path.IsPathRooted(executable) ||
            !Path.GetExtension(executable).Equals(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        var target = Path.GetFullPath(Path.Combine(location, executable));
        var relative = Path.GetRelativePath(location, target);
        if (relative.StartsWith(@"..\", StringComparison.Ordinal) || Path.IsPathRooted(relative) ||
            !PathUtil.FileExists(target) || JunkFilter.IsJunkTarget(target))
        {
            return null;
        }

        var sandbox = ReadString(manifest, "CatalogNamespace");
        var item = ReadString(manifest, "CatalogItemId");
        var launchTarget = $"com.epicgames.launcher://apps/{sandbox}%3A{item}%3A{artifact}?action=launch&silent=true";
        var (product, description, company) = PathUtil.GetVersionInfo(target);
        return new RegistryAppInfo
        {
            Name = name,
            Publisher = company,
            InstallLocation = location,
            LaunchTarget = target,
            EpicLaunchTarget = IsLaunchTarget(launchTarget) ? launchTarget : "",
            IconSource = target,
            IsGameHint = true,
            ProductName = product,
            FileDescription = description,
        };
    }

    internal static bool IsLaunchTarget(string value) => LaunchUri.IsMatch(value);

    private static string ReadString(JsonElement item, string key) =>
        item.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
}
