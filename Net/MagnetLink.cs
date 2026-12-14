namespace XUI.Net;

public sealed class MagnetLink
{
    public string? InfoHashHex
 { get; set; }

    public byte[]? InfoHash
 { get; set; }

    public string? DisplayName
 { get; set; }

    public IReadOnlyList<string> Trackers
 { get; set; }

    public long? Length
 { get; set; }

    public override string ToString()
    {
        return $"{DisplayName ?? "(no name)"} — {InfoHashHex ?? "(no hash)"}, {Trackers.Count} tracker(s)";
    }
}
