namespace XUI.Vpn;

/// <summary>
/// Parsed facts about an OpenVPN client profile (.ovpn). Inline certificate/key
/// block *contents* are never stored — only their tag names — so reports built
/// from this type cannot leak key material.
/// </summary>
public sealed class OvpnProfileInfo
{
    public required string Path
 { get; init; }

    public required string Name
 { get; init; }

    public List<OvpnRemote> Remotes { get; init; } = [];

    public string? Dev
 { get; init; }

    public string? Proto
 { get; init; }

    public string? Cipher
 { get; init; }

    public string? Auth
 { get; init; }

    public string? CaRef
 { get; init; }

    public string? CertRef
 { get; init; }

    public string? KeyRef
 { get; init; }

    public string? TlsAuthRef
 { get; init; }

    public List<string> InlineBlocks { get; init; } = [];

    public bool HasAuthUserPass
 { get; init; }

    public bool RedirectGateway
 { get; init; }

    public List<string> Warnings { get; init; } = [];
    public List<string> Errors { get; init; } = [];

    public int LineCount
 { get; init; }

    /// <summary>
    /// "inline", "files", or "none" — how credentials are supplied.
    /// </summary>
    public string CertificateMode
    {
        get
        {
            if (InlineBlocks.Any(b => b is "ca" or "cert" or "key" or "tls-auth" or "tls-crypt"))
            {
                return "inline";
            }

            if (CaRef != null || CertRef != null || KeyRef != null || TlsAuthRef != null)
            {
                return "files";
            }

            return "none";
        }
    }
}
