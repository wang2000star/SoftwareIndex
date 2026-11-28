using System.IO;
using System.Text.Json;
using SoftIndex.Models;
using SoftIndex.Services;
using Xunit;

namespace SoftIndex.Tests;

public sealed class InventoryTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("SoftIndex.Inventory-");

    [Fact]
    public void SameNameDoesNotMergeDifferentTargetsOrAppIds()
    {
        var one = CreateExe("orchid-one.exe");
        var two = CreateExe("orchid-two.exe");
        var sources = new ScanSources
        {
            Shortcuts =
            [
                new() { Name = "Orchid Suite", TargetPath = one },
                new() { Name = "Orchid Suite", TargetPath = two },
                new() { Name = "Orchid Suite", TargetPath = one, Arguments = "--profile alternate" },
            ],
            Registry =
            [
                new() { Name = "Orchid Suite", LaunchTarget = one, Publisher = "Orchid" },
            ],
            StartApps =
            [
                new() { Name = "Orchid Suite", Aumid = "Test.Orchid_123!App1", IsUwp = true },
                new() { Name = "Orchid Suite", Aumid = "Test.Orchid_123!App2", IsUwp = true },
                new() { Name = "Second Orchid Name", Aumid = "Test.Orchid_123!App2", IsUwp = true },
            ],
        };

        var apps = AppMerger.Merge(sources);

        Assert.Equal(5, apps.Count);
        Assert.Equal(apps.Count, apps.Select(app => app.Id).Distinct().Count());
        var merged = Assert.Single(apps, app => app.LaunchTarget == one && app.Arguments.Length == 0);
        Assert.Equal("Orchid", merged.Publisher);
        Assert.Equal("startmenu+registry", merged.Source);
        Assert.Equal(AppIdentity.CreateId(new AppEntry { LaunchTarget = one, LaunchKind = "exe" }), merged.Id);
    }

    [Theory]
    [InlineData("""{"shortcuts":[],"startApps":null}""", true, false)]
    [InlineData("""{"shortcuts":null,"startApps":[]}""", false, true)]
    [InlineData("""{"shortcuts":[null],"startApps":[]}""", false, true)]
    [InlineData("""{"shortcuts":{"name":"Orchid"},"startApps":[]}""", false, true)]
    [InlineData("""{"shortcuts":[],"startApps":[{"name":"Orchid","aumid":4}]}""", true, false)]
    [InlineData("not JSON", false, false)]
    public void InventoryDistinguishesEmptySourcesFromFailures(string json, bool shortcutsSucceeded, bool storeSucceeded)
    {
        var result = WindowsInventoryScanner.ParseOutput(json);
        Assert.Equal(shortcutsSucceeded, result.Shortcuts is not null);
        Assert.Equal(storeSucceeded, result.StartApps is not null);
    }

    [Fact]
    public async Task PartialScanKeepsFailedSourceAndRefreshesSuccessfulOnes()
    {
        var store = new DataStore(_directory.FullName);
        var oldShortcut = new ShortcutInfo { Name = "Orchid", TargetPath = CreateExe("orchid.exe") };
        var oldStoreApp = new StartAppInfo { Name = "Old Packaged App", Aumid = "Old_123!App", IsUwp = true };
        var previous = new ScanSources { Registry = [], Shortcuts = [oldShortcut], StartApps = [oldStoreApp] };
        var timestamp = new DateTime(2026, 11, 27, 7, 0, 0, DateTimeKind.Local);
        Assert.True(store.SaveCache(new CacheDocument
        {
            Apps = AppMerger.Merge(previous),
            ScannedAt = timestamp,
            Sources = previous,
        }));
        var repository = new AppRepository(store, _ => [],
            _ => Task.FromResult(new InventoryResult(null, [])));

        await repository.RefreshAsync(null, CancellationToken.None);

        Assert.Equal(timestamp, repository.CachedAt);
        Assert.Contains("开始菜单", repository.LastError);
        Assert.Equal(oldShortcut.TargetPath, Assert.Single(repository.Apps).LaunchTarget);
        var disk = Assert.IsType<CacheDocument>(store.LoadCache());
        Assert.Equal(oldShortcut.TargetPath, Assert.Single(disk.Sources!.Shortcuts!).TargetPath);
        Assert.Empty(disk.Sources.StartApps!);
    }

    [Fact]
    public async Task LegacyIndexSurvivesPartialScanWithoutSourceSnapshots()
    {
        var store = new DataStore(_directory.FullName);
        var app = new AppEntry { Id = "old-id", Name = "Orchid", LaunchTarget = CreateExe("orchid.exe") };
        Assert.True(store.SaveCache(new CacheDocument { Apps = [app] }));
        var originalCache = File.ReadAllText(store.CachePath);
        var repository = new AppRepository(store, _ => [],
            _ => Task.FromResult(new InventoryResult(null, [])));

        await repository.RefreshAsync(null, CancellationToken.None);

        Assert.Equal("old-id", Assert.Single(repository.Apps).Id);
        Assert.Equal(originalCache, File.ReadAllText(store.CachePath));
    }

    [Theory]
    [InlineData("A lightweight PDF reader", "office")]
    [InlineData("便携硬件监控软件", "hardware")]
    [InlineData("A word processor and a screen recorder", "other")]
    [InlineData("Utility software", "other")]
    public void ClearProductPurposeCanClassifyUnfamiliarApps(string description, string expectedCategory)
    {
        var app = new AppEntry { Name = "Northwind", FileDescription = description };
        Assert.Equal(expectedCategory, KnowledgeBase.Classify(app).Category);
    }

    [Theory]
    [InlineData("Hearthstone", "", "", "", false, "game", "")]
    [InlineData("Dahlia", "", "", "A lightweight PDF reader", false, "office", "")]
    [InlineData("Dahlia", "", "Docker Desktop", "", false, "dev", "")]
    [InlineData("Dahlia", "Visual Studio Team", "", "", false, "dev", "publisher")]
    [InlineData("Dahlia", "", "", "Works with Docker", false, "dev", "indirect")]
    [InlineData("Research Compiler", "", "", "", false, "dev", "keywords")]
    [InlineData("Cloud Browser", "", "", "", false, "network", "closeScores")]
    [InlineData("Dahlia", "", "", "A word processor and a screen recorder", false, "other", "conflictingMetadata")]
    [InlineData("Dahlia", "", "", "", true, "system", "storeOnly")]
    [InlineData("Dahlia", "", "", "", false, "other", "insufficient")]
    public void ClassificationReviewReflectsTheEvidence(string name, string publisher, string productName,
        string description, bool isStore, string category, string reason)
    {
        var app = new AppEntry { Name = name, Publisher = publisher, ProductName = productName,
            FileDescription = description, IsStore = isStore };

        AppEnricher.Enrich(app);

        Assert.Equal(category, app.Category);
        Assert.Equal(reason, app.CategoryReviewReason);
    }

    [Theory]
    [InlineData("必剪", "")]
    [InlineData("必剪桌面版", "")]
    [InlineData("Bcut", "")]
    [InlineData("Video Studio", "Bcut.exe")]
    public void BcutIsSearchableByItsEditingPurpose(string name, string executable)
    {
        var app = new AppEntry { Name = name, ExePath = executable };

        AppEnricher.Enrich(app);

        Assert.Equal("design", app.Category);
        Assert.Empty(app.CategoryReviewReason!);
        Assert.Contains("剪辑", app.SearchKey);
        Assert.Contains("videoediting", app.SearchKey);
        Assert.Contains("必剪", app.Aliases);
    }

    [Theory]
    [InlineData("Video editing with a timeline", "剪辑", "videoeditor")]
    [InlineData("影片剪輯工具", "剪辑", "videoediting")]
    [InlineData("A lightweight screen recorder", "录屏", "screenrecording")]
    [InlineData("屏幕截图工具", "截屏", "screenshot")]
    [InlineData("A compact PDF viewer", "pdf阅读", "pdfreader")]
    public void PurposeSearchFindsUnfamiliarAppsInEitherLanguage(string description, string chinese, string english)
    {
        var app = new AppEntry { Name = "Northwind", FileDescription = description };

        AppEnricher.Enrich(app);

        Assert.Contains(chinese, app.SearchKey);
        Assert.Contains(english, app.SearchKey);
    }

    [Fact]
    public void GenericMediaDescriptionsDoNotGetEditingOrRecordingSearchTerms()
    {
        var app = new AppEntry { Name = "Northwind", FileDescription = "Portable media player" };
        AppEnricher.Enrich(app);
        Assert.DoesNotContain("剪辑", app.SearchKey);
        Assert.DoesNotContain("录屏", app.SearchKey);
    }

    [Theory]
    [InlineData("雀魂麻将", "client.exe", "Catfood Studio", "", "Mahjong Soul")]
    [InlineData("雀魂麻將(MahjongSoul)", "client.exe", "Catfood Studio", "", "Mahjong Soul")]
    [InlineData("Mahjong Soul", "client.exe", "Yostar", "", "Mahjong Soul")]
    [InlineData("Game Client", "MahjongSoul.exe", "Catfood Studio", "", "Mahjong Soul")]
    [InlineData("炉石传说", "client.exe", "Blizzard Entertainment", "", "Hearthstone")]
    [InlineData("爐石戰記", "client.exe", "Blizzard Entertainment", "", "Hearthstone")]
    [InlineData("Hearthstone", "client.exe", "Blizzard Entertainment", "", "Hearthstone")]
    [InlineData("Game Client", "Hearthstone.exe", "Blizzard Entertainment", "", "Hearthstone")]
    [InlineData("Game Client", "client.exe", "Catfood Studio", "Mahjong Soul", "Mahjong Soul")]
    public void EnrichmentRecognizesKnownGames(string name, string executable, string publisher, string productName,
        string englishAlias)
    {
        var app = new AppEntry { Name = name, ExePath = executable, Publisher = publisher, ProductName = productName };

        AppEnricher.Enrich(app);

        Assert.Equal("game", app.Category);
        Assert.Contains(englishAlias, app.Aliases);
    }

    [Theory]
    [InlineData("Valorant", "", "fps")]
    [InlineData("Hearthstone", "", "card", "strategy")]
    [InlineData("雀魂麻将", "", "tabletop", "casual")]
    [InlineData("Apex Legends", "", "fps")]
    [InlineData("最终幻想14", "", "mmo", "rpg")]
    [InlineData("Hollow Knight", "", "platformer", "adventure")]
    [InlineData("都市：天际线", "", "simulation")]
    [InlineData("极限竞速：地平线 5", "", "racing")]
    [InlineData("osu!", "", "rhythm")]
    [InlineData("Battle.net", "", "launcher")]
    [InlineData("EA app", "", "launcher")]
    [InlineData("GOG GALAXY", "", "launcher")]
    [InlineData("WeGame", "", "launcher")]
    [InlineData("蒸汽平台", "", "launcher")]
    [InlineData("HoYoPlay", "", "launcher")]
    [InlineData("腾讯 START 云游戏", "", "launcher")]
    [InlineData("Rockstar Games Launcher", "", "launcher")]
    [InlineData("GeForce NOW", "", "launcher")]
    [InlineData("Northwind", "An indie first-person shooter", "fps")]
    [InlineData("Orchard", "A casual racing game", "casual", "racing")]
    [InlineData("Hummingbird", "多人在线卡牌对战游戏", "card")]
    public void GamesExposeTheirGenres(string name, string description, params string[] expected)
    {
        var app = new AppEntry { Name = name, FileDescription = description };

        AppEnricher.Enrich(app);

        Assert.Equal("game", app.Category);
        Assert.Equal(expected, app.GameGenres);
    }

    [Fact]
    public void GameGenreRulesDoNotTreatFpsMonitoringOrCardReadersAsGames()
    {
        foreach (var app in new[] {
            new AppEntry { Name = "FPS Monitor", FileDescription = "Hardware monitoring utility" },
            new AppEntry { Name = "Card Console", FileDescription = "USB card reader" },
            new AppEntry { Name = "Visual Studio Code", FileDescription = "Source code editor" }
        })
        {
            AppEnricher.Enrich(app);
            Assert.NotEqual("game", app.Category);
            Assert.Empty(app.GameGenres!);
        }
    }

    [Fact]
    public void StudioInPublisherNameAloneIsNotEvidenceOfDeveloperSoftware()
    {
        var app = new AppEntry { Name = "Fir Grove", Publisher = "Orchid Studio" };
        Assert.Equal("other", KnowledgeBase.Classify(app).Category);
    }

    [Fact]
    public void InstalledSteamGameWithoutKnownExecutableUsesItsLaunchId()
    {
        var folder = _directory.CreateSubdirectory(@"SteamLibrary\steamapps\common\Unknown Game").FullName;
        var uri = RegistryScanner.GetSteamLaunchTarget("Steam App 12345", folder);
        Assert.Equal("steam://rungameid/12345", uri);
        Assert.Empty(RegistryScanner.GetSteamLaunchTarget("Steam App 12345", _directory.FullName));
        Assert.Empty(RegistryScanner.GetSteamLaunchTarget("Steam App 0", folder));
        Assert.Empty(RegistryScanner.GetSteamLaunchTarget("Other App 12345", folder));
        Assert.False(RegistryScanner.IsSteamLaunchTarget("steam://store/12345"));
        Assert.False(RegistryScanner.IsSteamLaunchTarget("steam://rungameid/12345?"));

        var info = new RegistryAppInfo
        {
            Name = "Unknown Game",
            InstallLocation = folder,
            LaunchKind = "steam",
            LaunchTarget = uri,
        };
        var app = Assert.Single(AppMerger.Merge(new ScanSources { Registry = [info] }));
        Assert.Equal("game", app.Category);
        Assert.Empty(app.GameGenres!);
        Assert.Equal("gameHint", app.CategoryReviewReason);
        Assert.Equal(KnowledgeBase.CategoryFallback("game").Chinese, app.Description);
        Assert.Equal(uri, app.LaunchTarget);
        Assert.Equal(folder, app.FolderPath);
        Assert.Empty(app.ExePath);

        var executable = Path.Combine(folder, "game.exe");
        File.WriteAllBytes(executable, []);
        var shortcut = new ShortcutInfo { Name = info.Name, TargetPath = executable };
        var merged = Assert.Single(AppMerger.Merge(new ScanSources { Shortcuts = [shortcut], Registry = [info] }));
        Assert.Equal("game", merged.Category);
        Assert.Equal(executable, merged.LaunchTarget);
        Assert.Equal(AppIdentity.CreateId(new AppEntry { LaunchTarget = executable }), merged.Id);
    }

    [Theory]
    [InlineData("Orchard", "Orchard", @"bin\game.exe", false, true)]
    [InlineData("Orchard", "Orchard", @"bin\game.exe", true, false)]
    [InlineData("OrchardDLC", "Orchard", @"bin\game.exe", false, false)]
    [InlineData("UE_5.7", "UE_5.7", @"bin\game.exe", false, false)]
    [InlineData("Orchard", "Orchard", @"..\outside.exe", false, false)]
    public void EpicManifestsIndexOnlyCompletedGames(string artifact, string mainArtifact, string executable,
        bool incomplete, bool expected)
    {
        var location = _directory.CreateSubdirectory("Orchard").FullName;
        var bin = Directory.CreateDirectory(Path.Combine(location, "bin"));
        var game = Path.Combine(bin.FullName, "game.exe");
        File.WriteAllBytes(game, []);
        CreateExe("outside.exe");
        var manifest = JsonSerializer.SerializeToElement(new
        {
            DisplayName = "Orchard",
            AppName = artifact,
            MainGameAppName = mainArtifact,
            InstallLocation = location,
            LaunchExecutable = executable,
            CatalogNamespace = "orchard-releases",
            CatalogItemId = "0412",
            bIsIncompleteInstall = incomplete,
        });

        var parsed = EpicGameScanner.ReadManifest(manifest);

        if (!expected)
        {
            Assert.Null(parsed);
            return;
        }
        var entry = Assert.IsType<RegistryAppInfo>(parsed);
        var shortcut = new ShortcutInfo { Name = "Orchard", TargetPath = game };
        var app = Assert.Single(AppMerger.Merge(new ScanSources { Registry = [entry], Shortcuts = [shortcut] }));
        Assert.Equal(game, app.LaunchTarget);
        Assert.Equal("game", app.Category);
        Assert.Equal("com.epicgames.launcher://apps/orchard-releases%3A0412%3AOrchard?action=launch&silent=true",
            app.EpicLaunchTarget);
        Assert.True(EpicGameScanner.IsLaunchTarget(app.EpicLaunchTarget));
        Assert.False(EpicGameScanner.IsLaunchTarget(app.EpicLaunchTarget + "&other=1"));
    }

    [Fact]
    public void MicrosoftGameMarkerClassifiesAnUnfamiliarPackagedGame()
    {
        var inventory = WindowsInventoryScanner.ParseOutput("""
            {"shortcuts":[],"startApps":[
              {"name":"Unknown title","aumid":"Game.Orchard_ab12!Game","isUwp":true,"isGameHint":true},
              {"name":"Unknown tool","aumid":"Tool.Orchard_ab12!App","isUwp":true}
            ]}
            """);

        var apps = AppMerger.Merge(new ScanSources { Shortcuts = inventory.Shortcuts, StartApps = inventory.StartApps });
        var game = Assert.Single(apps, app => app.Name == "Unknown title");
        Assert.Equal("game", game.Category);
        Assert.Empty(game.CategoryReviewReason!);
        Assert.Equal("system", Assert.Single(apps, app => app.Name == "Unknown tool").Category);
    }

    [Fact]
    public void LoadingAnOlderIndexUpdatesGameGenresAndKeepsManualCategory()
    {
        var store = new DataStore(_directory.FullName);
        Assert.True(store.SaveCache(new CacheDocument
        {
            Apps =
            [
                new() { Id = "auto", Name = "炉石传说", Category = "other" },
                new() { Id = "manual", Name = "雀魂麻将", Category = "dev" },
            ],
            Sources = new ScanSources(),
        }));
        Assert.True(store.SaveSettings(new AppSettings { CategoryOverrides = { ["manual"] = "study" } }));

        var repository = new AppRepository(store, _ => [], _ => Task.FromResult(new InventoryResult([], [])));

        var automatic = Assert.Single(repository.Apps, app => app.Id == "auto");
        Assert.Equal("game", automatic.Category);
        Assert.Contains("card", automatic.GameGenres!);
        var manual = Assert.Single(repository.Apps, app => app.Id == "manual");
        Assert.Equal("study", manual.Category);
        Assert.Equal("game", repository.SetCategory(manual.Id, "auto")?.Category);
        Assert.Contains("tabletop", manual.GameGenres!);
    }

    [Fact]
    public void LegacyClassificationConfidenceIsRebuiltBeforeApplyingManualCategories()
    {
        var store = new DataStore(_directory.FullName);
        Assert.True(store.SaveCache(new CacheDocument
        {
            Apps = [new() { Id = "dahlia", Name = "Dahlia", Category = "other", GameGenres = [] }],
            Sources = new ScanSources(),
        }));
        Assert.True(store.SaveSettings(new AppSettings { CategoryOverrides = { ["dahlia"] = "office" } }));

        var repository = new AppRepository(store, _ => [], _ => Task.FromResult(new InventoryResult([], [])));

        var app = Assert.Single(repository.Apps);
        Assert.Equal("office", app.Category);
        Assert.Equal("insufficient", app.CategoryReviewReason);
        Assert.Equal("other", repository.SetCategory(app.Id, "auto")?.Category);
        Assert.Equal("insufficient", app.CategoryReviewReason);
        Assert.Empty(store.LoadSettings().CategoryOverrides);
    }

    private string CreateExe(string name)
    {
        var path = Path.Combine(_directory.FullName, name);
        File.WriteAllBytes(path, []);
        return path;
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
