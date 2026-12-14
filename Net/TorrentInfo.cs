using System.Text;

namespace XUI.Net;

public sealed class TorrentInfo
{
    public string Name
 { get; set; }

    public string? Comment
 { get; set; }

    public string? CreatedBy
 { get; set; }

    public DateTimeOffset? CreationDate
 { get; set; }

    public string? Announce
 { get; set; }

    public IReadOnlyList<string> Trackers
 { get; set; }

    public long PieceLength
 { get; set; }

    public int PieceCount
 { get; set; }

    public IReadOnlyList<TorrentFileEntry> Files
 { get; set; }

    public long TotalLength
 { get; set; }

    public bool IsSingleFile
 { get; set; }

    public byte[] InfoHash
 { get; set; }

    public string InfoHashHex => Convert.ToHexString(InfoHash).ToLowerInvariant();

    public string Magnet
    {
        get
        {
            StringBuilder stringBuilder = new StringBuilder("magnet:?xt=urn:btih:").Append(InfoHashHex);
            stringBuilder.Append("&dn=").Append(Uri.EscapeDataString(Name));
            foreach (string tracker in Trackers)
            {
                stringBuilder.Append("&tr=").Append(Uri.EscapeDataString(tracker));
            }

            return stringBuilder.ToString();
        }
    }

    public override string ToString()
    {
        return $"{Name} — {Files.Count} file(s), {XTorrent.HumanSize(TotalLength)}, {PieceCount} pieces";
    }
}
