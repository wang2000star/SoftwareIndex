namespace SoftIndex.Models;

public sealed record ScanProgress(string Phase, LocalizedText Message, int Percent);

public sealed class CacheDocument
{
    public int Version { get; set; } = 1;
    public string? IndexedBy { get; set; }
    public DateTime? ScannedAt { get; set; }
    public List<AppEntry> Apps { get; set; } = new();
    public ScanSources? Sources { get; set; }
    // Keep the last migration available for the pre-migration settings backup.
    public Dictionary<string, string>? SettingsRedirects { get; set; }
}

public sealed class ScanSources
{
    public List<RegistryAppInfo>? Registry { get; init; }
    public List<ShortcutInfo>? Shortcuts { get; init; }
    public List<StartAppInfo>? StartApps { get; init; }
}

public sealed class RegistryAppInfo
{
    public string Name { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string Version { get; set; } = "";
    public string InstallLocation { get; set; } = "";
    public string InstallDate { get; set; } = "";
    public long SizeBytes { get; set; }
    public string ProductName { get; set; } = "";
    public string FileDescription { get; set; } = "";
    public string LaunchTarget { get; set; } = "";
    public string EpicLaunchTarget { get; set; } = "";
    public string LaunchKind { get; set; } = "exe";
    public string IconSource { get; set; } = "";
    public bool IsGameHint { get; set; }
}

public sealed class ShortcutInfo
{
    public string Name { get; set; } = "";
    public string TargetPath { get; set; } = "";
    public string Arguments { get; set; } = "";
    public string WorkingDirectory { get; set; } = "";
    public string IconLocation { get; set; } = "";
    public string ShortcutPath { get; set; } = "";
}

public sealed class StartAppInfo
{
    public string Name { get; set; } = "";
    public string Version { get; set; } = "";
    public string Aumid { get; set; } = "";
    public bool IsUwp { get; set; }
    public bool IsGameHint { get; set; }
}
