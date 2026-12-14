using System.Net;

namespace XUI.Net;

public sealed class XPeerDiscoveredEventArgs(string nickname, IPAddress address, int port) : EventArgs
{
    public string Nickname { get; } = nickname;

    public IPAddress Address { get; } = address;

    public int Port { get; } = port;

    public override string ToString()
    {
        return $"{Nickname} @ {Address}:{Port}";
    }
}
