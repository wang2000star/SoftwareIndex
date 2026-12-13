using System.Text.RegularExpressions;
using SoftIndex.Models;

namespace SoftIndex.Services;

public static class AppMerger
{
    private static readonly Regex TerminalNames = new(
        @"(command\s*prompt|命令提示符|powershell|native\s*tools|cross\s*tools|developer\s*command|git\s*bash|git\s*cmd|anaconda\s*prompt|visual\s*studio\s*installer|maintenance\s*tool|install\s*release|uninstall|卸载)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex QuarkStartArguments = new(
        @"^\s*(?:--launch-from=startmenu\s+--brand-clouddrive|--brand-clouddrive\s+--launch-from=startmenu)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex InstallerSuffix = new(
        @"(?:^|[\s_-])(?:setup|installer)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex ArchitectureSuffix = new(
        @"(?:[._-]?x?(?:64|86)|[._-]?32)(?=\.exe$)", RegexOptions.CultureInvariant);

    public static List<AppEntry> Merge(ScanSources sources)
    {
        var apps = new List<AppEntry>();
        var byKey = new Dictionary<string, AppEntry>(StringComparer.OrdinalIgnoreCase);

        foreach (var shortcut in sources.Shortcuts ?? [])
        {
            var app = CreateFromShortcut(shortcut);
            if (app is null)
            {
                continue;
            }

            var key = AppIdentity.Key(app);
            if (byKey.TryGetValue(key, out var existing))
            {
                existing.Name = BestName(existing.Name, app.Name);
                existing.Aliases.AddRange(new[] { app.Name });
                existing.IconSource = ChooseIconSource(existing.IconSource, app.IconSource, existing.LaunchTarget);
                continue;
            }

            byKey[key] = app;
            apps.Add(app);
        }

        var registry = sources.Registry ?? [];
        foreach (var info in registry.Where(HasRegistryLaunchTarget))
        {
            var registryIdentity = new AppEntry
            {
                LaunchKind = info.LaunchKind,
                LaunchTarget = info.LaunchTarget,
            };
            var key = AppIdentity.Key(registryIdentity);

            if (byKey.TryGetValue(key, out var existing))
            {
                EnrichFromRegistry(existing, info);
                continue;
            }

            if (info.LaunchKind == "exe")
            {
                var name = NameCleaner.NormalizeName(NameCleaner.Clean(info.Name));
                var candidates = apps.Where(app => (app.Source is "startmenu" or "startmenu+registry") &&
                    NameCleaner.NormalizeName(app.Name) == name &&
                    IsEquivalentLauncher(app, info)).Take(2).ToArray();
                if (candidates.Length == 1)
                {
                    var shortcut = candidates[0];
                    var registryId = AppIdentity.CreateId(registryIdentity);
                    if (PathUtil.NormalizeTarget(shortcut.LaunchTarget) == PathUtil.NormalizeTarget(info.LaunchTarget))
                    {
                        shortcut.MergedAppIds.Add(shortcut.Id);
                        shortcut.Id = registryId;
                    }
                    else
                    {
                        shortcut.MergedAppIds.Add(registryId);
                    }
                    EnrichFromRegistry(shortcut, info);
                    byKey[key] = shortcut;
                    continue;
                }
            }

            if (info.LaunchKind == "steam" || info.EpicLaunchTarget.Length > 0)
            {
                var gameName = NameCleaner.NormalizeName(info.Name);
                var installPrefix = PathUtil.NormalizeTarget(info.InstallLocation) + "\\";
                var candidates = apps.Where(app => app.LaunchKind == "exe" &&
                    PathUtil.NormalizeTarget(app.LaunchTarget).StartsWith(installPrefix, StringComparison.OrdinalIgnoreCase) &&
                    NameCleaner.NormalizeName(app.Name) == gameName).Take(2).ToArray();
                if (candidates.Length == 1)
                {
                    var shortcut = candidates[0];
                    shortcut.MergedAppIds.Add(AppIdentity.CreateId(registryIdentity));
                    EnrichFromRegistry(shortcut, info);
                    byKey[key] = shortcut;
                    continue;
                }
            }

            var app = CreateFromRegistry(info);
            if (info.LaunchKind == "exe" && IsRegistryInstaller(info))
            {
                var stem = InstallerSuffix.Replace(Path.GetFileNameWithoutExtension(info.LaunchTarget), "").Trim();
                var target = Path.Combine(PathUtil.DirectoryOf(info.LaunchTarget), stem + ".exe");
                if (stem.Length == 0 || !PathUtil.FileExists(target) || JunkFilter.IsJunkTarget(target))
                {
                    continue;
                }

                var installerId = app.Id;
                app.LaunchTarget = app.ExePath = app.IconSource = target;
                app.Id = AppIdentity.CreateId(app);
                var (productName, fileDescription, _) = PathUtil.GetVersionInfo(target);
                app.ProductName = productName;
                app.FileDescription = fileDescription;
                app.MergedAppIds.Add(installerId);

                var appKey = AppIdentity.Key(app);
                if (byKey.TryGetValue(appKey, out existing))
                {
                    existing.MergedAppIds.Add(installerId);
                    EnrichFromRegistry(existing, info);
                    byKey[key] = existing;
                    continue;
                }
                byKey[appKey] = app;
            }
            byKey[key] = app;
            apps.Add(app);
        }

        AddPackagedApps(apps, byKey, registry, sources.StartApps ?? []);

        foreach (var app in apps)
        {
            AppEnricher.Enrich(app);
        }

        return apps
            .Where(a => !string.IsNullOrWhiteSpace(a.LaunchTarget) && !string.IsNullOrWhiteSpace(a.Name))
            .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static AppEntry? CreateFromShortcut(ShortcutInfo shortcut)
    {
        var target = PathUtil.Unquote(shortcut.TargetPath);
        if (PathUtil.DirectoryExists(target))
        {
            target = FindExecutableInFolder(target, shortcut.Name);
        }

        if (!PathUtil.FileExists(target) ||
            !Path.GetExtension(target).Equals(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var name = NameCleaner.CleanShortcut(shortcut.Name);
        if (string.IsNullOrWhiteSpace(name) ||
            JunkFilter.IsJunkName(name) ||
            JunkFilter.IsJunkTarget(target) ||
            JunkFilter.IsSogouComponent(name, target) ||
            TerminalNames.IsMatch(name) ||
            (target.Contains("\\wslg.exe", StringComparison.OrdinalIgnoreCase) &&
             Regex.IsMatch(name, @"\((Ubuntu|Debian|Kali|Fedora)[^)]*\)$", RegexOptions.IgnoreCase)))
        {
            return null;
        }

        var working = PathUtil.Unquote(shortcut.WorkingDirectory);
        if (!PathUtil.DirectoryExists(working))
        {
            working = PathUtil.DirectoryOf(target);
        }

        var icon = PathUtil.CleanIconPath(shortcut.IconLocation);
        if (!PathUtil.FileExists(icon) || IsInstallerIcon(icon))
        {
            icon = target;
        }

        var (productName, fileDescription, _) = PathUtil.GetVersionInfo(target);
        var app = new AppEntry
        {
            Name = name,
            ProductName = productName,
            FileDescription = fileDescription,
            LaunchTarget = target,
            LaunchKind = "exe",
            Arguments = shortcut.Arguments ?? "",
            WorkingDirectory = working,
            FolderPath = PathUtil.DirectoryOf(target),
            ExePath = target,
            IconSource = icon,
            Source = "startmenu",
        };
        app.Id = AppIdentity.CreateId(app);
        app.Aliases.Add(name);
        return app;
    }

    private static string FindExecutableInFolder(string folder, string shortcutName)
    {
        try
        {
            var files = Directory.EnumerateFiles(folder, "*.exe", SearchOption.TopDirectoryOnly)
                .Where(path => !JunkFilter.IsJunkTarget(path))
                .Select(path => new FileInfo(path))
                .OrderByDescending(file => file.Length)
                .Take(12)
                .ToList();
            if (files.Count == 0)
            {
                return "";
            }

            var wanted = NameCleaner.NormalizeName(shortcutName);
            var exact = files.FirstOrDefault(file =>
                NameCleaner.NormalizeName(Path.GetFileNameWithoutExtension(file.Name)) == wanted);
            if (exact is not null)
            {
                return exact.FullName;
            }

            return files[0].FullName;
        }
        catch
        {
            return "";
        }
    }

    private static AppEntry CreateFromRegistry(RegistryAppInfo info)
    {
        var app = new AppEntry
        {
            Name = NameCleaner.Clean(info.Name),
            Publisher = info.Publisher,
            Version = info.Version,
            LaunchTarget = info.LaunchTarget,
            EpicLaunchTarget = info.EpicLaunchTarget,
            LaunchKind = info.LaunchKind,
            ExePath = info.LaunchKind == "exe" ? info.LaunchTarget : "",
            WorkingDirectory = ResolveFolder(info.InstallLocation, info.LaunchTarget),
            FolderPath = ResolveFolder(info.InstallLocation, info.LaunchTarget),
            InstallPath = info.InstallLocation,
            IconSource = info.IconSource,
            SizeBytes = info.SizeBytes,
            InstalledAt = info.InstallDate,
            Source = "registry",
            IsGame = info.IsGameHint,
            ProductName = info.ProductName,
            FileDescription = info.FileDescription,
        };
        app.Id = AppIdentity.CreateId(app);
        app.Aliases.Add(app.Name);
        return app;
    }

    private static bool HasRegistryLaunchTarget(RegistryAppInfo info) => info.LaunchKind == "steam"
        ? RegistryScanner.IsSteamLaunchTarget(info.LaunchTarget)
        : PathUtil.FileExists(info.LaunchTarget);

    private static void EnrichFromRegistry(AppEntry app, RegistryAppInfo info)
    {
        if (string.IsNullOrWhiteSpace(app.Publisher))
        {
            app.Publisher = info.Publisher;
        }
        if (!string.IsNullOrWhiteSpace(info.Version) &&
            (string.IsNullOrWhiteSpace(app.Version) ||
            (Version.TryParse(info.Version, out var incomingVersion) &&
                Version.TryParse(app.Version, out var currentVersion) && incomingVersion > currentVersion)))
        {
            app.Version = info.Version;
        }
        if (string.IsNullOrWhiteSpace(app.InstallPath) && PathUtil.DirectoryExists(info.InstallLocation))
        {
            app.InstallPath = info.InstallLocation;
        }
        if (string.IsNullOrWhiteSpace(app.FolderPath) || !PathUtil.DirectoryExists(app.FolderPath))
        {
            app.FolderPath = ResolveFolder(info.InstallLocation, info.LaunchTarget);
        }
        if (string.IsNullOrWhiteSpace(app.WorkingDirectory) || !PathUtil.DirectoryExists(app.WorkingDirectory))
        {
            app.WorkingDirectory = app.FolderPath;
        }

        app.IsGame |= info.IsGameHint;
        if (info.EpicLaunchTarget.Length > 0)
        {
            app.EpicLaunchTarget = info.EpicLaunchTarget;
        }
        app.SizeBytes = Math.Max(app.SizeBytes, info.SizeBytes);
        if (string.IsNullOrWhiteSpace(app.InstalledAt))
        {
            app.InstalledAt = info.InstallDate;
        }
        if (string.IsNullOrWhiteSpace(app.ProductName))
        {
            app.ProductName = info.ProductName;
        }
        if (string.IsNullOrWhiteSpace(app.FileDescription))
        {
            app.FileDescription = info.FileDescription;
        }

        app.IconSource = ChooseIconSource(app.IconSource, info.IconSource, app.LaunchTarget);
        app.Name = BestName(app.Name, info.Name);
        app.Aliases.Add(info.Name);
        app.Source = app.Source.Contains("registry", StringComparison.OrdinalIgnoreCase)
            ? app.Source
            : app.Source + "+registry";
    }

    private static void AddPackagedApps(List<AppEntry> apps, Dictionary<string, AppEntry> byKey,
        List<RegistryAppInfo> registry, List<StartAppInfo> startApps)
    {
        var unresolvedByName = registry
            .Where(r => !HasRegistryLaunchTarget(r))
            .GroupBy(r => NameCleaner.NormalizeName(r.Name), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Key.Length > 0 && group.Count() == 1)
            .ToDictionary(group => group.Key, group => group.Single(), StringComparer.OrdinalIgnoreCase);

        foreach (var start in startApps)
        {
            if (JunkFilter.IsJunkUwp(start.Name) || string.IsNullOrWhiteSpace(start.Aumid))
            {
                continue;
            }

            var isUwp = start.IsUwp;
            RegistryAppInfo? registryInfo = null;
            if (!isUwp && (!JunkFilter.IsLikelyPackagedAlias(start.Aumid) ||
                !unresolvedByName.TryGetValue(NameCleaner.NormalizeName(start.Name), out registryInfo)))
            {
                continue;
            }

            var app = new AppEntry
            {
                Name = NameCleaner.Clean(registryInfo?.Name ?? start.Name),
                Publisher = registryInfo?.Publisher ?? "",
                Version = string.IsNullOrWhiteSpace(start.Version) ? registryInfo?.Version ?? "" : start.Version,
                LaunchTarget = start.Aumid,
                LaunchKind = "appsfolder",
                IconSource = !string.IsNullOrWhiteSpace(registryInfo?.IconSource) && PathUtil.FileExists(registryInfo.IconSource)
                    ? registryInfo.IconSource
                    : "shell:AppsFolder\\" + start.Aumid,
                InstallPath = registryInfo?.InstallLocation ?? "",
                FolderPath = ResolveFolder(registryInfo?.InstallLocation ?? "",
                    registryInfo?.IconSource ?? ""),
                SizeBytes = registryInfo?.SizeBytes ?? 0,
                InstalledAt = registryInfo?.InstallDate ?? "",
                Source = isUwp ? "uwp" : "packaged",
                IsStore = true,
                IsGame = start.IsGameHint || registryInfo?.IsGameHint == true,
                HasStoreGameMarker = start.IsGameHint,
                ProductName = registryInfo?.ProductName ?? "",
                FileDescription = registryInfo?.FileDescription ?? "",
            };

            if (!string.IsNullOrWhiteSpace(registryInfo?.Name))
            {
                app.Aliases.Add(registryInfo.Name);
            }
            var key = AppIdentity.Key(app);
            if (byKey.TryGetValue(key, out var duplicate))
            {
                duplicate.Aliases.Add(start.Name);
                continue;
            }

            app.Id = AppIdentity.CreateId(app);
            byKey.Add(key, app);
            apps.Add(app);
        }
    }

    private static string BestName(string current, string candidate)
    {
        var a = NameCleaner.Clean(current);
        var b = NameCleaner.Clean(candidate);
        if (string.IsNullOrWhiteSpace(a))
        {
            return b;
        }
        if (string.IsNullOrWhiteSpace(b))
        {
            return a;
        }
        if (a.Equals(b, StringComparison.OrdinalIgnoreCase))
        {
            return a;
        }

        var scoreA = NameScore(a);
        var scoreB = NameScore(b);
        return scoreB > scoreA ? b : a;
    }

    private static int NameScore(string name)
    {
        var score = 42 - Math.Min(name.Length, 30);
        if (name.Any(c => c >= 0x4E00 && c <= 0x9FFF))
        {
            score += 4;
        }
        if (name.StartsWith("Microsoft Office", StringComparison.OrdinalIgnoreCase))
        {
            score -= 30;
        }
        var lower = name.ToLowerInvariant();
        if (lower.StartsWith("launcher") || lower.StartsWith("app ") ||
            lower.Contains("file manager") || lower.Contains("maintenance") ||
            lower.StartsWith("setup") || lower.StartsWith("uninstall"))
        {
            score -= 20;
        }
        if (Regex.IsMatch(name, @"\s\d+(?:\.\d+)+"))
        {
            score -= 4;
        }
        return score;
    }

    private static string ChooseIconSource(string first, string second, string launchTarget)
    {
        var a = PathUtil.CleanIconPath(first);
        var b = PathUtil.CleanIconPath(second);

        string Pick(string x, string y)
        {
            if (string.IsNullOrWhiteSpace(x))
            {
                return y;
            }
            if (string.IsNullOrWhiteSpace(y))
            {
                return x;
            }

            var extX = Path.GetExtension(x);
            var extY = Path.GetExtension(y);
            if (extX.Equals(".ico", StringComparison.OrdinalIgnoreCase) &&
                !IsInstallerIcon(x) && !x.Contains("\\steam\\games\\", StringComparison.OrdinalIgnoreCase))
            {
                return x;
            }
            if (extY.Equals(".ico", StringComparison.OrdinalIgnoreCase) &&
                !IsInstallerIcon(y) && !y.Contains("\\steam\\games\\", StringComparison.OrdinalIgnoreCase))
            {
                return y;
            }
            if (extX.Equals(".exe", StringComparison.OrdinalIgnoreCase))
            {
                return x;
            }
            if (extY.Equals(".exe", StringComparison.OrdinalIgnoreCase))
            {
                return y;
            }
            return x;
        }

        var picked = Pick(a, b);
        if (string.IsNullOrWhiteSpace(picked) || !PathUtil.FileExists(picked))
        {
            picked = PathUtil.FileExists(launchTarget) ? launchTarget : (picked ?? "");
        }
        return picked;
    }

    private static bool IsInstallerIcon(string path)
    {
        return path.Contains("\\windows\\installer\\", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("\\temp\\", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveFolder(string installLocation, string exePath)
    {
        if (PathUtil.DirectoryExists(installLocation))
        {
            return installLocation;
        }
        if (PathUtil.FileExists(exePath))
        {
            return PathUtil.DirectoryOf(exePath);
        }
        return "";
    }

    private static bool IsEquivalentLauncher(AppEntry shortcut, RegistryAppInfo info)
    {
        var shortcutPath = PathUtil.NormalizeTarget(shortcut.LaunchTarget);
        var registryPath = PathUtil.NormalizeTarget(info.LaunchTarget);
        var shortcutFile = Path.GetFileName(shortcutPath);
        var registryFile = Path.GetFileName(registryPath);
        var arguments = shortcut.Arguments.Trim();
        var startMenuMarker = arguments.Equals("--source-shortcut-location=start-menu", StringComparison.OrdinalIgnoreCase);
        if (shortcutPath == registryPath)
        {
            return shortcutFile switch
            {
                "quark_cloud_drive.exe" => QuarkStartArguments.IsMatch(arguments),
                "chrome.exe" or "msedge.exe" => startMenuMarker,
                "samsungmagician.exe" => arguments.Equals("--disable-gpu-sandbox", StringComparison.OrdinalIgnoreCase),
                _ => false,
            };
        }

        var shortcutDirectory = Path.GetDirectoryName(shortcutPath);
        var registryDirectory = Path.GetDirectoryName(registryPath);
        if (registryDirectory == shortcutDirectory && arguments.Length == 0)
        {
            return (shortcutFile, registryFile) is ("wiztree64.exe", "wiztree.exe") or
                ("truecrypt.exe", "truecrypt setup.exe") or ("veracrypt.exe", "veracrypt setup.exe") ||
                (IsArchitectureVariant(shortcutFile, registryFile) && HaveMatchingExecutableMetadata(shortcutPath, registryPath));
        }

        if (registryDirectory is null || Path.GetDirectoryName(registryDirectory) != shortcutDirectory ||
            !Version.TryParse(Path.GetFileName(registryDirectory), out _))
        {
            return false;
        }

        return (shortcutFile, registryFile) switch
        {
            ("msedge.exe", "msedge.exe") => arguments.Length == 0 || startMenuMarker,
            ("ablaucher.exe", "backupper.exe") => arguments.Length == 0,
            _ => arguments.Length == 0 && shortcutFile == registryFile &&
                shortcutDirectory == PathUtil.NormalizeTarget(info.InstallLocation) &&
                HaveMatchingExecutableMetadata(shortcutPath, registryPath),
        };
    }

    private static bool IsArchitectureVariant(string shortcutFile, string registryFile)
    {
        var shortcutBase = ArchitectureSuffix.Replace(shortcutFile, "");
        return shortcutBase == ArchitectureSuffix.Replace(registryFile, "") && shortcutFile != registryFile;
    }

    private static bool HaveMatchingExecutableMetadata(string shortcutPath, string registryPath)
    {
        var shortcut = PathUtil.GetExecutableMetadata(shortcutPath);
        var registry = PathUtil.GetExecutableMetadata(registryPath);
        return Matches(shortcut.OriginalFileName, registry.OriginalFileName) &&
            Matches(shortcut.ProductName, registry.ProductName) &&
            Matches(shortcut.CompanyName, registry.CompanyName);

        static bool Matches(string? left, string? right) =>
            !string.IsNullOrWhiteSpace(left) && string.Equals(left.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsRegistryInstaller(RegistryAppInfo info) =>
        InstallerSuffix.IsMatch(Path.GetFileNameWithoutExtension(info.LaunchTarget)) &&
        InstallerSuffix.IsMatch(info.FileDescription.Trim());
}
