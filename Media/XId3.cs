using System.Text;

namespace XUI.Media;

/// <summary>
/// Reads ID3 tags from MP3 data: ID3v2 (header + TIT2/TPE1/TALB/TYER/TDRC/TCON/COMM frames) and ID3v1 (trailing
/// 128-byte block). Pure parsing of both forms is unit-testable.
/// </summary>
public static class XId3
{
    private static readonly string[] V1Genres =
    [
        "Blues","Classic Rock","Country","Dance","Disco","Funk","Grunge","Hip-Hop","Jazz","Metal","New Age","Oldies",
        "Other","Pop","R&B","Rap","Reggae","Rock","Techno","Industrial","Alternative","Ska","Death Metal","Pranks",
        "Soundtrack","Euro-Techno","Ambient","Trip-Hop","Vocal","Jazz+Funk","Fusion","Trance","Classical","Instrumental",
    ];

    /// <summary>
    /// Read tags, preferring ID3v2 and falling back to ID3v1.
    /// </summary>
    public static XTrackTags Read(byte[] mp3)
    {
        var v2 = TryParseV2(mp3);
        if (v2 is { IsEmpty: false })
        {
            return v2;
        }

        if (mp3.Length >= 128)
        {
            var tail = mp3.AsSpan(mp3.Length - 128, 128);
            if (tail[0] == (byte)'T' && tail[1] == (byte)'A' && tail[2] == (byte)'G')
            {
                return ParseV1(tail.ToArray());
            }
        }

        return v2 ?? new XTrackTags(null, null, null, null, null, null, null);
    }

    public static XTrackTags ReadFile(string path) => Read(File.ReadAllBytes(path));

    /// <summary>
    /// Parse a 128-byte ID3v1 block ("TAG" + fields).
    /// </summary>
    public static XTrackTags ParseV1(byte[] b)
    {
        if (b.Length < 128 || b[0] != 'T' || b[1] != 'A' || b[2] != 'G')
        {
            throw new FormatException("Not an ID3v1 block.");
        }

        string Field(int off, int len) => Encoding.Latin1.GetString(b, off, len).TrimEnd('\0', ' ');
        string title = Field(3, 30);
        string artist = Field(33, 30);
        string album = Field(63, 30);
        string year = Field(93, 4);
        string comment = Field(97, 30);
        int g = b[127];
        string? genre = g < V1Genres.Length ? V1Genres[g] : null;
        return new XTrackTags(N(title), N(artist), N(album), N(year), genre, N(comment), "ID3v1");
    }

    /// <summary>
    /// Parse ID3v2 frames at the start of the data, or null if no v2 header.
    /// </summary>
    public static XTrackTags? TryParseV2(byte[] d)
    {
        if (d.Length < 10 || d[0] != 'I' || d[1] != 'D' || d[2] != '3')
        {
            return null;
        }

        int major = d[3];
        int size = SynchsafeToInt(d.AsSpan(6, 4));
        int end = Math.Min(10 + size, d.Length);
        int i = 10;
        string? title = null;
        string? artist = null;
        string? album = null;
        string? year = null;
        string? genre = null;
        string? comment = null;
        int idLen = major >= 3 ? 4 : 3;
        int sizeLen = major >= 3 ? 4 : 3;
        while (i + idLen + sizeLen <= end)
        {
            string id = Encoding.ASCII.GetString(d, i, idLen);
            if (id[0] == '\0')
            {
                break;
            }

            int fsize = major >= 4 ? SynchsafeToInt(d.AsSpan(i + idLen, 4))
                       : major == 3 ? (d[i + 4] << 24 | d[i + 5] << 16 | d[i + 6] << 8 | d[i + 7])
                       : (d[i + 3] << 16 | d[i + 4] << 8 | d[i + 5]);
            int header = idLen + sizeLen + (major >= 3 ? 2 : 0); // v2.3/2.4 have 2 flag bytes
            int body = i + header;
            if (fsize <= 0 || body + fsize > end)
            {
                break;
            }

            string text = DecodeText(d.AsSpan(body, fsize));
            switch (id)
            {
                case "TIT2" or "TT2":
                    title = text;
                    break;
                case "TPE1" or "TP1":
                    artist = text;
                    break;
                case "TALB" or "TAL":
                    album = text;
                    break;
                case "TYER" or "TDRC" or "TYE":
                    year = text;
                    break;
                case "TCON" or "TCO":
                    genre = CleanGenre(text);
                    break;
                case "COMM" or "COM":
                    comment = text;
                    break;
            }

            i = body + fsize;
        }

        return new XTrackTags(N(title), N(artist), N(album), N(year), N(genre), N(comment), $"ID3v2.{major}");
    }

    /// <summary>
    /// Decode a synchsafe 28-bit integer (7 bits per byte).
    /// </summary>
    public static int SynchsafeToInt(ReadOnlySpan<byte> b)
        => (b[0] & 0x7F) << 21 | (b[1] & 0x7F) << 14 | (b[2] & 0x7F) << 7 | (b[3] & 0x7F);

    private static string DecodeText(ReadOnlySpan<byte> frame)
    {
        if (frame.Length == 0)
        {
            return "";
        }

        byte enc = frame[0];
        var text = frame[1..];
        string s = enc switch
        {
            1 => Encoding.Unicode.GetString(text),          // UTF-16 w/ BOM
            2 => Encoding.BigEndianUnicode.GetString(text), // UTF-16BE
            3 => Encoding.UTF8.GetString(text),             // UTF-8
            _ => Encoding.Latin1.GetString(text),           // ISO-8859-1
        };
        return s.TrimEnd('\0').Trim();
    }

    private static string CleanGenre(string g)
    {
        g = g.Trim();
        if (g.StartsWith('(') && g.Contains(')'))
        {
            int close = g.IndexOf(')');
            string num = g[1..close];
            if (int.TryParse(num, out int idx) && idx < V1Genres.Length)
            {
                return V1Genres[idx];
            }

            g = g[(close + 1)..].Trim();
        }

        return g;
    }

    private static string? N(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
