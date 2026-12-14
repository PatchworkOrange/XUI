using System.Buffers.Binary;

namespace XUI.Files;

/// <summary>
/// Reads image width/height from the header bytes only — no full decode, no System.Drawing — for PNG, JPEG, GIF, BMP,
/// WebP and ICO. Fast and allocation-light; pure and unit-testable.
/// </summary>
public static class XImageReader
{
    /// <summary>
    /// Read dimensions from image bytes, or null if unrecognised.
    /// </summary>
    public static XImageInfo? Read(ReadOnlySpan<byte> d)
    {
        var fmt = XFileType.Detect(d);
        return fmt switch
        {
            FileFormat.Png => Png(d),
            FileFormat.Gif => Gif(d),
            FileFormat.Bmp => Bmp(d),
            FileFormat.WebP => WebP(d),
            FileFormat.Ico => Ico(d),
            FileFormat.Jpeg => Jpeg(d),
            _ => null,
        };
    }

    /// <summary>
    /// Read dimensions from a file on disk.
    /// </summary>
    public static XImageInfo? ReadFile(string path)
    {
        using var fs = File.OpenRead(path);
        byte[] buf = new byte[Math.Min(fs.Length, 65536)];
        int n = fs.Read(buf, 0, buf.Length);
        return Read(buf.AsSpan(0, n));
    }

    private static XImageInfo? Png(ReadOnlySpan<byte> d)
    {
        if (d.Length < 24)
        {
            return null; // IHDR width/height at offset 16
        }

        int w = BinaryPrimitives.ReadInt32BigEndian(d.Slice(16, 4));
        int h = BinaryPrimitives.ReadInt32BigEndian(d.Slice(20, 4));
        return new XImageInfo(w, h, FileFormat.Png);
    }

    private static XImageInfo? Gif(ReadOnlySpan<byte> d)
    {
        if (d.Length < 10)
        {
            return null;
        }

        int w = BinaryPrimitives.ReadUInt16LittleEndian(d.Slice(6, 2));
        int h = BinaryPrimitives.ReadUInt16LittleEndian(d.Slice(8, 2));
        return new XImageInfo(w, h, FileFormat.Gif);
    }

    private static XImageInfo? Bmp(ReadOnlySpan<byte> d)
    {
        if (d.Length < 26)
        {
            return null;
        }

        int w = BinaryPrimitives.ReadInt32LittleEndian(d.Slice(18, 4));
        int h = Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(d.Slice(22, 4)));
        return new XImageInfo(w, h, FileFormat.Bmp);
    }

    private static XImageInfo? Ico(ReadOnlySpan<byte> d)
    {
        if (d.Length < 8)
        {
            return null;
        }

        int w = d[6] == 0 ? 256 : d[6];
        int h = d[7] == 0 ? 256 : d[7];
        return new XImageInfo(w, h, FileFormat.Ico);
    }

    private static XImageInfo? WebP(ReadOnlySpan<byte> d)
    {
        if (d.Length < 30)
        {
            return null;
        }

        // RIFF....WEBP then a chunk fourcc at 12
        string chunk = System.Text.Encoding.ASCII.GetString(d.Slice(12, 4));
        if (chunk == "VP8 ")
        {
            // lossy: dimensions at offset 26 (14-bit)
            int w = BinaryPrimitives.ReadUInt16LittleEndian(d.Slice(26, 2)) & 0x3FFF;
            int h = BinaryPrimitives.ReadUInt16LittleEndian(d.Slice(28, 2)) & 0x3FFF;
            return new XImageInfo(w, h, FileFormat.WebP);
        }

        if (chunk == "VP8L")
        {
            // lossless: 14-bit dims packed after the 0x2F signature at offset 21
            uint bits = BinaryPrimitives.ReadUInt32LittleEndian(d.Slice(21, 4));
            int w = (int)(bits & 0x3FFF) + 1;
            int h = (int)((bits >> 14) & 0x3FFF) + 1;
            return new XImageInfo(w, h, FileFormat.WebP);
        }

        if (chunk == "VP8X" && d.Length >= 30)
        {
            // extended: 24-bit dims at offset 24
            int w = (d[24] | d[25] << 8 | d[26] << 16) + 1;
            int h = (d[27] | d[28] << 8 | d[29] << 16) + 1;
            return new XImageInfo(w, h, FileFormat.WebP);
        }

        return null;
    }

    private static XImageInfo? Jpeg(ReadOnlySpan<byte> d)
    {
        int i = 2; // skip SOI
        while (i + 9 < d.Length)
        {
            if (d[i] != 0xFF)
            {
                i++;
                continue;
            }

            byte marker = d[i + 1];
            // SOF0..SOF15 (except DHT=C4, DNL=C8, DAC=CC) carry dimensions
            if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
            {
                int h = BinaryPrimitives.ReadUInt16BigEndian(d.Slice(i + 5, 2));
                int w = BinaryPrimitives.ReadUInt16BigEndian(d.Slice(i + 7, 2));
                return new XImageInfo(w, h, FileFormat.Jpeg);
            }

            int len = BinaryPrimitives.ReadUInt16BigEndian(d.Slice(i + 2, 2));
            i += 2 + len;
        }

        return null;
    }
}
