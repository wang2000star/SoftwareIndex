using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using SoftIndex.Models;

namespace SoftIndex.Services;

public static class RegistryScanner
{
    private const string SteamRegistryPrefix = "Steam App ";
    private const string SteamLaunchPrefix = "steam://rungameid/";

    private static readonly string[] UninstallPaths =
    {
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall",
        @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall",
    };

    private static readonly HashSet<string> BadExeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "officeclicktorun.exe", "officeclicktorun", "unins000.exe", "unins001.exe",
        "uninstall.exe", "uninst.exe", "setup.exe", "installer.exe", "update.exe",
        "updater.exe", "crashpad_handler.exe", "crashreporter.exe", "service.exe",
        "helper.exe", "vc_redist.x64.exe", "vc_redist.x86.exe",
    };

    private static readonly HashSet<string> SkipDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "$recycle.bin", "redist", "_commonredist", "directx", "dotnet", "resources",
        "locales", "plugins", "mods", "paks", "content", "docs", "documentation",
        "help", "samples", "sample", "licenses", "license", "uninstall", "installer",
        "install", "crashreport", "crashreports", "dxsetup", "vcredist",
    };

    public static List<RegistryAppInfo>? Scan(CancellationToken cancellationToken)
    {
        var entries = new List<RegistryAppInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var succeeded = true;

        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        {
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                foreach (var path in UninstallPaths)
                {
                    succeeded &= ReadKey(hive, view, path, entries, seen, cancellationToken);
                }
            }
        }

        if (!succeeded) return null;

        entries.AddRange(EpicGameScanner.Scan(cancellationToken));
        return entries;
    }

    private static bool ReadKey(RegistryHive hive, RegistryView view, string path,
        List<RegistryAppInfo> entries, HashSet<string> seen, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var succeeded = true;
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var uninstall = baseKey.OpenSubKey(path);
            if (uninstall is null)
            {
                return true;
            }

            foreach (var subName in uninstall.GetSubKeyNames())
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    using var sub = uninstall.OpenSubKey(subName);
                    if (sub is null)
                    {
                        continue;
                    }

                    var displayName = GetString(sub, "DisplayName");
                    if (string.IsNullOrWhiteSpace(displayName) || JunkFilter.IsJunkName(displayName))
                    {
                        continue;
                    }

                    if (GetInt(sub, "SystemComponent") == 1 || GetInt(sub, "NoDisplay") == 1)
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(GetString(sub, "ParentKeyName")))
                    {
                        continue;
                    }

                    var releaseType = GetString(sub, "ReleaseType");
                    if (releaseType.Contains("Update", StringComparison.OrdinalIgnoreCase) ||
                        releaseType.Contains("Hotfix", StringComparison.OrdinalIgnoreCase) ||
                        releaseType.Contains("Security", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var publisher = GetString(sub, "Publisher");
                    var version = GetString(sub, "DisplayVersion");
                    var installLocation = PathUtil.Unquote(GetString(sub, "InstallLocation"));
                    var displayIcon = PathUtil.CleanIconPath(GetString(sub, "DisplayIcon"));
                    var installDate = FormatInstallDate(GetString(sub, "InstallDate"));
                    var estimatedSize = (long)GetInt(sub, "EstimatedSize") * 1024L;

                    var key = $"{subName}|{displayName}|{installLocation}|{version}|{displayIcon}";
                    if (!seen.Add(key))
                    {
                        continue;
                    }

                    var launchTarget = "";
                    var launchKind = "exe";
                    var iconSource = "";

                    if (PathUtil.FileExists(displayIcon))
                    {
                        iconSource = displayIcon;
                        var ext = Path.GetExtension(displayIcon);
                        if (ext.Equals(".exe", StringComparison.OrdinalIgnoreCase) &&
                            !IsBadExe(displayIcon) && !JunkFilter.IsJunkTarget(displayIcon))
                        {
                            launchTarget = displayIcon;
                        }
                    }

                    if (string.IsNullOrWhiteSpace(launchTarget) &&
                        PathUtil.DirectoryExists(installLocation) &&
                        !IsSystemFolder(installLocation))
                    {
                        launchTarget = FindMainExecutable(installLocation, displayName, publisher);
                    }

                    if (string.IsNullOrWhiteSpace(launchTarget) && PathUtil.FileExists(displayIcon))
                    {
                        var iconDir = PathUtil.DirectoryOf(displayIcon);
                        if (PathUtil.DirectoryExists(iconDir) && !IsSystemFolder(iconDir))
                        {
                            launchTarget = FindMainExecutable(iconDir, displayName, publisher);
                        }
                    }

                    if (string.IsNullOrWhiteSpace(iconSource) && !string.IsNullOrWhiteSpace(launchTarget))
                    {
                        iconSource = launchTarget;
                    }

                    var productName = "";
                    var fileDescription = "";
                    if (!string.IsNullOrWhiteSpace(launchTarget))
                    {
                        (productName, fileDescription, _) = PathUtil.GetVersionInfo(launchTarget);
                    }

                    var steamTarget = GetSteamLaunchTarget(subName, installLocation);
                    if (launchTarget.Length == 0 && steamTarget.Length > 0)
                    {
                        launchTarget = steamTarget;
                        launchKind = "steam";
                    }
                    var isGame = steamTarget.Length > 0 || LooksLikeGame(displayName, installLocation, publisher);
                    var info = new RegistryAppInfo
                    {
                        Name = displayName,
                        Publisher = publisher,
                        Version = version,
                        InstallLocation = installLocation,
                        InstallDate = installDate,
                        SizeBytes = estimatedSize,
                        ProductName = productName,
                        FileDescription = fileDescription,
                        LaunchTarget = launchTarget,
                        LaunchKind = launchKind,
                        IconSource = iconSource,
                        IsGameHint = isGame,
                    };

                    entries.Add(info);
                }
                catch (Exception ex) when (IsRegistryReadError(ex))
                {
                    succeeded = false;
                }
            }
        }
        catch (Exception ex) when (IsRegistryReadError(ex))
        {
            return false;
        }

        return succeeded;
    }

    internal static string GetSteamLaunchTarget(string keyName, string installLocation)
    {
        if (!keyName.StartsWith(SteamRegistryPrefix, StringComparison.OrdinalIgnoreCase) ||
            !uint.TryParse(keyName.AsSpan(SteamRegistryPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var appId) ||
            appId == 0 || !PathUtil.DirectoryExists(installLocation))
        {
            return "";
        }

        var common = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(installLocation));
        var steamapps = common is null ? null : Path.GetDirectoryName(common);
        if (!string.Equals(Path.GetFileName(common), "common", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Path.GetFileName(steamapps), "steamapps", StringComparison.OrdinalIgnoreCase))
        {
            return "";
        }

        return SteamLaunchPrefix + appId.ToString(CultureInfo.InvariantCulture);
    }

    internal static bool IsSteamLaunchTarget(string target) =>
        target.StartsWith(SteamLaunchPrefix, StringComparison.OrdinalIgnoreCase) &&
        target.AsSpan(SteamLaunchPrefix.Length).IndexOfAnyExceptInRange('0', '9') == -1 &&
        uint.TryParse(target.AsSpan(SteamLaunchPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var appId) &&
        appId > 0;

    private static bool IsRegistryReadError(Exception error) =>
        error is IOException or UnauthorizedAccessException or System.Security.SecurityException;

    private static string FindMainExecutable(string root, string displayName, string publisher)
    {
        try
        {
            var candidates = EnumerateExecutables(root);
            if (candidates.Count == 0)
            {
                return "";
            }

            var nameNorm = NameCleaner.NormalizeName(NameCleaner.Clean(displayName));
            var tokens = Regex.Split(displayName.ToLowerInvariant(), @"[^\p{L}\p{N}]+")
                .Where(t => t.Length >= 2)
                .Distinct()
                .Take(10)
                .ToArray();
            var publisherToken = Regex.Split(publisher.ToLowerInvariant(), @"[^\p{L}\p{N}]+")
                .Where(t => t.Length >= 2)
                .FirstOrDefault() ?? "";

            var scored = new List<(string Path, int Score, long Size)>();
            foreach (var candidate in candidates)
            {
                var fileStem = Path.GetFileNameWithoutExtension(candidate);
                if (BadExeNames.Contains(fileStem) || JunkFilter.IsJunkTarget(candidate))
                {
                    continue;
                }

                var fileNorm = NameCleaner.NormalizeName(fileStem);
                var (product, description, company) = PathUtil.GetVersionInfo(candidate);
                var productNorm = NameCleaner.NormalizeName(product);
                var descriptionNorm = NameCleaner.NormalizeName(description);
                var size = PathUtil.FileSize(candidate);

                var score = 0;
                if (nameNorm.Length >= 2 && fileNorm == nameNorm)
                {
                    score += 90;
                }
                else if (nameNorm.Length >= 3 && fileNorm.Contains(nameNorm, StringComparison.Ordinal))
                {
                    score += 55;
                }
                else if (nameNorm.Length >= 3 && nameNorm.Contains(fileNorm, StringComparison.Ordinal) && fileNorm.Length >= 3)
                {
                    score += 40;
                }

                foreach (var token in tokens)
                {
                    if (token.Length < 2)
                    {
                        continue;
                    }
                    if (fileNorm.Contains(token, StringComparison.Ordinal))
                    {
                        score += 22;
                    }
                    if (productNorm.Contains(token, StringComparison.Ordinal))
                    {
                        score += 15;
                    }
                    if (descriptionNorm.Contains(token, StringComparison.Ordinal))
                    {
                        score += 7;
                    }
                }

                if (!string.IsNullOrWhiteSpace(publisherToken) &&
                    NameCleaner.NormalizeName(company).Contains(publisherToken, StringComparison.Ordinal))
                {
                    score += 10;
                }

                if (size > 1024 * 1024)
                {
                    score += 5;
                }
                if (fileStem.Contains("launcher", StringComparison.OrdinalIgnoreCase))
                {
                    score += 4;
                }

                scored.Add((candidate, score, size));
            }

            var best = scored.OrderByDescending(x => x.Score).ThenByDescending(x => x.Size).FirstOrDefault();
            if (best.Path is null || best.Score < 18)
            {
                return "";
            }

            return best.Path;
        }
        catch
        {
            return "";
        }
    }

    private static List<string> EnumerateExecutables(string root)
    {
        var results = new List<string>();
        var queue = new Queue<(string Directory, int Depth)>();
        queue.Enqueue((root, 0));

        while (queue.Count > 0 && results.Count < 140)
        {
            var (dir, depth) = queue.Dequeue();
            try
            {
                foreach (var file in Directory.EnumerateFiles(dir, "*.exe", SearchOption.TopDirectoryOnly))
                {
                    results.Add(file);
                    if (results.Count >= 140)
                    {
                        break;
                    }
                }

                if (depth >= 3)
                {
                    continue;
                }

                foreach (var sub in Directory.EnumerateDirectories(dir))
                {
                    var name = Path.GetFileName(sub);
                    if (SkipDirectoryNames.Contains(name) || name.StartsWith('.'))
                    {
                        continue;
                    }
                    queue.Enqueue((sub, depth + 1));
                }
            }
            catch
            {
                // Skip directories that cannot be read.
            }
        }

        return results;
    }

    private static bool IsBadExe(string path)
    {
        var fileName = Path.GetFileNameWithoutExtension(path);
        return BadExeNames.Contains(fileName) ||
               fileName.Contains("unins", StringComparison.OrdinalIgnoreCase) ||
               fileName.Contains("uninstall", StringComparison.OrdinalIgnoreCase) ||
               fileName.Contains("crash", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSystemFolder(string path)
    {
        var normalized = PathUtil.NormalizeTarget(path);
        return normalized.StartsWith(@"c:\windows", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains(@"\windowsapps", StringComparison.OrdinalIgnoreCase) ||
               normalized.StartsWith(@"c:\program files\windowsapps", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeGame(string name, string installLocation, string publisher)
    {
        var text = $"{name} {installLocation} {publisher}".ToLowerInvariant();
        return text.Contains("steamapps\\common") ||
               text.Contains("steam") ||
               text.Contains("epic games") ||
               text.Contains("\\games\\") ||
               text.Contains("游戏");
    }

    private static string ResolveFolder(string installLocation, string exePath)
    {
        if (PathUtil.DirectoryExists(installLocation))
        {
            return installLocation;
        }
        return PathUtil.DirectoryOf(exePath);
    }

    private static string GetString(RegistryKey key, string name) => key.GetValue(name) as string ?? "";

    private static int GetInt(RegistryKey key, string name) => key.GetValue(name) is int value ? value : 0;

    private static string FormatInstallDate(string raw)
    {
        if (DateTime.TryParseExact(raw, "yyyyMMdd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        return "";
    }
}
