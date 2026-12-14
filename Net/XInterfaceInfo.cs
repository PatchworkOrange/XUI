using System.Net;
using System.Net.NetworkInformation;

namespace XUI.Net;

public sealed record XInterfaceInfo(
    string Name,
    string Description,
    NetworkInterfaceType Type,
    OperationalStatus Status,
    string MacAddress,
    long SpeedBitsPerSec,
    IReadOnlyList<IPAddress> IPv4,
    IReadOnlyList<IPAddress> IPv6,
    IReadOnlyList<IPAddress> Gateways,
    IReadOnlyList<IPAddress> DnsServers)
{
    public bool IsUp => Status == OperationalStatus.Up;

    public override string ToString()
    {
        return $"{Name} ({Type}, {Status}) {string.Join(", ", IPv4)}";
    }
}
