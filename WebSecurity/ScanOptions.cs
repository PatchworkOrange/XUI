namespace XUI.WebSecurity;

/// <summary>
/// Tunables for <see cref="SiteScanner"/> (budgets, politeness, scope).
/// </summary>
public sealed record ScanOptions(
    int MaxPages = 200,
    int MaxDepth = 3,
    int DelayMs = 150,
    bool IncludeSubdomains = false,
    bool RespectRobots = true,
    bool CheckSensitivePaths = true,
    int TimeoutSeconds = 15,
    int MaxResponseBytes = 2_000_000)
{
    public string UserAgent { get; init; } = "RadSkipfish64/1.0 (+authorized-scan)";
}
