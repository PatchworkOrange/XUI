using System.Drawing.Imaging;

namespace XUI.Imaging;

/// <summary>
/// Tolerance flood fill on a bitmap (in place), 4-connected.
/// </summary>
public static class FloodFill
{
    /// <returns>Number of pixels filled.</returns>
    public static int Fill(Bitmap bitmap, int startX, int startY, Color fillColor, int tolerance = 0)
    {
        int w = bitmap.Width;
        int h = bitmap.Height;
        if (startX < 0 || startY < 0 || startX >= w || startY >= h)
        {
            return 0;
        }

        var rect = new Rectangle(0, 0, w, h);
        var data = bitmap.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            var bytes = new byte[stride * h];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            int StartIdx(int x, int y) => y * stride + x * 4;

            int si = StartIdx(startX, startY);
            byte seedB = bytes[si];
            byte seedG = bytes[si + 1];
            byte seedR = bytes[si + 2];
            byte seedA = bytes[si + 3];
            if (seedB == fillColor.B && seedG == fillColor.G && seedR == fillColor.R && seedA == fillColor.A)
            {
                return 0;
            }

            bool Matches(int idx) =>
                Math.Abs(bytes[idx] - seedB) <= tolerance
                && Math.Abs(bytes[idx + 1] - seedG) <= tolerance
                && Math.Abs(bytes[idx + 2] - seedR) <= tolerance
                && Math.Abs(bytes[idx + 3] - seedA) <= tolerance;

            var visited = new bool[w * h];
            var stack = new Stack<(int X, int Y)>();
            stack.Push((startX, startY));
            int filled = 0;
            while (stack.Count > 0)
            {
                var (x, y) = stack.Pop();
                if (x < 0 || y < 0 || x >= w || y >= h)
                {
                    continue;
                }

                int vi = y * w + x;
                if (visited[vi])
                {
                    continue;
                }

                int idx = StartIdx(x, y);
                if (!Matches(idx))
                {
                    continue;
                }

                visited[vi] = true;
                bytes[idx] = fillColor.B;
                bytes[idx + 1] = fillColor.G;
                bytes[idx + 2] = fillColor.R;
                bytes[idx + 3] = fillColor.A;
                filled++;
                stack.Push((x + 1, y));
                stack.Push((x - 1, y));
                stack.Push((x, y + 1));
                stack.Push((x, y - 1));
            }

            System.Runtime.InteropServices.Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
            return filled;
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }
}
