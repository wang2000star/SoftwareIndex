namespace SoftIndex.Models;

public sealed record ScanProgress(string Phase, string Message, int Percent);

public sealed class CacheDocument
{
    public int Version { get; set; } = 1;
    public DateTime ScannedAt { get; set; }
    public List<AppEntry> Apps { get; set; } = new();
}

public sealed class RegistryAppInfo
{
    public string Name { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string Version { get; set; } = "";
    public string DisplayIcon { get; set; } = "";
    public string InstallLocation { get; set; } = "";
    public string UninstallString { get; set; } = "";
    public string InstallDate { get; set; } = "";
    public long SizeBytes { get; set; }
    public string ProductName { get; set; } = "";
    public string FileDescription { get; set; } = "";
    public string ExePath { get; set; } = "";
    public string LaunchTarget { get; set; } = "";
    public string LaunchKind { get; set; } = "exe";
    public string IconSource { get; set; } = "";
    public string RegistryKey { get; set; } = "";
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
    public string Aumid { get; set; } = "";
    public bool IsUwp { get; set; }
}
