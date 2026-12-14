using System.Text;

namespace XUI.MediaMetadata;

/// <summary>
/// ID3v2 (2.3/2.4) + ID3v1 tag reading, and ID3v2.3 writing that preserves
/// unknown frames (emitted as UTF-16LE text frames).
/// </summary>
public static class Id3Tag
{
    private static readonly Dictionary<string, string> FrameNames = new()
    {
        ["TIT2"] = "Title",
        ["TPE1"] = "Artist",
        ["TALB"] = "Album",
        ["TYER"] = "Year",
        ["TDRC"] = "Year",
        ["TCON"] = "Genre",
        ["TCOM"] = "Composer",
        ["TPE2"] = "Band",
        ["TPOS"] = "Disc",
        ["TRCK"] = "Track",
        ["TBPM"] = "BPM",
        ["TPUB"] = "Publisher",
        ["TIT1"] = "Grouping",
        ["TIT3"] = "Subtitle",
        ["TSSE"] = "Encoder",
        ["TCOP"] = "Copyright",
        ["TENC"] = "Encoded by",
        ["TLAN"] = "Language",
        ["TMED"] = "Media type",
        ["TOPE"] = "Original artist",
        ["TOA"] = "Original lyricist (deprecated)",
        ["COMM"] = "Comment",
        ["USLT"] = "Lyrics",
        ["APIC"] = "Cover art",
    };

    private static readonly Dictionary<string, string> FieldToFrame = new()
    {
        ["Title"] = "TIT2",
        ["Artist"] = "TPE1",
        ["Album"] = "TALB",
        ["Year"] = "TYER",
        ["Genre"] = "TCON",
        ["Composer"] = "TCOM",
        ["Band"] = "TPE2",
        ["Track"] = "TRCK",
        ["Disc"] = "TPOS",
        ["BPM"] = "TBPM",
        ["Publisher"] = "TPUB",
        ["Grouping"] = "TIT1",
        ["Subtitle"] = "TIT3",
        ["Copyright"] = "TCOP",
        ["Encoded by"] = "TENC",
    };

    private static readonly string[] Genres =
    [
        "Blues", "Classic Rock", "Country", "Dance", "Disco", "Funk", "Grunge", "Hip-Hop",
        "Jazz", "Metal", "New Age", "Oldies", "Other", "Pop", "R&B", "Rap", "Reggae", "Rock",
        "Techno", "Industrial", "Alternative", "Ska", "Death Metal", "Pranks", "Soundtrack",
        "Euro-Techno", "Ambient", "Trip-Hop", "Vocal", "Jazz+Funk", "Fusion", "Trance",
        "Classical", "Instrumental", "Acid", "House", "Game", "Sound Clip", "Gospel", "Noise",
        "AlternRock", "Bass", "Soul", "Punk", "Space", "Meditative", "Instrumental Pop",
        "Instrumental Rock", "Ethnic", "Gothic", "Darkwave", "Techno-Industrial", "Electronic",
        "Pop-Folk", "Eurodance", "Dream", "Southern Rock", "Comedy", "Cult", "Gangsta", "Top 40",
        "Christian Rap", "Pop/Funk", "Jungle", "Native American", "Cabaret", "New Wave",
        "Psychadelic", "Rave", "Showtunes", "Trailer", "Lo-Fi", "Tribal", "Acid Punk",
        "Acid Jazz", "Polka", "Retro", "Musical", "Rock & Roll", "Hard Rock", "Folk",
    ];

    /// <summary>
    /// Parses ID3v2 from the head buffer and ID3v1 from the tail buffer (128 bytes), v2 taking precedence.
    /// </summary>
    public static List<MediaTag> Parse(ReadOnlySpan<byte> head, ReadOnlySpan<byte> tail)
    {
        var tags = new List<MediaTag>();
        var v2 = ParseV2(head);
        if (v2.Count > 0)
        {
            tags.AddRange(v2);
            return tags;
        }

        tags.AddRange(ParseV1(tail));
        return tags;
    }

    private static List<MediaTag> ParseV2(ReadOnlySpan<byte> data)
    {
        var tags = new List<MediaTag>();
        if (data.Length < 10 || data[0] != (byte)'I' || data[1] != (byte)'D' || data[2] != (byte)'3')
        {
            return tags;
        }

        int major = data[3];
        int size = Syncsafe(data, 6);
        int end = Math.Min(data.Length, 10 + size);
        int pos = 10;
        // Skip extended header (v2.3 flag 0x40 / v2.4 flag 0x40 with different layout — best effort).
        if ((data[5] & 0x40) != 0 && major == 3 && pos + 4 <= end)
        {
            pos += 4 + BitConverter.ToInt32(data.Slice(pos));
        }

        while (pos + 10 <= end)
        {
            string id = Encoding.ASCII.GetString(data.Slice(pos, 4));
            if (id[0] == 0)
            {
                break;
            }

            int frameSize = major == 4 ? Syncsafe(data, pos + 4) : BitConverter.ToInt32(data.Slice(pos + 4));
            if (frameSize < 0 || pos + 10 + frameSize > end)
            {
                break;
            }

            ReadOnlySpan<byte> payload = data.Slice(pos + 10, frameSize);
            string name = FrameNames.GetValueOrDefault(id, id);
            string? value = id switch
            {
                "COMM" => DecodeComment(payload),
                "USLT" => DecodeComment(payload),
                "APIC" => DecodeApic(payload),
                _ when id.StartsWith('T') => DecodeText(payload),
                _ => null,
            };
            if (value != null && value.Length > 0)
            {
                if (id == "TCON")
                {
                    value = MapGenre(value);
                }

                tags.Add(new MediaTag("ID3v2", name, value));
            }

            pos += 10 + frameSize;
        }

        return tags;
    }

    private static List<MediaTag> ParseV1(ReadOnlySpan<byte> tail)
    {
        var tags = new List<MediaTag>();
        if (tail.Length < 128)
        {
            return tags;
        }

        byte[] t = tail[^128..].ToArray();
        if (t[0] != (byte)'T' || t[1] != (byte)'A' || t[2] != (byte)'G')
        {
            return tags;
        }

        string Field(int start, int len) => Encoding.Latin1.GetString(t, start, len).TrimEnd('\0', ' ');
        string title = Field(3, 30);
        string artist = Field(33, 30);
        string album = Field(63, 30);
        string year = Field(93, 4);
        string comment;
        string? track = null;
        if (t[125] == 0 && t[126] != 0)
        {
            comment = Field(97, 28);
            track = t[126].ToString();
        }
        else
        {
            comment = Field(97, 30);
        }

        byte genreByte = t[127];
        if (title.Length > 0)
        {
            tags.Add(new MediaTag("ID3v1", "Title", title));
        }

        if (artist.Length > 0)
        {
            tags.Add(new MediaTag("ID3v1", "Artist", artist));
        }

        if (album.Length > 0)
        {
            tags.Add(new MediaTag("ID3v1", "Album", album));
        }

        if (year.Length > 0)
        {
            tags.Add(new MediaTag("ID3v1", "Year", year));
        }

        if (comment.Length > 0)
        {
            tags.Add(new MediaTag("ID3v1", "Comment", comment));
        }

        if (track != null)
        {
            tags.Add(new MediaTag("ID3v1", "Track", track));
        }

        if (genreByte < Genres.Length)
        {
            tags.Add(new MediaTag("ID3v1", "Genre", Genres[genreByte]));
        }

        return tags;
    }

    /// <summary>
    /// Writes ID3v2.3 tags: mapped text fields replace their frames, empty values remove them,
    /// unknown frames are preserved verbatim. Audio bytes follow the old tag untouched.
    /// </summary>
    public static byte[] WriteV23(byte[] mp3, IReadOnlyDictionary<string, string> fields)
    {
        var frames = new List<(string Id, byte[] Payload)>();
        int audioStart = 0;
        if (mp3.Length >= 10 && mp3[0] == (byte)'I' && mp3[1] == (byte)'D' && mp3[2] == (byte)'3')
        {
            int major = mp3[3];
            int size = Syncsafe(mp3, 6);
            int end = Math.Min(mp3.Length, 10 + size);
            audioStart = Math.Min(mp3.Length, 10 + size);
            int pos = 10;
            while (pos + 10 <= end)
            {
                string id = Encoding.ASCII.GetString(mp3, pos, 4);
                if (id[0] == 0)
                {
                    break;
                }

                int frameSize = major == 4 ? Syncsafe(mp3, pos + 4) : BitConverter.ToInt32(mp3, pos + 4);
                if (frameSize < 0 || pos + 10 + frameSize > mp3.Length)
                {
                    break;
                }

                frames.Add((id, mp3.AsSpan(pos + 10, frameSize).ToArray()));
                pos += 10 + frameSize;
            }
        }

        foreach (var (fieldName, frameId) in FieldToFrame)
        {
            if (!fields.TryGetValue(fieldName, out string? value))
            {
                continue;
            }

            frames.RemoveAll(f => f.Id == frameId ||
                (frameId == "TYER" && f.Id == "TDRC"));
            if (value.Length > 0)
            {
                frames.Add((frameId, TextPayload(frameId == "TCON" ? value : value)));
            }
        }

        if (fields.TryGetValue("Comment", out string? comment))
        {
            frames.RemoveAll(f => f.Id == "COMM");
            if (comment.Length > 0)
            {
                frames.Add(("COMM", CommentPayload(comment)));
            }
        }

        using var output = new MemoryStream();
        using var body = new MemoryStream();
        foreach (var (id, payload) in frames)
        {
            byte[] header = new byte[10];
            Encoding.ASCII.GetBytes(id).CopyTo(header, 0);
            BitConverter.TryWriteBytes(header.AsSpan(4), payload.Length);
            body.Write(header);
            body.Write(payload);
        }

        byte[] bodyBytes = body.ToArray();
        output.Write("ID3"u8);
        output.Write(new byte[] { 3, 0, 0 });
        Span<byte> sizeBytes = stackalloc byte[4];
        sizeBytes[0] = (byte)((bodyBytes.Length >> 21) & 0x7F);
        sizeBytes[1] = (byte)((bodyBytes.Length >> 14) & 0x7F);
        sizeBytes[2] = (byte)((bodyBytes.Length >> 7) & 0x7F);
        sizeBytes[3] = (byte)(bodyBytes.Length & 0x7F);
        output.Write(sizeBytes);
        output.Write(bodyBytes);
        if (audioStart < mp3.Length)
        {
            output.Write(mp3, audioStart, mp3.Length - audioStart);
        }

        return output.ToArray();
    }

    private static byte[] TextPayload(string value)
    {
        // Encoding 1 = UTF-16LE with BOM, NUL-terminated.
        byte[] text = Encoding.Unicode.GetBytes(value);
        var payload = new byte[1 + 2 + text.Length + 2];
        payload[0] = 1;
        payload[1] = 0xFF;
        payload[2] = 0xFE;
        text.CopyTo(payload, 3);
        return payload;
    }

    private static byte[] CommentPayload(string value)
    {
        // Encoding 3 (UTF-8), language "eng", empty description.
        var bytes = new List<byte> { 3, (byte)'e', (byte)'n', (byte)'g', 0 };
        bytes.AddRange(Encoding.UTF8.GetBytes(value));
        bytes.Add(0);
        return bytes.ToArray();
    }

    private static string DecodeText(ReadOnlySpan<byte> payload)
    {
        if (payload.Length == 0)
        {
            return "";
        }

        return DecodeWithEncoding(payload[0], payload[1..]).TrimEnd('\0');
    }

    private static string? DecodeComment(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 4)
        {
            return null;
        }

        byte enc = payload[0];
        // language (3 bytes) then descriptor, encoding-dependent terminator.
        int descStart = 4;
        int descEnd = FindTerminator(payload, descStart, enc);
        if (descEnd < 0)
        {
            return null;
        }

        int textStart = descEnd + (enc is 1 or 2 ? 2 : 1);
        if (textStart > payload.Length)
        {
            return "";
        }

        return DecodeWithEncoding(enc, payload[textStart..]).TrimEnd('\0');
    }

    private static int FindTerminator(ReadOnlySpan<byte> data, int start, byte enc)
    {
        if (enc is 1 or 2)
        {
            for (int i = start; i + 1 < data.Length; i += 2)
            {
                if (data[i] == 0 && data[i + 1] == 0)
                {
                    return i;
                }
            }

            return -1;
        }

        return data[start..].IndexOf((byte)0) is var idx && idx >= 0 ? start + idx : -1;
    }

    private static string? DecodeApic(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 4)
        {
            return null;
        }

        int nul = payload.IndexOf((byte)0);
        if (nul <= 0)
        {
            return null;
        }

        string mime = Encoding.Latin1.GetString(payload.Slice(1, nul - 1));
        return $"{mime} ({payload.Length} bytes)";
    }

    private static string DecodeWithEncoding(byte enc, ReadOnlySpan<byte> bytes)
    {
        if (enc == 1)
        {
            // UTF-16 with BOM: strip the BOM (GetString does not remove it).
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                return Encoding.Unicode.GetString(bytes[2..]);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                return Encoding.BigEndianUnicode.GetString(bytes[2..]);
            }

            return Encoding.Unicode.GetString(bytes);
        }

        return enc switch
        {
            2 => Encoding.BigEndianUnicode.GetString(bytes),
            3 => Encoding.UTF8.GetString(bytes),
            _ => Encoding.Latin1.GetString(bytes),
        };
    }

    private static string MapGenre(string value)
    {
        string t = value.Trim();
        if (t.StartsWith('(') && int.TryParse(t.Trim('(', ')').Split('-')[0], out int n) &&
            n >= 0 && n < Genres.Length)
        {
            return Genres[n];
        }

        return t;
    }

    private static int Syncsafe(ReadOnlySpan<byte> data, int offset) =>
        ((data[offset] & 0x7F) << 21) | ((data[offset + 1] & 0x7F) << 14) |
        ((data[offset + 2] & 0x7F) << 7) | (data[offset + 3] & 0x7F);
}
