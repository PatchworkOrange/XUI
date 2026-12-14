namespace XUI.WebSecurity;

/// <summary>
/// One fetched page in the sitemap.
/// </summary>
public sealed record CrawlPage(
    string Url,
    int Depth,
    int StatusCode,
    string ContentType,
    long SizeBytes,
    string? Title);
