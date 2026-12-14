using System.Net;
using System.Net.NetworkInformation;

namespace XUI.Net;

public sealed record XPingResult(bool Success, IPStatus Status, IPAddress? Address, long RoundtripMs, int Ttl)
{
    public static XPingResult Fail(IPStatus status = IPStatus.Unknown)
    {
        return new XPingResult(Success: false, status, null, 0L, 0);
    }

    public override string ToString()
    {
        return Success ? $"Reply from {Address}: time={RoundtripMs}ms TTL={Ttl}" : $"Request failed: {Status}";
    }
}
