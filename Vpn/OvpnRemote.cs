namespace XUI.Vpn;

/// <summary>
/// One `remote` directive from an OpenVPN client profile.
/// </summary>
public sealed record OvpnRemote(string Host, int? Port, string? Proto)
{
    public string Display => Port is { } p
        ? (Proto != null ? $"{Host} {p} {Proto}" : $"{Host} {p}")
        : (Proto != null ? $"{Host} ({Proto})" : Host);
}
