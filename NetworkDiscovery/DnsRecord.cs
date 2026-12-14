namespace XUI.NetworkDiscovery;

/// <summary>
/// One decoded DNS resource record.
/// </summary>
public sealed record DnsRecord(string Name, string Type, int Ttl, string Data);
