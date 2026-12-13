using System.Text.RegularExpressions;
using SoftIndex.Models;

namespace SoftIndex.Services;

public static class AppEnricher
{
    public static void Enrich(AppEntry app)
    {
        app.Name = CleanDisplayName(app.Name);
        if (string.IsNullOrWhiteSpace(app.Name))
        {
            app.Name = NameCleaner.Clean(Path.GetFileNameWithoutExtension(app.LaunchTarget));
        }

        app.Publisher = app.Publisher.Trim();
        app.Version = app.Version.Trim();
        if (app.Version.Length == 0 && app.LaunchKind == "exe")
        {
            app.Version = PathUtil.GetExecutableMetadata(app.LaunchTarget).Version.Split('+', 2)[0];
        }
        app.InstallPath = app.InstallPath.Trim();
        app.FolderPath = PathUtil.DirectoryExists(app.FolderPath) ? app.FolderPath : "";
        if (string.IsNullOrWhiteSpace(app.FolderPath) && PathUtil.DirectoryExists(app.InstallPath))
        {
            app.FolderPath = app.InstallPath;
        }
        if (string.IsNullOrWhiteSpace(app.FolderPath) && PathUtil.FileExists(app.LaunchTarget))
        {
            app.FolderPath = PathUtil.DirectoryOf(app.LaunchTarget);
        }
        if (string.IsNullOrWhiteSpace(app.WorkingDirectory) || !PathUtil.DirectoryExists(app.WorkingDirectory))
        {
            app.WorkingDirectory = app.FolderPath;
        }

        if (string.IsNullOrWhiteSpace(app.IconSource) && PathUtil.FileExists(app.LaunchTarget))
        {
            app.IconSource = app.LaunchTarget;
        }

        if (string.IsNullOrWhiteSpace(app.Id))
        {
            app.Id = AppIdentity.CreateId(app);
        }

        var gameGenres = GameCatalog.Identify(app, out var matchesGameTitle);
        var (category, description, knowledgeAliases, reviewReason) = KnowledgeBase.Classify(app, gameGenres, matchesGameTitle);
        app.Category = CategoryCatalog.Exists(category) ? category : "other";
        app.CategoryReviewReason = reviewReason;
        app.GameGenres = app.Category == "game" ? gameGenres : [];
        app.Description = description.Chinese;
        app.EnglishDescription = description.English;

        var aliases = new List<string>();
        aliases.AddRange(app.Aliases);
        aliases.AddRange(knowledgeAliases);
        aliases.Add(app.Name);
        if (!string.IsNullOrWhiteSpace(app.ExePath))
        {
            aliases.Add(Path.GetFileNameWithoutExtension(app.ExePath));
        }
        if (!string.IsNullOrWhiteSpace(app.ProductName))
        {
            aliases.Add(app.ProductName);
        }
        app.Aliases = aliases
            .Where(a => !string.IsNullOrWhiteSpace(a) && a.Trim().Length > 1)
            .Select(a => a.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(24)
            .ToList();

        if (string.IsNullOrWhiteSpace(app.Description))
        {
            app.Description = ContainsChinese(app.FileDescription) && app.FileDescription.Length <= 60
                ? app.FileDescription
                : KnowledgeBase.CategoryFallback(app.Category).Chinese;
        }

        if (app.Description.Length > 120)
        {
            app.Description = app.Description[..118] + "…";
        }

        RecalculateSearch(app);
    }

    public static void EnsureEnglishDescription(AppEntry app)
    {
        if (!string.IsNullOrWhiteSpace(app.EnglishDescription)) return;
        app.EnglishDescription = KnowledgeBase.Classify(app).Description.English;
        RecalculateSearch(app);
    }

    public static void RecalculateSearch(AppEntry app)
    {
        var category = CategoryCatalog.Get(app.Category);
        var purposes = KnowledgeBase.GetPurposeSearchTerms(app);
        var romanized = app.Aliases.Concat(purposes)
            .Where(term => term != app.Name && ContainsChinese(term))
            .Distinct().Select(term => KnowledgeBase.ToPinyin(term).Pinyin);
        app.SearchPurposeTerms = purposes.Concat(romanized).Where(term => term.Length > 1)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        (app.Pinyin, app.Initials) = KnowledgeBase.ToPinyin(app.Name);
        string[] fields = [app.Name, .. app.Aliases, app.Publisher, app.Version, category.Name, category.EnglishName,
            app.Description, app.EnglishDescription, app.InstallPath, app.ProductName, app.FileDescription,
            .. app.SearchPurposeTerms, app.Pinyin, app.Initials];
        app.SearchText = string.Join(" ", fields);
        // Preserve field boundaries so "alpha" + "beta" cannot match "habe".
        app.SearchKey = string.Join(" ", fields.Select(KnowledgeBase.NormalizeForSearch)
            .Where(term => term.Length > 0).Distinct());
    }

    private static string CleanDisplayName(string name)
    {
        var value = (name ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        value = Regex.Replace(value, @"\s+", " ");
        return value;
    }

    private static bool ContainsChinese(string? text)
    {
        return !string.IsNullOrWhiteSpace(text) && text.Any(c => c >= 0x4E00 && c <= 0x9FFF);
    }

}
