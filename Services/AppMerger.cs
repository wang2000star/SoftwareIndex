using System.Text.RegularExpressions;
using SoftIndex.Models;

namespace SoftIndex.Services;

public static class AppMerger
{
    private static readonly Regex TerminalNames = new(
        @"(command\s*prompt|命令提示符|powershell|native\s*tools|cross\s*tools|developer\s*command|git\s*bash|git\s*cmd|anaconda\s*prompt|visual\s*studio\s*installer|maintenance\s*tool|install\s*release|uninstall|卸载)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static List<AppEntry> Merge(RegistryScanResult registry, InventoryResult inventory)
    {
        var apps = new List<AppEntry>();
        var byKey = new Dictionary<string, AppEntry>(StringComparer.OrdinalIgnoreCase);

        foreach (var shortcut in inventory.Shortcuts)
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

        foreach (var info in registry.Launchable)
        {
            var key = AppIdentity.Key(new AppEntry
            {
                LaunchKind = info.LaunchKind,
                LaunchTarget = info.LaunchTarget,
            });

            if (byKey.TryGetValue(key, out var existing))
            {
                EnrichFromRegistry(existing, info);
                continue;
            }

            var app = CreateFromRegistry(info);
            byKey[key] = app;
            apps.Add(app);
        }

        AddPackagedAliasesAndUwp(apps, byKey, registry, inventory);
        Deduplicate(apps);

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

        var app = new AppEntry
        {
            Name = name,
            LaunchTarget = target,
            LaunchKind = "exe",
            Arguments = shortcut.Arguments ?? "",
            WorkingDirectory = working,
            FolderPath = PathUtil.DirectoryOf(target),
            ExePath = target,
            IconSource = icon,
            Source = "startmenu",
            IsGame = LooksLikeGame(name, working, target, ""),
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
            LaunchKind = info.LaunchKind,
            ExePath = info.LaunchTarget,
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

    private static void EnrichFromRegistry(AppEntry app, RegistryAppInfo info)
    {
        if (string.IsNullOrWhiteSpace(app.Publisher))
        {
            app.Publisher = info.Publisher;
        }
        if (string.IsNullOrWhiteSpace(app.Version))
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

    private static void AddPackagedAliasesAndUwp(List<AppEntry> apps, Dictionary<string, AppEntry> byKey,
        RegistryScanResult registry, InventoryResult inventory)
    {
        var existingNames = new HashSet<string>(
            apps.Select(a => NameCleaner.NormalizeName(a.Name)).Where(n => n.Length > 0),
            StringComparer.OrdinalIgnoreCase);

        var unresolvedByName = registry.All
            .Where(r => string.IsNullOrWhiteSpace(r.LaunchTarget) || !PathUtil.FileExists(r.LaunchTarget))
            .GroupBy(r => NameCleaner.NormalizeName(r.Name), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var start in inventory.StartApps)
        {
            if (JunkFilter.IsJunkUwp(start.Name) ||
                string.IsNullOrWhiteSpace(start.Aumid))
            {
                continue;
            }

            var isUwp = start.IsUwp;
            RegistryAppInfo? registryInfo = null;
            if (!isUwp)
            {
                if (!JunkFilter.IsLikelyPackagedAlias(start.Aumid))
                {
                    continue;
                }

                var normalized = NameCleaner.NormalizeName(start.Name);
                if (!unresolvedByName.TryGetValue(normalized, out registryInfo))
                {
                    // Packaged aliases are only added when they rescue an app that
                    // otherwise has no launch target; everything else is a duplicate.
                    continue;
                }
            }

            var normalizedName = NameCleaner.NormalizeName(start.Name);
            if (existingNames.Contains(normalizedName))
            {
                if (registryInfo is not null)
                {
                    var existing = apps.FirstOrDefault(a =>
                        NameCleaner.NormalizeName(a.Name).Equals(normalizedName, StringComparison.OrdinalIgnoreCase));
                    if (existing is not null)
                    {
                        existing.IconSource = ChooseIconSource(existing.IconSource,
                            registryInfo.IconSource, existing.LaunchTarget);
                    }
                }
                continue;
            }

            var app = new AppEntry
            {
                Name = NameCleaner.Clean(registryInfo?.Name ?? start.Name),
                Publisher = registryInfo?.Publisher ?? "",
                Version = registryInfo?.Version ?? "",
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
                ProductName = registryInfo?.ProductName ?? "",
                FileDescription = registryInfo?.FileDescription ?? "",
            };

            if (!string.IsNullOrWhiteSpace(registryInfo?.Name))
            {
                app.Aliases.Add(registryInfo.Name);
            }
            if (string.IsNullOrWhiteSpace(app.FolderPath))
            {
                app.FolderPath = "";
            }

            app.Id = AppIdentity.CreateId(app);
            apps.Add(app);
            byKey[AppIdentity.Key(app)] = app;
            existingNames.Add(normalizedName);
        }
    }

    private static void Deduplicate(List<AppEntry> apps)
    {
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = apps.Count - 1; i >= 0; i--)
        {
            var app = apps[i];
            var key = AppIdentity.Key(app);
            if (!seenIds.Add(app.Id) || !seenKeys.Add(key))
            {
                apps.RemoveAt(i);
            }
        }

        // The same program can appear both as a Start menu shortcut and as an
        // uninstall record (Chrome and Edge are common examples). Keep the copy
        // with the most useful metadata.
        var byName = apps
            .GroupBy(a => NameCleaner.NormalizeName(a.Name), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Key.Length > 0 && g.Count() > 1)
            .ToList();

        foreach (var group in byName)
        {
            var keep = group
                .OrderByDescending(MetadataScore)
                .ThenByDescending(a => a.Source.Contains("registry", StringComparison.OrdinalIgnoreCase))
                .First();
            foreach (var app in group)
            {
                if (!ReferenceEquals(app, keep))
                {
                    apps.Remove(app);
                }
            }
        }
    }

    private static int MetadataScore(AppEntry app)
    {
        var score = 0;
        if (!string.IsNullOrWhiteSpace(app.Publisher)) score += 3;
        if (!string.IsNullOrWhiteSpace(app.Version)) score += 3;
        if (!string.IsNullOrWhiteSpace(app.InstallPath)) score += 2;
        if (!string.IsNullOrWhiteSpace(app.FolderPath)) score += 1;
        if (!string.IsNullOrWhiteSpace(app.IconSource)) score += 1;
        if (app.Source.Contains("registry", StringComparison.OrdinalIgnoreCase)) score += 2;
        return score;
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

    private static bool LooksLikeGame(string name, string folder, string target, string publisher)
    {
        var text = $"{name} {folder} {target} {publisher}".ToLowerInvariant();
        return text.Contains("steamapps\\common") ||
               text.Contains("epic games\\") ||
               text.Contains("\\games\\") ||
               text.Contains("游戏");
    }
}
