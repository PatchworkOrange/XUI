namespace XUI.Proxying;

/// <summary>
/// Outcome of one proxy health check.
/// </summary>
public sealed record ProxyCheckResult(
    ProxyEndpoint Proxy,
    bool Success,
    int? LatencyMs,
    string? ExitIp,
    string? Error)
{
    public string StatusText => Success ? "Working" : "Dead";
}
