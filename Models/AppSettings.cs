namespace SoftIndex.Models;

public sealed class AppSettings
{
    public Dictionary<string, bool> Favorites { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> CategoryOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<RecentApp> Recent { get; set; } = new();
    public string Sort { get; set; } = "name";
    public string Language { get; set; } = "system";
}

public sealed class RecentApp
{
    public string Id { get; set; } = "";
    public DateTime UsedAt { get; set; }
}
