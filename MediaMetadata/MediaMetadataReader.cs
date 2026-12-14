using System.Text;
using System.Text.RegularExpressions;

namespace XUI.MediaMetadata;

/// <summary>
/// Format-sniffing metadata reader. Reads at most the first 2 MB (plus the last
/// 256 KB for ID3v1) of a file and dispatches to the EXIF/PNG/ID3 parsers or
/// lightweight built-in MP4/PDF/RIFF extractors.
/// </summary>
public static partial class MediaMetadataReader
{
    private const int HeadBytes = 2 * 1024 * 1024;
    private const int TailBytes = 256 * 1024;

    public static string DetectFormat(ReadOnlySpan<byte> head)
    {
        if (head.Length >= 3 && head[0] == (byte)'I' && head[1] == (byte)'D' && head[2] == (byte)'3')
        {
            return "MP3 (ID3v2)";
        }

        if (head.Length >= 2 && head[0] == 0xFF && (head[1] & 0xE0) == 0xE0)
        {
            return "MP3 (frame sync)";
        }

        if (head.Length >= 2 && head[0] == 0xFF && head[1] == 0xD8)
        {
            return "JPEG";
        }

        if (PngText.IsPng(head))
        {
            return "PNG";
        }

        if (head.Length >= 6 && Encoding.ASCII.GetString(head[..6]) is "GIF87a" or "GIF89a")
        {
            return "GIF";
        }

        if (head.Length >= 4 && ((head[0] == (byte)'I' && head[1] == (byte)'I') || (head[0] == (byte)'M' && head[1] == (byte)'M')))
        {
            return "TIFF";
        }

        if (head.Length >= 8 && Encoding.ASCII.GetString(head.Slice(4, 4)) == "ftyp")
        {
            return "MP4";
        }

        if (head.Length >= 5 && Encoding.ASCII.GetString(head[..5]) == "%PDF-")
        {
            return "PDF";
        }

        if (head.Length >= 12 && Encoding.ASCII.GetString(head[..4]) == "RIFF")
        {
            return "RIFF";
        }

        if (head.Length >= 4 && Encoding.ASCII.GetString(head[..4]) == "OggS")
        {
            return "Ogg";
        }

        if (head.Length >= 4 && Encoding.ASCII.GetString(head[..4]) == "fLaC")
        {
            return "FLAC";
        }

        return "Unknown";
    }

    public static List<MediaTag> Read(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        int headLen = (int)Math.Min(fs.Length, HeadBytes);
        byte[] head = new byte[headLen];
        int read = 0;
        while (read < headLen)
        {
            int n = fs.Read(head, read, headLen - read);
            if (n <= 0)
            {
                break;
            }

            read += n;
        }

        if (read < headLen)
        {
            head = head[..read];
        }

        byte[] tail = [];
        if (fs.Length >= 128)
        {
            fs.Seek(-Math.Min(fs.Length, TailBytes), SeekOrigin.End);
            tail = new byte[Math.Min(fs.Length, TailBytes)];
            read = 0;
            while (read < tail.Length)
            {
                int n = fs.Read(tail, read, tail.Length - read);
                if (n <= 0)
                {
                    break;
                }

                read += n;
            }

            if (read < tail.Length)
            {
                tail = tail[..read];
            }
        }

        return ReadFromBuffers(head, tail);
    }

    public static List<MediaTag> ReadFromBuffers(ReadOnlySpan<byte> head, ReadOnlySpan<byte> tail)
    {
        string format = DetectFormat(head);
        return format switch
        {
            "JPEG" => ExifParser.ParseJpeg(head),
            "PNG" => PngText.Parse(head),
            "GIF87a" or "GIF89a" or "GIF" => ParseGif(head),
            "TIFF" => ExifParser.ParseTiff(head),
            "MP3 (ID3v2)" or "MP3 (frame sync)" => Id3Tag.Parse(head, tail),
            "MP4" => ParseMp4(head),
            "PDF" => ParsePdf(head),
            "RIFF" => ParseRiff(head),
            "FLAC" => ParseFlac(head),
            "Ogg" => ParseOgg(head),
            _ => [],
        };
    }

    private static List<MediaTag> ParseGif(ReadOnlySpan<byte> data)
    {
        var tags = new List<MediaTag>();
        if (data.Length >= 10)
        {
            int w = data[6] | (data[7] << 8);
            int h = data[8] | (data[9] << 8);
            tags.Add(new MediaTag("GIF", "Width", w.ToString()));
            tags.Add(new MediaTag("GIF", "Height", h.ToString()));
        }

        return tags;
    }

    private static List<MediaTag> ParseFlac(ReadOnlySpan<byte> data)
    {
        var tags = new List<MediaTag>();
        if (data.Length < 8 || Encoding.ASCII.GetString(data[..4]) != "fLaC")
        {
            return tags;
        }

        int pos = 4;
        while (pos + 4 <= data.Length)
        {
            bool last = (data[pos] & 0x80) != 0;
            int type = data[pos] & 0x7F;
            int len = (data[pos + 1] << 16) | (data[pos + 2] << 8) | data[pos + 3];
            if (len < 0 || pos + 4 + len > data.Length)
            {
                break;
            }

            if (type == 4)
            {
                var span = data.Slice(pos + 4, len);
                uint vendorLen = U32le(span, 0);
                int p = 4 + (int)vendorLen;
                if (p + 4 <= span.Length)
                {
                    uint count = U32le(span, p);
                    p += 4;
                    for (uint i = 0; i < count && p + 4 <= span.Length; i++)
                    {
                        uint entryLen = U32le(span, p);
                        p += 4;
                        if (p + entryLen > span.Length)
                        {
                            break;
                        }

                        string entry = Encoding.UTF8.GetString(span.Slice(p, (int)entryLen));
                        int eq = entry.IndexOf('=');
                        if (eq > 0)
                        {
                            tags.Add(new MediaTag("FLAC", ToTitle(entry[..eq]), entry[(eq + 1)..]));
                        }

                        p += (int)entryLen;
                    }
                }

                break;
            }

            if (last)
            {
                break;
            }

            pos += 4 + len;
        }

        return tags;
    }

    private static string ToTitle(string key) => key.ToLowerInvariant() switch
    {
        "title" => "Title",
        "artist" => "Artist",
        "album" => "Album",
        "date" or "year" => "Year",
        "genre" => "Genre",
        "comment" => "Comment",
        "tracknumber" => "Track",
        "composer" => "Composer",
        _ => key,
    };

    private static List<MediaTag> ParseOgg(ReadOnlySpan<byte> data)
    {
        var tags = new List<MediaTag>();
        // Vorbis comment packet: look for the vendor string header inside the first pages.
        string text = Encoding.Latin1.GetString(data);
        int vendorIdx = text.IndexOf("\x03vorbis", StringComparison.Ordinal);
        if (vendorIdx < 0)
        {
            return tags;
        }

        int p = vendorIdx + 7;
        if (p + 4 > text.Length)
        {
            return tags;
        }

        uint vendorLen = U32le(data, p);
        p += 4 + (int)vendorLen;
        if (p + 4 > text.Length)
        {
            return tags;
        }

        uint count = U32le(data, p);
        p += 4;
        for (uint i = 0; i < count && p + 4 <= text.Length; i++)
        {
            uint len = U32le(data, p);
            p += 4;
            if (p + len > text.Length)
            {
                break;
            }

            string entry = text.Substring(p, (int)len);
            int eq = entry.IndexOf('=');
            if (eq > 0)
            {
                tags.Add(new MediaTag("Vorbis", ToTitle(entry[..eq]), entry[(eq + 1)..]));
            }

            p += (int)len;
        }

        return tags;
    }

    private static List<MediaTag> ParseMp4(ReadOnlySpan<byte> data)
    {
        var tags = new List<MediaTag>();
        WalkMp4(data, 0, data.Length, "", tags, 0);
        return tags;
    }

    private static readonly Dictionary<string, string> Mp4IlstNames = new()
    {
        ["\u00A9nam"] = "Title",
        ["\u00A9ART"] = "Artist",
        ["aART"] = "Album Artist",
        ["\u00A9alb"] = "Album",
        ["\u00A9day"] = "Year",
        ["\u00A9gen"] = "Genre",
        ["\u00A9cmt"] = "Comment",
        ["\u00A9too"] = "Encoder",
        ["\u00A9enc"] = "Encoder",
        ["\u00A9com"] = "Composer",
        ["\u00A9grp"] = "Grouping",
        ["desc"] = "Description",
        ["ldes"] = "Description",
        ["sonm"] = "Title (sort)",
        ["soar"] = "Artist (sort)",
        ["soal"] = "Album (sort)",
        ["tvsh"] = "Show",
        ["tvsn"] = "Series",
    };

    private static void WalkMp4(ReadOnlySpan<byte> data, int start, int end, string path,
        List<MediaTag> tags, int depth)
    {
        if (depth > 6)
        {
            return;
        }

        int pos = start;
        while (pos + 8 <= end)
        {
            uint size = U32be(data, pos);
            string type = Encoding.Latin1.GetString(data.Slice(pos + 4, 4));
            if (size < 8 || pos + size > (uint)end)
            {
                break;
            }

            int payload = pos + 8;
            int payloadEnd = pos + (int)size;

            if (type == "mvhd" && payloadEnd - payload >= 20)
            {
                // version(1) creation(4) modification(4) timescale(4) duration(4) [v0]
                ReadOnlySpan<byte> s = data.Slice(payload, payloadEnd - payload);
                int off = s[0] == 1 ? 12 : 4;
                if (s.Length >= off + 16)
                {
                    uint timescale = U32be(s, off + 8);
                    ulong duration = s[0] == 1 ? ((ulong)U32be(s, off + 12) << 32) | U32be(s, off + 16) : U32be(s, off + 12);
                    if (timescale > 0)
                    {
                        double secs = (double)duration / timescale;
                        tags.Add(new MediaTag("MP4", "Duration", TimeSpan.FromSeconds(secs).ToString(@"hh\:mm\:ss")));
                    }
                }
            }
            else if (type == "meta")
            {
                WalkMp4(data, payload + 4, payloadEnd, path + "/meta", tags, depth + 1);
            }
            else if (type is "moov" or "udta" or "ilst" or "trak" or "mdia" or "minf" or "stbl")
            {
                WalkMp4(data, payload, payloadEnd, path + "/" + type, tags, depth + 1);
            }
            else if (path.EndsWith("/ilst") && payloadEnd - payload >= 8)
            {
                // Item: children are 'data' atoms.
                int inner = payload;
                while (inner + 8 <= payloadEnd)
                {
                    uint innerSize = U32be(data, inner);
                    string innerType = Encoding.Latin1.GetString(data.Slice(inner + 4, 4));
                    if (innerSize < 8 || inner + innerSize > (uint)payloadEnd)
                    {
                        break;
                    }

                    if (innerType == "data" && innerSize > 16)
                    {
                        uint dataType = U32be(data, inner + 8);
                        ReadOnlySpan<byte> valueBytes = data.Slice(inner + 16, Math.Min((int)innerSize - 16, payloadEnd - (inner + 16)));
                        string? value = dataType switch
                        {
                            1 => Encoding.UTF8.GetString(valueBytes).TrimEnd('\0'),
                            21 or 22 => string.Join(", ", valueBytes.ToArray().Select(b => b.ToString())),
                            0 => Encoding.UTF8.GetString(valueBytes).TrimEnd('\0'),
                            _ => null,
                        };
                        string name = Mp4IlstNames.GetValueOrDefault(type, type);
                        if (value != null && value.Length > 0)
                        {
                            tags.Add(new MediaTag("MP4", name, value));
                        }
                    }

                    inner += (int)innerSize;
                }
            }

            pos = payloadEnd;
        }
    }

    [GeneratedRegex(@"/(Title|Author|Subject|Keywords|Creator|Producer)\s*\(([^)]*)\)")]
    private static partial Regex PdfFieldRegex();

    private static List<MediaTag> ParsePdf(ReadOnlySpan<byte> data)
    {
        var tags = new List<MediaTag>();
        string text = Encoding.Latin1.GetString(data);
        foreach (Match m in PdfFieldRegex().Matches(text).Take(10))
        {
            string name = m.Groups[1].Value;
            string value = m.Groups[2].Value
                .Replace("\\(", "(").Replace("\\)", ")").Replace("\\\\", "\\").Trim();
            if (value.Length > 0)
            {
                tags.Add(new MediaTag("PDF", name, value));
            }
        }

        var version = PdfVersionRegex().Match(text);
        if (version.Success)
        {
            tags.Insert(0, new MediaTag("PDF", "Version", version.Groups[1].Value));
        }

        return tags;
    }

    [GeneratedRegex(@"%PDF-(\d+\.\d+)")]
    private static partial Regex PdfVersionRegex();

    private static readonly Dictionary<string, string> RiffNames = new()
    {
        ["INAM"] = "Title",
        ["IART"] = "Artist",
        ["IPRD"] = "Album",
        ["ICMT"] = "Comment",
        ["ICOP"] = "Copyright",
        ["ISFT"] = "Software",
        ["IGNR"] = "Genre",
        ["ICRD"] = "Year",
        ["ITRK"] = "Track",
        ["ICOM"] = "Composer",
    };

    private static List<MediaTag> ParseRiff(ReadOnlySpan<byte> data)
    {
        var tags = new List<MediaTag>();
        if (data.Length < 12)
        {
            return tags;
        }

        int pos = 12;
        while (pos + 8 <= data.Length)
        {
            string type = Encoding.ASCII.GetString(data.Slice(pos, 4));
            uint len = U32le(data, pos + 4);
            if (type == "LIST" && pos + 12 <= data.Length &&
                Encoding.ASCII.GetString(data.Slice(pos + 8, 4)) == "INFO")
            {
                int inner = pos + 12;
                int listEnd = Math.Min(data.Length, pos + 8 + (int)len);
                while (inner + 8 <= listEnd)
                {
                    string id = Encoding.ASCII.GetString(data.Slice(inner, 4));
                    uint innerLen = U32le(data, inner + 4);
                    if (inner + 8 + innerLen > (uint)listEnd)
                    {
                        break;
                    }

                    string value = Encoding.Latin1.GetString(
                        data.Slice(inner + 8, (int)innerLen)).TrimEnd('\0').Trim();
                    if (RiffNames.TryGetValue(id, out string? name) && value.Length > 0)
                    {
                        tags.Add(new MediaTag("RIFF INFO", name, value));
                    }

                    inner += 8 + (int)innerLen + (int)(innerLen & 1);
                }

                break;
            }

            if (len > data.Length)
            {
                break;
            }

            pos += 8 + (int)len + (int)(len & 1);
        }

        return tags;
    }

    private static uint U32be(ReadOnlySpan<byte> d, int pos) =>
        (uint)((d[pos] << 24) | (d[pos + 1] << 16) | (d[pos + 2] << 8) | d[pos + 3]);

    private static uint U32le(ReadOnlySpan<byte> d, int pos) =>
        (uint)(d[pos] | (d[pos + 1] << 8) | (d[pos + 2] << 16) | (d[pos + 3] << 24));
}
