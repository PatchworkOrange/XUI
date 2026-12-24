using System.Drawing.Imaging;

namespace XUI.Imaging;

/// <summary>
/// Deterministic face-region detection (no ML model): skin-tone segmentation
/// in YCbCr space, connected components, then shape + eye-pair heuristics.
/// Honest scope: it finds face-like regions and counts people; identity comes
/// from PersonRegistry templates, not magic recognition.
/// </summary>
public static class FaceDetectionService
{
    public static IReadOnlyList<FaceBox> DetectFaces(Bitmap image, int maxFaces = 8)
    {
        if (image == null)
        {
            return [];
        }

        int workW = Math.Min(image.Width, 640);
        double scale = image.Width == 0 ? 1 : (double)workW / image.Width;
        int workH = System.Math.Max(1, (int)System.Math.Round(image.Height * scale));
        using var work = new Bitmap(workW, workH);
        using (var g = Graphics.FromImage(work))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
            g.DrawImage(image, new Rectangle(0, 0, workW, workH));
        }

        var skin = new bool[workW * workH];
        var luminance = new byte[workW * workH];
        var data = work.LockBits(new Rectangle(0, 0, workW, workH), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            int stride = Math.Abs(data.Stride);
            var bytes = new byte[stride * workH];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            bool bottomUp = data.Stride < 0;
            for (int y = 0; y < workH; y++)
            {
                int row = bottomUp ? workH - 1 - y : y; // GDI+ Scan0 starts at the TOP row for positive stride
                int rowOff = row * stride;
                for (int x = 0; x < workW; x++)
                {
                    int off = rowOff + x * 3; // BGR
                    int b = bytes[off];
                    int gg = bytes[off + 1];
                    int r = bytes[off + 2];
                    int idx = y * workW + x;
                    skin[idx] = IsSkin(r, gg, b);
                    luminance[idx] = (byte)(0.299 * r + 0.587 * gg + 0.114 * b);
                }
            }
        }
        finally
        {
            work.UnlockBits(data);
        }

        var candidates = new List<(int X, int Y, int W, int H, int Area)>();
        var visited = new bool[skin.Length];
        var stack = new Stack<int>();
        for (int start = 0; start < skin.Length; start++)
        {
            if (!skin[start] || visited[start])
            {
                continue;
            }

            int minX = workW;
            int maxX = 0;
            int minY = workH;
            int maxY = 0;
            int area = 0;
            stack.Push(start);
            visited[start] = true;
            while (stack.Count > 0)
            {
                int cur = stack.Pop();
                int cx = cur % workW;
                int cy = cur / workW;
                area++;
                if (cx < minX)
                {
                    minX = cx;
                }

                if (cx > maxX)
                {
                    maxX = cx;
                }

                if (cy < minY)
                {
                    minY = cy;
                }

                if (cy > maxY)
                {
                    maxY = cy;
                }

                if (cx > 0)
                {
                    Push(cur - 1);
                }

                if (cx < workW - 1)
                {
                    Push(cur + 1);
                }

                if (cy > 0)
                {
                    Push(cur - workW);
                }

                if (cy < workH - 1)
                {
                    Push(cur + workW);
                }
            }

            candidates.Add((minX, minY, maxX - minX + 1, maxY - minY + 1, area));
            continue;

            void Push(int n)
            {
                if (skin[n] && !visited[n])
                {
                    visited[n] = true;
                    stack.Push(n);
                }
            }
        }

        double imageArea = (double)workW * workH;
        var scored = new List<FaceBox>();
        foreach (var c in candidates.OrderByDescending(c => c.W * c.H))
        {
            if (c.W < 24 || c.H < 24)
            {
                continue;
            }

            if (c.Area < imageArea * 0.004)
            {
                continue;
            }

            double aspect = (double)c.W / c.H;
            if (aspect is < 0.5 or > 1.7)
            {
                continue;
            }

            double fill = (double)c.Area / (c.W * c.H);
            if (fill < 0.45)
            {
                continue;
            }

            bool eyes = HasEyePair(luminance, workW, c.X, c.Y, c.W, c.H);
            if (!eyes && fill < 0.72)
            {
                continue;
            }

            double score = fill * 0.6 + (eyes ? 0.4 : 0.1);
            var box = new FaceBox(
                (int)Math.Round(c.X / scale), (int)Math.Round(c.Y / scale),
                (int)Math.Round(c.W / scale), (int)Math.Round(c.H / scale), score);
            if (scored.Any(b => IoU(b, box) > 0.3))
            {
                continue;
            }

            scored.Add(box);
            if (scored.Count >= maxFaces)
            {
                break;
            }
        }

        return scored.OrderBy(b => b.CenterX).ToList();
    }

    private static bool HasEyePair(byte[] luminance, int strideW, int x, int y, int w, int h)
    {
        int leftDark = CountDark(luminance, strideW, x + (int)(w * 0.18), y + (int)(h * 0.22), (int)(w * 0.32), (int)(h * 0.30));
        int rightDark = CountDark(luminance, strideW, x + (int)(w * 0.50), y + (int)(h * 0.22), (int)(w * 0.32), (int)(h * 0.30));
        int needed = Math.Max(8, (int)(w * h * 0.004));
        return leftDark >= needed && rightDark >= needed;
    }

    private static int CountDark(byte[] lum, int strideW, int x0, int y0, int w, int h)
    {
        int count = 0;
        for (int yy = y0; yy < y0 + h; yy++)
        {
            for (int xx = x0; xx < x0 + w; xx++)
            {
                if (xx < 0 || yy < 0)
                {
                    continue;
                }

                int idx = yy * strideW + xx;
                if (idx < lum.Length && lum[idx] < 80)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static bool IsSkin(int r, int g, int b)
    {
        if (r < 60 || g < 30 || b < 15)
        {
            return false;
        }

        if (r <= g || r <= b)
        {
            return false;
        }

        double cb = 128 - 0.168736 * r - 0.331264 * g + 0.5 * b;
        double cr = 128 + 0.5 * r - 0.418688 * g - 0.081312 * b;
        return cb is >= 78 and <= 138 && cr is >= 128 and <= 192;
    }

    private static double IoU(FaceBox a, FaceBox b)
    {
        int x1 = Math.Max(a.X, b.X);
        int y1 = Math.Max(a.Y, b.Y);
        int x2 = Math.Min(a.X + a.Width, b.X + b.Width);
        int y2 = Math.Min(a.Y + a.Height, b.Y + b.Height);
        if (x2 <= x1 || y2 <= y1)
        {
            return 0;
        }

        double inter = (double)(x2 - x1) * (y2 - y1);
        double union = (double)a.Width * a.Height + (double)b.Width * b.Height - inter;
        return union <= 0 ? 0 : inter / union;
    }

    /// <summary>
    /// Plain-language people summary for an examined image ("one person centre-left, one right").
    /// </summary>
    public static string DescribePeople(IReadOnlyList<FaceBox> faces, int imageWidth)
    {
        if (faces.Count == 0)
        {
            return "I don't see any faces in that.";
        }

        var parts = faces.Select(f =>
        {
            double fx = imageWidth > 0 ? (double)f.CenterX / imageWidth : 0.5;
            string where = fx < 0.33 ? "left" : fx > 0.66 ? "right" : "centre";
            double fy = f.CenterY;
            string depth = fy < 120 ? " at the back" : "";
            return $"{where}{depth}";
        }).ToList();
        return faces.Count == 1
            ? $"I see one person ({parts[0]})."
            : $"I see {faces.Count} people ({string.Join(", ", parts)}).";
    }
}
