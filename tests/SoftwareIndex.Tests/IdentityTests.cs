using System.IO;
using SoftIndex.Models;
using SoftIndex.Services;
using Xunit;

namespace SoftIndex.Tests;

public sealed class IdentityTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("SoftwareIndex.Id-");
    private const string Target = "Example.Orchid_123!Main";
    private readonly DataStore _store;

    public IdentityTests() => _store = new DataStore(_directory.FullName);

    private AppRepository Open() => new(_store, _ => [], _ => Task.FromResult(new InventoryResult([],
        [new() { Name = "New name", Aumid = Target, IsUwp = true }])));

    private void SavePreferences(string id)
    {
        Assert.True(_store.SaveSettings(new AppSettings
        {
            Favorites = { [id] = true }, CategoryOverrides = { [id] = "study" },
            Recent = [new() { Id = id, UsedAt = DateTime.UnixEpoch }], Language = "en-US",
        }));
    }

    private static void AssertPreferences(AppRepository repository, string expected)
    {
        var app = Assert.Single(repository.Apps);
        Assert.Equal(expected, app.Id);
        Assert.Equal("study", app.Category);
        Assert.Equal(expected, Assert.Single(repository.Settings.Favorites).Key);
        Assert.Equal(expected, Assert.Single(repository.Settings.CategoryOverrides).Key);
        var recent = Assert.Single(repository.Settings.Recent);
        Assert.Equal(expected, recent.Id);
        Assert.Equal(DateTime.UnixEpoch, recent.UsedAt);
        Assert.Equal("en-US", repository.Language);
    }

    [Theory]
    [InlineData("appsfolder", Target)]
    [InlineData("steam", "steam://rungameid/654321")]
    public void NonFileIdsAreIndependentOfWorkingDirectory(string kind, string target)
    {
        var app = new AppEntry { LaunchKind = kind, LaunchTarget = target };
        var key = $"{kind}|{target.ToLowerInvariant()}|";
        Assert.Equal(key, AppIdentity.Key(app));
        Assert.Equal("a" + PathUtil.ShortHash(key), AppIdentity.CreateId(app));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LockedFileKeepsOldIdsUntilACompleteSaveAndRestart(bool lockCache)
    {
        var old = new AppEntry { Id = "old-from-another-folder", Name = "Orchid", LaunchKind = "appsfolder", LaunchTarget = Target };
        Assert.True(_store.SaveCache(new CacheDocument { Apps = [old] }));
        SavePreferences(old.Id);
        var repository = Open();
        var oldCache = File.ReadAllBytes(_store.CachePath);
        var oldSettings = File.ReadAllBytes(_store.SettingsPath);
        using (File.Open(lockCache ? _store.CachePath : _store.SettingsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await repository.RefreshAsync(null, CancellationToken.None);
        }
        Assert.Contains("已保留上次索引", repository.LastError);
        Assert.Equal(oldCache, File.ReadAllBytes(_store.CachePath));
        Assert.Equal(oldSettings, File.ReadAllBytes(_store.SettingsPath));
        AssertPreferences(repository, old.Id);
        AssertPreferences(Open(), old.Id);

        await repository.RefreshAsync(null, CancellationToken.None);
        Assert.Null(repository.LastError);
        var id = AppIdentity.CreateId(old);
        AssertPreferences(repository, id);
        AssertPreferences(Open(), id);
        Assert.Equal(id, Assert.Single(_store.LoadSettings().Favorites).Key);
        Assert.True(repository.ToggleFavorite(id, false));
        Assert.Empty(Open().Settings.Favorites);
    }

    [Fact]
    public async Task InterruptedMigrationRecoversBeforeTheNextScan()
    {
        var app = new AppEntry { Name = "Orchid", LaunchKind = "appsfolder", LaunchTarget = Target };
        app.Id = AppIdentity.CreateId(app);
        SavePreferences("old");
        Assert.True(_store.SaveCache(new CacheDocument
        {
            Apps = [app], SettingsRedirects = new() { ["old"] = app.Id },
        }));
        var repository = Open();
        AssertPreferences(repository, app.Id);
        await repository.RefreshAsync(null, CancellationToken.None);
        Assert.Null(repository.LastError);
        Assert.Equal(app.Id, Assert.Single(_store.LoadSettings().Favorites).Key);
        Assert.Equal(app.Id, Assert.Single(_store.LoadCache()!.SettingsRedirects!).Value);
        AssertPreferences(Open(), app.Id);
    }

    [Fact]
    public async Task BackupFromBeforeMigrationStillRecoversAfterAnotherScan()
    {
        var original = new AppEntry { Id = "moved-from-old-folder", Name = "Orchid", LaunchKind = "appsfolder", LaunchTarget = Target };
        Assert.True(_store.SaveCache(new CacheDocument { Apps = [original] }));
        SavePreferences(original.Id);
        var repository = Open();
        await repository.RefreshAsync(null, CancellationToken.None);
        await Open().RefreshAsync(null, CancellationToken.None);
        File.WriteAllText(_store.SettingsPath, "broken");
        var recovered = Open();
        AssertPreferences(recovered, AppIdentity.CreateId(original));
        await recovered.RefreshAsync(null, CancellationToken.None);
        AssertPreferences(Open(), AppIdentity.CreateId(original));
        Assert.Single(_directory.GetFiles("settings.json.unreadable-*.bak"));
    }

    [Fact]
    public void OldCacheWithNullMetadataPreservesTheEntryAndSettings()
    {
        File.WriteAllText(_store.CachePath, """
            {"apps":[{"id":"orchid","name":"Orchid","version":null,"publisher":null,"installPath":null,
                "productName":null,"exePath":null,"epicLaunchTarget":null,"aliases":null}]}
            """);
        SavePreferences("orchid");
        AssertPreferences(Open(), "orchid");
    }

    [Fact]
    public void PreviouslyMergedShortcutCanLoseItsRegistrySourceWithoutLosingSettings()
    {
        var old = new AppEntry { Id = "registry-id", LaunchTarget = @"C:\Tools\Orchid.exe", Arguments = "--start-menu" };
        var shortcut = new AppEntry { LaunchTarget = old.LaunchTarget, Arguments = old.Arguments };
        shortcut.Id = AppIdentity.CreateId(shortcut);
        Assert.Equal(shortcut.Id, AppIdentity.GetRedirects([old], [shortcut])[old.Id]);
        var profile = new AppEntry { Id = "profile", LaunchTarget = old.LaunchTarget, Arguments = "--work" };
        Assert.Empty(AppIdentity.GetRedirects([old], [profile]));
    }

    [Fact]
    public async Task WithoutCacheCanRecoverThePreviousWorkingDirectoryId()
    {
        var legacy = "a" + PathUtil.ShortHash($"appsfolder|{Path.GetFullPath(Target).ToLowerInvariant()}|");
        SavePreferences(legacy);
        var repository = Open();
        await repository.RefreshAsync(null, CancellationToken.None);
        AssertPreferences(Open(), AppIdentity.CreateId(new() { LaunchKind = "appsfolder", LaunchTarget = Target }));
    }

    [Fact]
    public void VersionChangeRequiresMatchingRootArgumentsAndUniqueInstallation()
    {
        static AppEntry Entry(string version, string root = "Orchid", string args = "") => new()
        {
            Name = "Orchid", Id = version, LaunchTarget = $@"C:\Apps\{root}\app-{version}\Orchid.exe", Arguments = args,
        };
        var old = Entry("1.0.0");
        var next = Entry("1.1.0");
        Assert.Equal(next.Id, AppIdentity.GetRedirects([old], [next])[old.Id]);
        Assert.Empty(AppIdentity.GetRedirects([old], [Entry("1.1.0", "Other")]));
        Assert.Empty(AppIdentity.GetRedirects([old], [Entry("1.1.0", args: "--work")]));
        Assert.Empty(AppIdentity.GetRedirects([old], [next, Entry("1.2.0")]));
        Assert.Empty(AppIdentity.GetRedirects([old, Entry("1.0.1")], [next]));
        Assert.Empty(AppIdentity.GetRedirects([Entry("stable")], [next]));
    }

    [Fact]
    public void ActiveAndAmbiguousAliasesAreNeverRedirected()
    {
        var first = new AppEntry { Id = "first", MergedAppIds = { "alias", "second" } };
        var second = new AppEntry { Id = "second", MergedAppIds = { "alias" } };
        Assert.Empty(AppIdentity.GetRedirects([], [first, second]));
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
