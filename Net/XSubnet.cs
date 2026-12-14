using System.Net;
using System.Numerics;

namespace XUI.Net;

public sealed record XSubnet(
    IPAddress Network,
    IPAddress? Broadcast,
    IPAddress Netmask,
    IPAddress? FirstHost,
    IPAddress? LastHost,
    int PrefixLength,
    BigInteger UsableHosts,
    BigInteger TotalHosts)
{
    public override string ToString()
    {
        return $"{Network}/{PrefixLength}  mask {Netmask}  hosts {UsableHosts}";
    }
}
