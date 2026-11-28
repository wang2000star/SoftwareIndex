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

        app.IsGame = app.IsGame ||
                     LooksLikeGame(app.Name, app.InstallPath, app.ExePath, app.Publisher) ||
                     app.LaunchKind == "steam";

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
        app.SearchPurposeTerms = KnowledgeBase.GetPurposeSearchTerms(app);
        app.SearchText = string.Join(" ",
            app.Name,
            string.Join(" ", app.Aliases),
            app.Publisher,
            app.Version,
            category.Name,
            category.EnglishName,
            app.Description,
            app.EnglishDescription,
            app.InstallPath,
            app.ProductName,
            app.FileDescription,
            string.Join(" ", app.SearchPurposeTerms)).Trim();
        (app.Pinyin, app.Initials) = KnowledgeBase.ToPinyin(app.Name);
        app.SearchKey = KnowledgeBase.NormalizeForSearch(
            app.SearchText + " " + app.Pinyin + " " + app.Initials);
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

    private static bool LooksLikeGame(string name, string installPath, string exePath, string publisher)
    {
        var text = $"{name} {installPath} {exePath} {publisher}".ToLowerInvariant();
        return text.Contains("steamapps\\common") ||
               text.Contains("epic games\\") ||
               text.Contains("\\games\\") ||
               text.Contains("游戏");
    }
}
