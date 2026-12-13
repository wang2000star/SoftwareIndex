using System.Text.Json.Serialization;

namespace SoftIndex.Models;

public sealed class AppEntry
{
    internal List<string> MergedAppIds { get; } = [];

    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string EnglishDescription { get; set; } = "";
    public string Category { get; set; } = "other";
    public string? CategoryReviewReason { get; set; }
    public string[]? GameGenres { get; set; }
    public string Publisher { get; set; } = "";
    public string Version { get; set; } = "";
    public string LaunchTarget { get; set; } = "";
    public string EpicLaunchTarget { get; set; } = "";
    public string LaunchKind { get; set; } = "exe";
    public string Arguments { get; set; } = "";
    public string WorkingDirectory { get; set; } = "";
    public string InstallPath { get; set; } = "";
    public string FolderPath { get; set; } = "";
    public string ExePath { get; set; } = "";
    public string IconFile { get; set; } = "";
    public string IconSource { get; set; } = "";
    public string Source { get; set; } = "";
    public string SearchText { get; set; } = "";
    public string Pinyin { get; set; } = "";
    public string Initials { get; set; } = "";
    public List<string> Aliases { get; set; } = new();
    public long SizeBytes { get; set; }
    public string InstalledAt { get; set; } = "";
    public bool IsStore { get; set; }
    public bool IsGame { get; set; }
    public bool HasStoreGameMarker { get; set; }
    public string ProductName { get; set; } = "";
    public string FileDescription { get; set; } = "";
    public string SearchKey { get; set; } = "";
    public string[] SearchPurposeTerms { get; set; } = [];
}
