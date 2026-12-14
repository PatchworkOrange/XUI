namespace XUI.Net;

public sealed record WireGuardConfig(WireGuardInterface Interface, List<WireGuardPeer> Peers);
