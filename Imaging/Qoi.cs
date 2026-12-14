using System.Drawing.Imaging;

namespace XUI.Imaging;

/// <summary>
/// Quite OK Image format decoder.
/// </summary>
internal static class Qoi
{
    public static unsafe Bitmap Decode(byte[] d)
    {
        if (d.Length < 22)
        {
            throw new InvalidDataException("QOI too small.");
        }

        int w = d[4] << 24 | d[5] << 16 | d[6] << 8 | d[7];
        int h = d[8] << 24 | d[9] << 16 | d[10] << 8 | d[11];
        if (w <= 0 || h <= 0 || (long)w * h > 400_000_000)
        {
            throw new InvalidDataException("Bad QOI size.");
        }

        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            var index = new uint[64];
            byte r = 0;
            byte g = 0;
            byte b = 0;
            byte a = 255;
            int p = 14;
            int run = 0;
            int total = w * h;
            for (int i = 0; i < total; i++)
            {
                if (run > 0)
                {
                    run--;
                }
                else if (p < d.Length - 8)
                {
                    int b1 = d[p++];
                    if (b1 == 0xFE)
                    {
                        r = d[p++];
                        g = d[p++];
                        b = d[p++];
                    }
                    else if (b1 == 0xFF)
                    {
                        r = d[p++];
                        g = d[p++];
                        b = d[p++];
                        a = d[p++];
                    }
                    else
                    {
                        switch (b1 >> 6)
                        {
                            case 0:
                                {
                                    uint c = index[b1];
                                    a = (byte)(c >> 24);
                                    r = (byte)(c >> 16);
                                    g = (byte)(c >> 8);
                                    b = (byte)c;
                                    break;
                                }

                            case 1:
                                r += (byte)(((b1 >> 4) & 3) - 2);
                                g += (byte)(((b1 >> 2) & 3) - 2);
                                b += (byte)((b1 & 3) - 2);
                                break;
                            case 2:
                                {
                                    int b2 = d[p++];
                                    int vg = (b1 & 63) - 32;
                                    r += (byte)(vg - 8 + ((b2 >> 4) & 15));
                                    g += (byte)vg;
                                    b += (byte)(vg - 8 + (b2 & 15));
                                    break;
                                }

                            default:
                                run = b1 & 63;
                                break;
                        }
                    }

                    index[(r * 3 + g * 5 + b * 7 + a * 11) % 64] = (uint)(a << 24 | r << 16 | g << 8 | b);
                }

                int y = i / w;
                int x = i % w;
                ((uint*)((byte*)bd.Scan0 + y * bd.Stride))[x] = (uint)(a << 24 | r << 16 | g << 8 | b);
            }
        }
        finally
        {
            bmp.UnlockBits(bd);
        }

        return bmp;
    }
}
