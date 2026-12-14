namespace XUI.LanChat;

/// <summary>
/// One discovered LAN peer.
/// </summary>
public sealed record LanPeerInfo(string Name, string Ip, int ChatPort, DateTimeOffset LastSeen);
