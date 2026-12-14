using System.IO.Compression;
using System.Text;

namespace XUI.MediaMetadata;

/// <summary>
/// PNG chunk reader/writer: IHDR geometry, tEXt/zTXt/iTXt text (read),
/// and tEXt insertion/replacement with correct CRCs (write).
/// </summary>
public static class PngText
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static bool IsPng(ReadOnlySpan<byte> data) =>
        data.Length >= 8 && data[..8].SequenceEqual(Signature);

    public static List<MediaTag> Parse(ReadOnlySpan<byte> data)
    {
        var tags = new List<MediaTag>();
        if (!IsPng(data))
        {
            return tags;
        }

        int pos = 8;
        while (pos + 12 <= data.Length)
        {
            int len = (data[pos] << 24) | (data[pos + 1] << 16) | (data[pos + 2] << 8) | data[pos + 3];
            if (len < 0 || pos + 12 + len > data.Length)
            {
                break;
            }

            string type = Encoding.ASCII.GetString(data.Slice(pos + 4, 4));
            ReadOnlySpan<byte> chunk = data.Slice(pos + 8, len);
            switch (type)
            {
                case "IHDR" when len >= 10:
                    {
                        uint w = U32be(chunk, 0);
                        uint h = U32be(chunk, 4);
                        tags.Add(new MediaTag("PNG", "Width", w.ToString()));
                        tags.Add(new MediaTag("PNG", "Height", h.ToString()));
                        tags.Add(new MediaTag("PNG", "Bit Depth", chunk[8].ToString()));
                        tags.Add(new MediaTag("PNG", "Color Type", chunk[9].ToString()));
                        break;
                    }

                case "tEXt":
                    {
                        int nul = chunk.IndexOf((byte)0);
                        if (nul > 0)
                        {
                            string key = Encoding.Latin1.GetString(chunk[..nul]);
                            string val = Encoding.Latin1.GetString(chunk[(nul + 1)..]);
                            tags.Add(new MediaTag("PNG Text", key, val));
                        }

                        break;
                    }

                case "zTXt":
                    {
                        int nul = chunk.IndexOf((byte)0);
                        if (nul > 0 && nul + 1 < chunk.Length)
                        {
                            string key = Encoding.Latin1.GetString(chunk[..nul]);
                            string val = Inflate(chunk[(nul + 2)..]);
                            tags.Add(new MediaTag("PNG Text", key, val));
                        }

                        break;
                    }

                case "iTXt":
                    {
                        int nul = chunk.IndexOf((byte)0);
                        if (nul > 0 && nul + 3 < chunk.Length)
                        {
                            string key = Encoding.Latin1.GetString(chunk[..nul]);
                            bool compressed = chunk[nul + 1] != 0;
                            int p = nul + 3; // keyword\0 flag method
                            int langEnd = chunk[p..].IndexOf((byte)0);
                            if (langEnd >= 0)
                            {
                                p += langEnd + 1;
                                int transEnd = chunk[p..].IndexOf((byte)0);
                                if (transEnd >= 0)
                                {
                                    p += transEnd + 1;
                                    ReadOnlySpan<byte> textBytes = chunk[p..];
                                    string val = compressed ? Inflate(textBytes) : Encoding.UTF8.GetString(textBytes);
                                    tags.Add(new MediaTag("PNG Text", key, val));
                                }
                            }
                        }

                        break;
                    }

                case "tIME" when len >= 7:
                    {
                        int year = (chunk[0] << 8) | chunk[1];
                        var dt = new DateTime(year, chunk[2], chunk[3], chunk[4], chunk[5], chunk[6]);
                        tags.Add(new MediaTag("PNG", "Creation Time", dt.ToString("yyyy-MM-dd HH:mm:ss")));
                        break;
                    }

                case "IEND":
                    pos = data.Length;
                    break;
            }

            if (type == "IEND")
            {
                break;
            }

            pos += 12 + len;
        }

        return tags;
    }

    /// <summary>
    /// Returns PNG bytes with the tEXt keyword set (replacing any existing text chunk with that keyword).
    /// </summary>
    public static byte[] SetText(byte[] png, string keyword, string value)
    {
        if (!IsPng(png))
        {
            throw new InvalidDataException("Not a PNG file.");
        }

        if (keyword.Contains('\0') || value.Contains('\0'))
        {
            throw new ArgumentException("Keyword and value must not contain NUL.");
        }

        using var output = new MemoryStream();
        output.Write(Signature);
        int pos = 8;
        bool inserted = false;
        while (pos + 12 <= png.Length)
        {
            int len = (png[pos] << 24) | (png[pos + 1] << 16) | (png[pos + 2] << 8) | png[pos + 3];
            if (len < 0 || pos + 12 + len > png.Length)
            {
                break;
            }

            string type = Encoding.ASCII.GetString(png, pos + 4, 4);
            ReadOnlySpan<byte> chunk = png.AsSpan(pos + 8, len);

            bool isSameKeyword = type is "tEXt" or "zTXt" or "iTXt" && KeywordOf(chunk) == keyword;
            if (!isSameKeyword)
            {
                if (type == "IEND" && !inserted)
                {
                    WriteTextChunk(output, keyword, value);
                    inserted = true;
                }

                output.Write(png, pos, 12 + len);
            }

            pos += 12 + len;
            if (type == "IEND")
            {
                break;
            }
        }

        if (!inserted)
        {
            WriteTextChunk(output, keyword, value);
        }

        return output.ToArray();
    }

    private static string KeywordOf(ReadOnlySpan<byte> chunk)
    {
        int nul = chunk.IndexOf((byte)0);
        return nul > 0 ? Encoding.Latin1.GetString(chunk[..nul]) : "";
    }

    private static void WriteTextChunk(Stream output, string keyword, string value)
    {
        byte[] data = new byte[keyword.Length + 1 + value.Length];
        Encoding.Latin1.GetBytes(keyword).CopyTo(data, 0);
        data[keyword.Length] = 0;
        Encoding.Latin1.GetBytes(value).CopyTo(data, keyword.Length + 1);
        Span<byte> header = stackalloc byte[8];
        header[0] = (byte)(data.Length >> 24);
        header[1] = (byte)(data.Length >> 16);
        header[2] = (byte)(data.Length >> 8);
        header[3] = (byte)data.Length;
        Encoding.ASCII.GetBytes("tEXt").CopyTo(header[4..]);
        output.Write(header);
        output.Write(data);
        uint crc = Crc32(header[4..]);
        crc = Crc32(data, crc);
        Span<byte> crcBytes = stackalloc byte[4];
        crcBytes[0] = (byte)(crc >> 24);
        crcBytes[1] = (byte)(crc >> 16);
        crcBytes[2] = (byte)(crc >> 8);
        crcBytes[3] = (byte)crc;
        output.Write(crcBytes);
    }

    private static string Inflate(ReadOnlySpan<byte> compressed)
    {
        try
        {
            using var input = new MemoryStream(compressed.ToArray());
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            zlib.CopyTo(output);
            return Encoding.UTF8.GetString(output.ToArray());
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException)
        {
            return "";
        }
    }

    private static uint U32be(ReadOnlySpan<byte> d, int pos) =>
        (uint)((d[pos] << 24) | (d[pos + 1] << 16) | (d[pos + 2] << 8) | d[pos + 3]);

    private static readonly uint[] CrcTable = BuildTable();

    private static uint[] BuildTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[i] = c;
        }

        return table;
    }

    private static uint Crc32(ReadOnlySpan<byte> data, uint crc = 0xFFFFFFFFu)
    {
        foreach (byte b in data)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc ^ 0xFFFFFFFFu;
    }
}
