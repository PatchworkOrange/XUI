namespace XUI.NetworkDiscovery;

/// <summary>
/// One host found by a ping sweep.
/// </summary>
public sealed record DiscoveredHost(
    string Ip,
    string? HostName,
    long? LatencyMs,
    int? Ttl);
