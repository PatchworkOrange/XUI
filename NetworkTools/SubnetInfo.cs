namespace XUI.NetworkTools;

/// <summary>
/// Computed IPv4 subnet facts for an address + prefix length.
/// </summary>
public sealed record SubnetInfo(
    string Ip,
    int PrefixLength,
    string Netmask,
    string WildcardMask,
    string NetworkAddress,
    string BroadcastAddress,
    string FirstUsable,
    string LastUsable,
    long TotalAddresses,
    long UsableHosts,
    string IpClass);
