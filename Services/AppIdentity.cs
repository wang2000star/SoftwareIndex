using SoftIndex.Models;

namespace SoftIndex.Services;

public static class AppIdentity
{
    public static string CreateId(AppEntry app)
    {
        return "a" + PathUtil.ShortHash(Key(app));
    }

    public static string Key(AppEntry app)
    {
        // Shell identifiers and Steam URIs are independent of the directory we started in.
        var target = app.LaunchKind is "appsfolder" or "steam"
            ? app.LaunchTarget.Trim().ToLowerInvariant()
            : PathUtil.NormalizeTarget(app.LaunchTarget);
        return $"{app.LaunchKind}|{target}|{app.Arguments.Trim().ToLowerInvariant()}";
    }

    // Before 1.0.5 shell app IDs were treated as relative paths. Use the previous
    // index to recover the actual ID even if the working directory has changed.
    internal static Dictionary<string, string> GetRedirects(List<AppEntry> previous, List<AppEntry> current)
    {
        var active = current.Select(app => app.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var redirects = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var ambiguous = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Redirect(string oldId, string id)
        {
            if (string.IsNullOrWhiteSpace(oldId) || active.Contains(oldId) || ambiguous.Contains(oldId)) return;
            if (redirects.TryGetValue(oldId, out var target) && target != id)
            {
                redirects.Remove(oldId);
                ambiguous.Add(oldId);
                return;
            }
            redirects[oldId] = id;
        }

        var previousByTarget = previous.Where(app => !active.Contains(app.Id))
            .ToLookup(CreateId, StringComparer.OrdinalIgnoreCase);
        foreach (var app in current)
        {
            foreach (var id in app.MergedAppIds)
            {
                Redirect(id, app.Id);
                foreach (var old in previousByTarget[id]) Redirect(old.Id, app.Id);
            }
            // Some merged entries used the registry ID and launched the shortcut with arguments.
            foreach (var old in previousByTarget[CreateId(app)]) Redirect(old.Id, app.Id);
            if (app.LaunchKind is not ("appsfolder" or "steam")) continue;

            // Also handle a missing cache when the user still launches from the same location.
            var legacyKey = $"{app.LaunchKind}|{PathUtil.NormalizeTarget(app.LaunchTarget)}|{app.Arguments.Trim().ToLowerInvariant()}";
            Redirect("a" + PathUtil.ShortHash(legacyKey), app.Id);
        }

        // Only transfer between version folders when there is one unambiguous
        // entry on each side. Side-by-side installations and profiles stay separate.
        var oldVersions = previous.Where(IsVersioned).ToLookup(VersionFamily, StringComparer.OrdinalIgnoreCase);
        foreach (var group in current.Where(IsVersioned).GroupBy(VersionFamily, StringComparer.OrdinalIgnoreCase))
        {
            var old = oldVersions[group.Key];
            if (group.Count() == 1 && old.Count() == 1)
                Redirect(old.Single().Id, group.Single().Id);
        }
        return redirects;
    }

    private static bool IsVersioned(AppEntry app)
    {
        if (app.LaunchKind != "exe" || !Path.IsPathFullyQualified(app.LaunchTarget)) return false;
        var folder = Path.GetFileName(Path.GetDirectoryName(app.LaunchTarget));
        if (folder is null) return false;
        if (folder.StartsWith("app-", StringComparison.OrdinalIgnoreCase)) folder = folder[4..];
        return Version.TryParse(folder, out _);
    }

    private static string VersionFamily(AppEntry app)
    {
        var root = Path.GetDirectoryName(Path.GetDirectoryName(app.LaunchTarget));
        return $"{root}|{Path.GetFileName(app.LaunchTarget)}|{app.Name}|{app.Arguments.Trim()}";
    }
}
