using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace XUI.Imaging;

/// <summary>
/// Flattens layers (bottom-to-top) into one ARGB bitmap with per-layer opacity,
/// blend mode and pixel offset. Operates on raw BGRA byte buffers for speed.
/// </summary>
public static class Compositor
{
    public static Bitmap Render(IReadOnlyList<RasterLayer> layers, Color? background = null)
    {
        if (layers.Count == 0)
        {
            throw new ArgumentException("At least one layer is required.", nameof(layers));
        }

        var first = layers[0].Image;
        int width = first.Width;
        int height = first.Height;
        var result = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var acc = new byte[width * height * 4];

        if (background is { } bg)
        {
            for (int i = 0; i < acc.Length; i += 4)
            {
                acc[i] = bg.B;
                acc[i + 1] = bg.G;
                acc[i + 2] = bg.R;
                acc[i + 3] = bg.A;
            }
        }

        foreach (var layer in layers)
        {
            if (!layer.Visible || layer.Image == null)
            {
                continue;
            }

            byte[] src = ToBgra(layer.Image);
            int sw = layer.Image.Width;
            int sh = layer.Image.Height;
            double opacity = Math.Clamp(layer.Opacity, 0, 1);
            if (opacity <= 0)
            {
                continue;
            }

            for (int y = 0; y < sh; y++)
            {
                int dy = y + layer.OffsetY;
                if (dy < 0 || dy >= height)
                {
                    continue;
                }

                for (int x = 0; x < sw; x++)
                {
                    int dx = x + layer.OffsetX;
                    if (dx < 0 || dx >= width)
                    {
                        continue;
                    }

                    int si = (y * sw + x) * 4;
                    int di = (dy * width + dx) * 4;
                    BlendPixel(acc, di, src, si, opacity, layer.BlendMode);
                }
            }
        }

        CopyBgra(acc, result);
        return result;
    }

    private static void BlendPixel(byte[] acc, int di, byte[] src, int si, double opacity, BlendMode mode)
    {
        double topA = (src[si + 3] / 255.0) * opacity;
        if (topA <= 0)
        {
            return;
        }

        double baseA = acc[di + 3] / 255.0;
        double outA = topA + baseA * (1 - topA);
        if (outA <= 0)
        {
            acc[di] = acc[di + 1] = acc[di + 2] = acc[di + 3] = 0;
            return;
        }

        for (int c = 0; c < 3; c++)
        {
            double baseC = acc[di + c];
            double topC = src[si + c];
            double blended = mode switch
            {
                BlendMode.Multiply => baseC * topC / 255.0,
                BlendMode.Screen => 255 - (255 - baseC) * (255 - topC) / 255.0,
                BlendMode.Overlay => OverlayChannel(baseC, topC),
                BlendMode.Darken => Math.Min(baseC, topC),
                BlendMode.Lighten => Math.Max(baseC, topC),
                BlendMode.Difference => Math.Abs(baseC - topC),
                BlendMode.Addition => Math.Min(255, baseC + topC),
                _ => topC,
            };
            double outC = (blended * topA + baseC * baseA * (1 - topA)) / outA;
            acc[di + c] = (byte)Math.Clamp(Math.Round(outC), 0, 255);
        }

        acc[di + 3] = (byte)Math.Clamp(Math.Round(outA * 255), 0, 255);
    }

    private static double OverlayChannel(double baseC, double topC)
    {
        double b = baseC / 255.0;
        double t = topC / 255.0;
        double result = b < 0.5
            ? 2 * b * t
            : 1 - 2 * (1 - b) * (1 - t);
        return result * 255.0;
    }

    internal static byte[] ToBgra(Bitmap bitmap)
    {
        var copy = new Bitmap(bitmap.Width, bitmap.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(copy))
        {
            g.DrawImage(bitmap, 0, 0, bitmap.Width, bitmap.Height);
        }

        var data = copy.LockBits(new Rectangle(0, 0, copy.Width, copy.Height),
            ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var bytes = new byte[data.Stride * data.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            if (data.Stride == copy.Width * 4)
            {
                return bytes;
            }

            var packed = new byte[copy.Width * copy.Height * 4];
            for (int y = 0; y < copy.Height; y++)
            {
                Array.Copy(bytes, y * data.Stride, packed, y * copy.Width * 4, copy.Width * 4);
            }

            return packed;
        }
        finally
        {
            copy.UnlockBits(data);
            copy.Dispose();
        }
    }

    internal static void CopyBgra(byte[] bytes, Bitmap target)
    {
        var data = target.LockBits(new Rectangle(0, 0, target.Width, target.Height),
            ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            if (data.Stride == target.Width * 4)
            {
                Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
            }
            else
            {
                for (int y = 0; y < target.Height; y++)
                {
                    Marshal.Copy(bytes, y * target.Width * 4, data.Scan0 + y * data.Stride, target.Width * 4);
                }
            }
        }
        finally
        {
            target.UnlockBits(data);
        }
    }
}
