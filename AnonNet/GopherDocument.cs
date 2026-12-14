namespace XUI.AnonNet;

/// <summary>
/// A fetched Gopher resource: parsed menu entries, or plain text, or binary payload.
/// </summary>
public sealed class GopherDocument
{
    public required string Url
 { get; init; }

    public required string Host
 { get; init; }

    public required int Port
 { get; init; }

    public List<GopherEntry> Entries { get; init; } = [];
    public string Text { get; init; } = "";

    public bool IsBinary
 { get; init; }

    public byte[] RawBytes { get; init; } = [];
}
