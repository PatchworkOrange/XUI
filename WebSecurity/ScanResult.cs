namespace XUI.WebSecurity;

/// <summary>
/// Complete output of a <see cref="SiteScanner"/> run.
/// </summary>
public sealed class ScanResult
{
    public required string Target
 { get; init; }

    public List<CrawlPage> Pages { get; } = [];
    public List<ScanFinding> Findings { get; } = [];

    public bool Completed
 { get; set; }

    public TimeSpan Duration
 { get; set; }
}
