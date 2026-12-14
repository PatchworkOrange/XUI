namespace XUI.Net;

public sealed record WireGuardInterface
{
    public string? PrivateKey
 { get; set; }

    public List<string> Address { get; set; } = new List<string>();

    public List<string> Dns { get; set; } = new List<string>();

    public int? ListenPort
 { get; set; }

    public int? Mtu
 { get; set; }
}
