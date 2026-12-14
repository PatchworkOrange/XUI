namespace XUI.Freenet;

/// <summary>
/// Parsed NodeHello fields from a Freenet FCP handshake.
/// </summary>
public sealed record FcpNodeInfo(IReadOnlyDictionary<string, string> Fields)
{
    public string? Version =>
        Fields.TryGetValue("Version", out string? version) ? version : null;
}
