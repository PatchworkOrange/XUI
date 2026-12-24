using System.Drawing.Imaging;

namespace XUI.Imaging;

/// <summary>
/// Truevision TGA: types 1/2/3 and RLE 9/10/11; 8/15/16/24/32 bpp; any origin.
/// </summary>
internal static class Tga
{
    public static unsafe Bitmap Decode(byte[] d)
    {
        if (d.Length < 18)
        {
            throw new InvalidDataException("TGA too small.");
        }

        int idLen = d[0];
        int cmType = d[1];
        int type = d[2];
        int cmFirst = d[3] | d[4] << 8;
        int cmLen = d[5] | d[6] << 8;
        int cmBits = d[7];
        int w = d[12] | d[13] << 8;
        int h = d[14] | d[15] << 8;
        int bpp = d[16];
        int desc = d[17];
        if (w == 0 || h == 0)
        {
            throw new InvalidDataException("TGA has no pixels.");
        }

        bool rle = type >= 9;
        int baseType = rle ? type - 8 : type;
        if (baseType is not (1 or 2 or 3))
        {
            throw new NotSupportedException($"TGA type {type}.");
        }

        int pos = 18 + idLen;

        uint[]? palette = null;
        if (cmType == 1)
        {
            palette = new uint[cmFirst + cmLen];
            int eb = (cmBits + 7) / 8;
            for (int i = 0; i < cmLen; i++)
            {
                palette[cmFirst + i] = ReadColor(d, pos, cmBits, true);
                pos += eb;
            }
        }

        int bytesPP = (bpp + 7) / 8;
        int alphaBits = desc & 0x0F;
        var pixels = new uint[w * h];
        int n = 0;
        uint Read(ref int p)
        {
            uint c;
            if (baseType == 1)
            {
                int idx = bytesPP == 2 ? d[p] | d[p + 1] << 8 : d[p];
                c = palette != null && idx < palette.Length ? palette[idx] : 0xFF000000;
            }
            else if (baseType == 3)
            {
                byte g = d[p];
                c = 0xFF000000u | (uint)(g << 16 | g << 8 | g);
                if (bytesPP == 2)
                {
                    c = (uint)d[p + 1] << 24 | (c & 0xFFFFFF);
                }
            }
            else
            {
                c = ReadColor(d, p, bpp, alphaBits > 0);
            }

            p += bytesPP;
            return c;
        }

        while (n < pixels.Length && pos < d.Length)
        {
            if (!rle)
            {
                pixels[n++] = Read(ref pos);
                continue;
            }

            int header = d[pos++];
            int count = (header & 0x7F) + 1;
            if ((header & 0x80) != 0)
            {
                uint c = Read(ref pos);
                for (int i = 0; i < count && n < pixels.Length; i++)
                {
                    pixels[n++] = c;
                }
            }
            else
            {
                for (int i = 0; i < count && n < pixels.Length && pos < d.Length; i++)
                {
                    pixels[n++] = Read(ref pos);
                }
            }
        }

        // Some writers store 32bpp with an all-zero alpha channel; treat that as opaque.
        if (bpp == 32 && pixels.All(p => (p >> 24) == 0))
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] |= 0xFF000000;
            }
        }

        bool topDown = (desc & 0x20) != 0;
        bool rightToLeft = (desc & 0x10) != 0;
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < h; y++)
            {
                int sy = topDown ? y : h - 1 - y;
                uint* row = (uint*)((byte*)bd.Scan0 + y * bd.Stride);
                for (int x = 0; x < w; x++)
                {
                    row[x] = pixels[sy * w + (rightToLeft ? w - 1 - x : x)];
                }
            }
        }
        finally
        {
            bmp.UnlockBits(bd);
        }

        return bmp;
    }

    private static uint ReadColor(byte[] d, int p, int bits, bool useAlpha)
    {
        switch (bits)
        {
            case 15:
            case 16:
                {
                    int v = d[p] | d[p + 1] << 8;
                    uint r = (uint)((v >> 10) & 31) * 255 / 31;
                    uint g = (uint)((v >> 5) & 31) * 255 / 31;
                    uint b = (uint)(v & 31) * 255 / 31;
                    uint a = bits == 16 && useAlpha && (v & 0x8000) == 0 ? 0u : 255u;
                    return a << 24 | r << 16 | g << 8 | b;
                }

            case 24:
                return 0xFF000000u | (uint)(d[p + 2] << 16 | d[p + 1] << 8 | d[p]);
            case 32:
                return (useAlpha ? (uint)d[p + 3] << 24 : 0xFF000000u) | (uint)(d[p + 2] << 16 | d[p + 1] << 8 | d[p]);
            default:
                return 0xFF000000u | (uint)(d[p] << 16 | d[p] << 8 | d[p]);
        }
    }
}
