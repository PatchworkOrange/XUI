using System.Text;

namespace XUI.Resources;

/// <summary>
/// .ico file codec (parse/build) plus RT_GROUP_ICON data construction and
/// PNG/BMP dimension probing for icon assembly.
/// </summary>
public static class IcoCodec
{
    public static List<IcoImage> ParseIco(byte[] bytes)
    {
        var result = new List<IcoImage>();
        if (bytes.Length < 6)
        {
            return result;
        }

        ushort count = BitConverter.ToUInt16(bytes, 4);
        for (int i = 0; i < count; i++)
        {
            int entry = 6 + i * 16;
            if (entry + 16 > bytes.Length)
            {
                break;
            }

            int width = bytes[entry] == 0 ? 256 : bytes[entry];
            int height = bytes[entry + 1] == 0 ? 256 : bytes[entry + 1];
            int colors = bytes[entry + 2];
            short planes = BitConverter.ToInt16(bytes, entry + 4);
            short bits = BitConverter.ToInt16(bytes, entry + 6);
            uint size = BitConverter.ToUInt32(bytes, entry + 8);
            uint offset = BitConverter.ToUInt32(bytes, entry + 12);
            if (offset + size > bytes.Length)
            {
                continue;
            }

            result.Add(new IcoImage(
                width, height, colors, planes, bits,
                bytes.AsSpan((int)offset, (int)size).ToArray()));
        }

        return result;
    }

    public static byte[] BuildIco(IReadOnlyList<IcoImage> images)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms, new UTF8Encoding(false), leaveOpen: true);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)images.Count);
        int offset = 6 + images.Count * 16;
        foreach (var image in images)
        {
            writer.Write((byte)(image.Width >= 256 ? 0 : image.Width));
            writer.Write((byte)(image.Height >= 256 ? 0 : image.Height));
            writer.Write((byte)image.ColorCount);
            writer.Write((byte)0);
            writer.Write(image.Planes);
            writer.Write(image.BitCount);
            writer.Write((uint)image.Data.Length);
            writer.Write((uint)offset);
            offset += image.Data.Length;
        }

        foreach (var image in images)
        {
            writer.Write(image.Data);
        }

        writer.Flush();
        return ms.ToArray();
    }

    /// <summary>
    /// Builds RT_GROUP_ICON data for the given images, assigning icon IDs
    /// starting at <paramref name="firstIconId"/>; pairs returned align with input order.
    /// </summary>
    public static byte[] BuildGroupIcon(IReadOnlyList<IcoImage> images, int firstIconId)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms, new UTF8Encoding(false), leaveOpen: true);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)images.Count);
        for (int i = 0; i < images.Count; i++)
        {
            var image = images[i];
            writer.Write((byte)(image.Width >= 256 ? 0 : image.Width));
            writer.Write((byte)(image.Height >= 256 ? 0 : image.Height));
            writer.Write((byte)image.ColorCount);
            writer.Write((byte)0);
            writer.Write(image.Planes);
            writer.Write(image.BitCount);
            writer.Write((uint)image.Data.Length);
            writer.Write((ushort)(firstIconId + i));
        }

        writer.Flush();
        return ms.ToArray();
    }

    /// <summary>
    /// Reads (width, height) from PNG IHDR or BMP headers; null when unknown.
    /// </summary>
    public static (int Width, int Height)? ProbeImageSize(byte[] data)
    {
        if (data.Length >= 24 && data.AsSpan(0, 8).SequenceEqual(
                new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10 }))
        {
            int w = BitConverter.ToInt32(data, 16);
            int h = BitConverter.ToInt32(data, 20);
            // PNG stores big-endian.
            w = System.Net.IPAddress.NetworkToHostOrder(w);
            h = System.Net.IPAddress.NetworkToHostOrder(h);
            return (w, h);
        }

        if (data.Length >= 26 && data[0] == (byte)'B' && data[1] == (byte)'M')
        {
            int w = BitConverter.ToInt32(data, 18);
            int h = Math.Abs(BitConverter.ToInt32(data, 22));
            return (w, h);
        }

        if (data.Length >= 16)
        {
            uint dibSize = BitConverter.ToUInt32(data, 0);
            if (dibSize >= 40)
            {
                int w = BitConverter.ToInt32(data, 4);
                int h = Math.Abs(BitConverter.ToInt32(data, 8));
                return (w / 1, h / 2);
            }
        }

        return null;
    }

    /// <summary>
    /// Strips the 14-byte BITMAPFILEHEADER from a .bmp file, returning DIB data for RT_ICON.
    /// </summary>
    public static byte[] BmpFileToDib(byte[] bmpFile)
    {
        if (bmpFile.Length >= 14 && bmpFile[0] == (byte)'B' && bmpFile[1] == (byte)'M')
        {
            return bmpFile.AsSpan(14).ToArray();
        }

        return bmpFile;
    }

    /// <summary>
    /// Bit count for a PNG (assumed 32-bit) or BMP/DIB image.
    /// </summary>
    public static short ProbeBitCount(byte[] data)
    {
        if (data.Length >= 26 && data[0] == (byte)'B' && data[1] == (byte)'M'
            && data.Length >= 30)
        {
            return BitConverter.ToInt16(data, 28);
        }

        if (data.Length >= 16 && BitConverter.ToUInt32(data, 0) >= 40 && data.Length >= 16)
        {
            return BitConverter.ToInt16(data, 14);
        }

        return 32;
    }
}
