using System.IO;
using System.Globalization;
using SoftIndex.Models;
using SoftIndex.Services;
using Xunit;

namespace SoftIndex.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("SoftIndex.Settings-");

    [Fact]
    public void LanguageChangesPreserveExistingSettingsAndTranslateCachedApps()
    {
        var store = new DataStore(_directory.FullName);
        var settings = new AppSettings { Favorites = { ["chrome"] = true }, CategoryOverrides = { ["chrome"] = "office" } };
        Assert.True(store.SaveSettings(settings));
        Assert.True(store.SaveCache(new CacheDocument
        {
            Apps = [new AppEntry { Id = "chrome", Name = "Google Chrome", Description = "网页浏览器", Category = "network" }],
            Sources = new ScanSources(),
        }));
        var repository = new AppRepository(store, _ => [], _ => Task.FromResult(new InventoryResult([], [])));
        Assert.Contains("browser", Assert.Single(repository.Apps).EnglishDescription);
        Assert.Equal("zh-CN", AppLanguage.Resolve("system", CultureInfo.GetCultureInfo("zh-TW")));
        Assert.Equal("en-US", AppLanguage.Resolve("system", CultureInfo.GetCultureInfo("en-GB")));
        Assert.True(repository.SetLanguage("en-US"));
        Assert.Equal("en-US", repository.Language);
        Assert.False(repository.SetLanguage("invalid"));
        Assert.True(repository.ToggleFavorite("chrome", true));
        var saved = store.LoadSettings();
        Assert.Equal("en-US", saved.Language);
        Assert.True(saved.Favorites["chrome"]);
        Assert.Equal("office", saved.CategoryOverrides["chrome"]);
    }

    [Fact]
    public void FailedSaveLeavesPreviousSettingsAndCategoryInPlace()
    {
        var store = new DataStore(_directory.FullName);
        Assert.True(store.SaveSettings(new AppSettings()));
        var app = new AppEntry { Id = "orchid", Name = "Orchid", Category = "other" };
        Assert.True(store.SaveCache(new CacheDocument { Apps = [app], Sources = new ScanSources() }));
        var repository = new AppRepository(store, _ => [], _ => Task.FromResult(new InventoryResult([], [])));

        using (File.Open(store.SettingsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.False(repository.ToggleFavorite(app.Id, true));
            Assert.Null(repository.SetCategory(app.Id, "office"));
        }

        Assert.Empty(repository.Settings.Favorites);
        Assert.Empty(repository.Settings.CategoryOverrides);
        Assert.Equal("other", repository.Find(app.Id)!.Category);
        Assert.Empty(store.LoadSettings().Favorites);

        Assert.True(repository.ToggleFavorite(app.Id, true));
        Assert.Equal("office", repository.SetCategory(app.Id, "office")!.Category);
        var reopened = new AppRepository(new DataStore(_directory.FullName), _ => [],
            _ => Task.FromResult(new InventoryResult([], [])));
        Assert.True(reopened.Settings.Favorites[app.Id]);
        Assert.Equal("office", reopened.Find(app.Id)!.Category);
    }

    [Fact]
    public void LoadRecoversBackupAndKeepsDamagedSettingsFile()
    {
        var store = new DataStore(_directory.FullName);
        var previous = new AppSettings { Favorites = { ["old"] = true } };
        Assert.True(store.SaveSettings(previous));
        Assert.True(store.SaveSettings(new AppSettings { Favorites = { ["new"] = true } }));
        File.WriteAllText(store.SettingsPath, "damaged settings");

        var reopened = new DataStore(_directory.FullName);
        var recovered = reopened.LoadSettings();

        Assert.True(recovered.Favorites["OLD"]);
        Assert.NotNull(reopened.SettingsLoadWarning);
        Assert.True(reopened.SaveSettings(recovered));
        var backup = Assert.Single(_directory.GetFiles("settings.json.unreadable-*.bak"));
        Assert.Equal("damaged settings", File.ReadAllText(backup.FullName));
        Assert.Null(reopened.SettingsLoadWarning);
    }

    [Fact]
    public void MissingSettingsRecoverBackupAndDiscardInvalidCategoryAndDuplicateHistory()
    {
        var store = new DataStore(_directory.FullName);
        Assert.True(store.SaveSettings(new AppSettings
        {
            Favorites = { ["orchid"] = true },
            CategoryOverrides = { ["orchid"] = "invalid" },
            Recent = [new() { Id = "old" }, new() { Id = "OLD", UsedAt = DateTime.UnixEpoch }],
        }));
        File.Move(store.SettingsPath, store.SettingsPath + ".bak");
        var saved = store.LoadSettings();
        Assert.True(saved.Favorites["orchid"]);
        Assert.Empty(saved.CategoryOverrides);
        Assert.Equal(DateTime.UnixEpoch, Assert.Single(saved.Recent).UsedAt);
        Assert.NotNull(store.SettingsLoadWarning);
    }

    [Fact]
    public void ManualCorrectionReplacesGenericDescriptionAndSearchTermsButKeepsSpecificOnes()
    {
        var store = new DataStore(_directory.FullName);
        Assert.True(store.SaveCache(new CacheDocument
        {
            Apps = [new() { Id = "unknown", Name = "Cloud Browser" }, new() { Id = "known", Name = "必剪" }],
        }));
        var repository = new AppRepository(store, _ => [], _ => Task.FromResult(new InventoryResult([], [])));
        var changed = repository.SetCategory("unknown", "study")!;
        Assert.Equal(KnowledgeBase.CategoryFallback("study").Chinese, changed.Description);
        Assert.Contains("学习教育", changed.SearchKey);
        Assert.DoesNotContain("网络工具", changed.SearchKey);
        Assert.DoesNotContain("networking", changed.SearchKey);
        Assert.Contains("networking", repository.SetCategory("unknown", "auto")!.SearchKey);
        Assert.Contains("剪辑", repository.SetCategory("known", "media")!.Description);
    }

    [Fact]
    public async Task BlockedSettingsDoNotLoseTheCacheNeededForMigration()
    {
        var store = new DataStore(_directory.FullName);
        Assert.True(store.SaveCache(new CacheDocument { Apps = [new() { Id = "old", Name = "Orchid" }] }));
        Assert.True(store.SaveSettings(new AppSettings { Favorites = { ["old"] = true } }));
        using (File.Open(store.SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var repository = new AppRepository(store, _ => [], _ => Task.FromResult(new InventoryResult([], [])));
            await repository.RefreshAsync(null, CancellationToken.None);
            Assert.Contains("已保留上次索引", repository.LastError);
            Assert.Equal("old", Assert.Single(store.LoadCache()!.Apps).Id);
        }
        Assert.True(new DataStore(_directory.FullName).LoadSettings().Favorites["old"]);
    }

    [Fact]
    public void ReadFailureNeverOverwritesExistingSettings()
    {
        var store = new DataStore(_directory.FullName);
        Assert.True(store.SaveSettings(new AppSettings { Favorites = { ["old"] = true } }));
        var reopened = new DataStore(_directory.FullName);

        using (File.Open(store.SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Empty(reopened.LoadSettings().Favorites);
        }

        Assert.False(reopened.SaveSettings(new AppSettings()));
        Assert.True(store.LoadSettings().Favorites["old"]);
    }

    [Fact]
    public async Task ManualCategorySurvivesRefreshAndCanReturnToAutomatic()
    {
        var path = Path.Combine(_directory.FullName, "northwind.exe");
        File.WriteAllBytes(path, []);
        var entry = new RegistryAppInfo
        {
            Name = "Northwind",
            LaunchTarget = path,
            FileDescription = "An audio editor",
        };
        var store = new DataStore(_directory.FullName);
        var repository = new AppRepository(store, _ => [entry],
            _ => Task.FromResult(new InventoryResult([], [])));

        await repository.RefreshAsync(null, CancellationToken.None);
        var app = Assert.Single(repository.Apps);
        Assert.Equal("media", app.Category);
        Assert.Equal("security", repository.SetCategory(app.Id, "security")!.Category);

        await repository.RefreshAsync(null, CancellationToken.None);
        Assert.Equal("security", Assert.Single(repository.Apps).Category);
        Assert.Equal("media", Assert.Single(store.LoadCache()!.Apps).Category);
        Assert.Equal("media", repository.SetCategory(app.Id, "auto")!.Category);
        Assert.Empty(store.LoadSettings().CategoryOverrides);
    }

    [Theory]
    [InlineData("https://softindex.local/index.html", true)]
    [InlineData("https://softindex.local/another.html", false)]
    [InlineData("https://softindex.local.example/index.html", false)]
    [InlineData("https://icons.softindex.local/index.html", false)]
    [InlineData("about:blank", false)]
    [InlineData(null, false)]
    public void DesktopBridgeAllowsOnlyItsOwnPage(string? source, bool allowed)
    {
        Assert.Equal(allowed, MainWindow.IsTrustedUiPage(source));
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
