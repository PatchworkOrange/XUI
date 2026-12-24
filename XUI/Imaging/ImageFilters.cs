namespace XUI.Imaging;

/// <summary>
/// Whole-image adjustments returning new bitmaps (inputs unchanged).
/// </summary>
public static class ImageFilters
{
    public static Bitmap AdjustBrightnessContrast(Bitmap source, int brightness, double contrast)
    {
        // brightness: -100..100, contrast: 0.5 (flat) .. 2.0 (punchy), 1.0 = neutral pass-through offsets
        byte[] data = Compositor.ToBgra(source);
        double factor = Math.Max(0.05, contrast);
        int offset = (int)Math.Round(brightness * 255 / 100.0);
        for (int i = 0; i < data.Length; i += 4)
        {
            for (int c = 0; c < 3; c++)
            {
                double v = (data[i + c] - 128) * factor + 128 + offset;
                data[i + c] = (byte)Math.Clamp(Math.Round(v), 0, 255);
            }
        }

        var result = new Bitmap(source.Width, source.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        Compositor.CopyBgra(data, result);
        return result;
    }

    public static Bitmap Grayscale(Bitmap source) => MapRgb(source, (r, g, b) =>
    {
        int gray = (int)Math.Round(0.299 * r + 0.587 * g + 0.114 * b);
        return ((byte)gray, (byte)gray, (byte)gray);
    });

    public static Bitmap Invert(Bitmap source) => MapRgb(source, (r, g, b) =>
        ((byte)(255 - r), (byte)(255 - g), (byte)(255 - b)));

    public static Bitmap Sepia(Bitmap source) => MapRgb(source, (r, g, b) =>
    {
        int nr = (int)Math.Clamp(r * 0.393 + g * 0.769 + b * 0.189, 0, 255);
        int ng = (int)Math.Clamp(r * 0.349 + g * 0.686 + b * 0.168, 0, 255);
        int nb = (int)Math.Clamp(r * 0.272 + g * 0.534 + b * 0.131, 0, 255);
        return ((byte)nr, (byte)ng, (byte)nb);
    });

    /// <summary>
    /// Simple box blur (radius in pixels, one pass horizontal + one vertical).
    /// </summary>
    public static Bitmap BoxBlur(Bitmap source, int radius)
    {
        if (radius <= 0)
        {
            return (Bitmap)source.Clone();
        }

        byte[] src = Compositor.ToBgra(source);
        int w = source.Width;
        int h = source.Height;
        byte[] tmp = BlurPass(src, w, h, radius, horizontal: true);
        byte[] dst = BlurPass(tmp, w, h, radius, horizontal: false);
        var result = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        Compositor.CopyBgra(dst, result);
        return result;
    }

    private static byte[] BlurPass(byte[] src, int w, int h, int radius, bool horizontal)
    {
        var dst = new byte[src.Length];
        int diameter = radius * 2 + 1;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                long sumB = 0;
                long sumG = 0;
                long sumR = 0;
                long sumA = 0;
                int count = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int nx = horizontal ? x + k : x;
                    int ny = horizontal ? y : y + k;
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h)
                    {
                        continue;
                    }

                    int idx = (ny * w + nx) * 4;
                    sumB += src[idx];
                    sumG += src[idx + 1];
                    sumR += src[idx + 2];
                    sumA += src[idx + 3];
                    count++;
                }

                int di = (y * w + x) * 4;
                dst[di] = (byte)(sumB / count);
                dst[di + 1] = (byte)(sumG / count);
                dst[di + 2] = (byte)(sumR / count);
                dst[di + 3] = (byte)(sumA / count);
                _ = diameter;
            }
        }

        return dst;
    }

    private static Bitmap MapRgb(Bitmap source, Func<int, int, int, (byte R, byte G, byte B)> map)
    {
        byte[] data = Compositor.ToBgra(source);
        for (int i = 0; i < data.Length; i += 4)
        {
            var (r, g, b) = map(data[i + 2], data[i + 1], data[i]);
            data[i] = b;
            data[i + 1] = g;
            data[i + 2] = r;
        }

        var result = new Bitmap(source.Width, source.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        Compositor.CopyBgra(data, result);
        return result;
    }
}
