namespace XUI.Net;

public sealed record WireGuardPeer
{
    public string? PublicKey
 { get; set; }

    public string? PresharedKey
 { get; set; }

    public string? Endpoint
 { get; set; }

    public List<string> AllowedIPs { get; set; } = new List<string>();

    public int? PersistentKeepalive
 { get; set; }
}
