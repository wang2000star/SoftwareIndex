using System.IO;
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

    private string CreateExe(string name)
    {
        var path = Path.Combine(_directory.FullName, name);
        File.WriteAllBytes(path, []);
        return path;
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
