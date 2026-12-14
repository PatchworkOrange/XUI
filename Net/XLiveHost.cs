using System.Net;

namespace XUI.Net;

public sealed record XLiveHost(IPAddress Address, long RoundtripMs, string? HostName)
{
    public override string ToString()
    {
        string hostName = HostName;
        return (hostName != null && hostName.Length > 0) ? $"{Address} ({hostName}) {RoundtripMs}ms" : $"{Address} {RoundtripMs}ms";
    }
}
