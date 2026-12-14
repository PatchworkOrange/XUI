using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Cognition;

/// <summary>
/// Vision cell ("seeing"): opens an image the user names, reports dimensions
/// and format, colour and brightness statistics, a 2×2 quadrant light map,
/// dominant colour buckets, and an ASCII rendering she can "look at" in text.
/// This is honest pixel-level seeing — no invented object recognition.
/// </summary>
public static partial class VisionEngine
{
    private static readonly char[] ShadeRamp = [' ', '·', ':', '-', '=', '+', '*', '#', '@'];

    public static bool TryExtractImagePath(string text, out string? path)
    {
        path = null;
        // Quoted path first.
        var quoted = Regex.Match(text, "\"([^\"]+\\.(?:png|jpe?g|bmp|gif|webp|tiff?))\"", RegexOptions.IgnoreCase);
        if (quoted.Success && File.Exists(quoted.Groups[1].Value))
        {
            path = quoted.Groups[1].Value;
            return true;
        }

        foreach (Match m in PathPattern().Matches(text))
        {
            string candidate = m.Value.Trim().Trim('"', '\'', '(', ')', ',', ';');
            if (File.Exists(candidate))
            {
                path = candidate;
                return true;
            }
        }

        return false;
    }

    public static bool TryDescribe(string text, out string description)
    {
        description = "";
        if (!TryExtractImagePath(text, out string? path) || path == null)
        {
            // Mentions seeing but names no readable file.
            if (Regex.IsMatch(text, @"(?i)image|picture|photo|look at|describe this|seeing"))
            {
                description = "I want to look — give me a file path, e.g. \"look at C:\\pics\\photo.jpg\", " +
                              "and I'll report its size, colours, light and an ASCII view.";
                return true;
            }

            return false;
        }

        try
        {
            using var img = Image.FromFile(path);
            using var bmp = new Bitmap(img);
            var sb = new StringBuilder();
            sb.AppendLine($"Vision: {path}");
            sb.AppendLine($"• Size {bmp.Width}×{bmp.Height} px, format {img.RawFormat}, {bmp.PixelFormat}.");
            sb.AppendLine($"• Average colour #{AverageHex(bmp)}; overall brightness {Brightness(bmp):0}%.");

            // Quadrant brightness (top-left, top-right, bottom-left, bottom-right).
            double tl = Quadrant(bmp, 0, 0);
            double tr = Quadrant(bmp, bmp.Width / 2, 0);
            double bl = Quadrant(bmp, 0, bmp.Height / 2);
            double br = Quadrant(bmp, bmp.Width / 2, bmp.Height / 2);
            sb.AppendLine($"• Light map (brightness %): TL {tl:0} · TR {tr:0} · BL {bl:0} · BR {br:0} — " +
                          LightSummary(tl, tr, bl, br));

            var buckets = DominantBuckets(bmp);
            if (buckets.Count > 0)
            {
                sb.AppendLine("• Dominant colours: " + string.Join(", ", buckets.Select(b => $"#{b.Hex} {b.Percent:0}%")));
            }

            sb.AppendLine("• ASCII view (what I see as light and shade):");
            sb.Append(AsciiRender(bmp, 76, 34));
            description = sb.ToString().TrimEnd();
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or OutOfMemoryException)
        {
            description = $"Vision: I couldn't open '{path}' as an image ({ex.Message}).";
            return true;
        }
    }

    private static string LightSummary(double tl, double tr, double bl, double br)
    {
        var labels = new[] { ("top-left", tl), ("top-right", tr), ("bottom-left", bl), ("bottom-right", br) };
        var brightest = labels.MaxBy(x => x.Item2);
        var darkest = labels.MinBy(x => x.Item2);
        return $"brightest at the {brightest.Item1}, darkest at the {darkest.Item1}.";
    }

    private static string AverageHex(Bitmap bmp)
    {
        long r = 0;
        long g = 0;
        long b = 0;
        long n = 0;
        int stepX = Math.Max(1, bmp.Width / 64);
        int stepY = Math.Max(1, bmp.Height / 64);
        for (int y = 0; y < bmp.Height; y += stepY)
        {
            for (int x = 0; x < bmp.Width; x += stepX)
            {
                var c = bmp.GetPixel(x, y);
                r += c.R;
                g += c.G;
                b += c.B;
                n++;
            }
        }

        if (n == 0)
        {
            return "000000";
        }

        return $"{(byte)(r / n):X2}{(byte)(g / n):X2}{(byte)(b / n):X2}";
    }

    private static double Brightness(Bitmap bmp)
    {
        int stepX = Math.Max(1, bmp.Width / 48);
        int stepY = Math.Max(1, bmp.Height / 48);
        double sum = 0;
        long n = 0;
        for (int y = 0; y < bmp.Height; y += stepY)
        {
            for (int x = 0; x < bmp.Width; x += stepX)
            {
                var c = bmp.GetPixel(x, y);
                sum += 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                n++;
            }
        }

        return n == 0 ? 0 : sum / n / 255.0 * 100;
    }

    private static double Quadrant(Bitmap bmp, int x0, int y0)
    {
        int x1 = Math.Min(bmp.Width, x0 + Math.Max(1, bmp.Width / 2));
        int y1 = Math.Min(bmp.Height, y0 + Math.Max(1, bmp.Height / 2));
        int stepX = Math.Max(1, (x1 - x0) / 24);
        int stepY = Math.Max(1, (y1 - y0) / 24);
        double sum = 0;
        long n = 0;
        for (int y = y0; y < y1; y += stepY)
        {
            for (int x = x0; x < x1; x += stepX)
            {
                var c = bmp.GetPixel(x, y);
                sum += 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                n++;
            }
        }

        return n == 0 ? 0 : sum / n / 255.0 * 100;
    }

    private static List<Bucket> DominantBuckets(Bitmap bmp)
    {
        var counts = new Dictionary<(byte, byte, byte), long>();
        int stepX = Math.Max(1, bmp.Width / 96);
        int stepY = Math.Max(1, bmp.Height / 96);
        long total = 0;
        for (int y = 0; y < bmp.Height; y += stepY)
        {
            for (int x = 0; x < bmp.Width; x += stepX)
            {
                var c = bmp.GetPixel(x, y);
                var key = ((byte)(c.R / 32 * 32), (byte)(c.G / 32 * 32), (byte)(c.B / 32 * 32));
                counts[key] = counts.GetValueOrDefault(key) + 1;
                total++;
            }
        }

        if (total == 0)
        {
            return [];
        }

        return counts.OrderByDescending(kv => kv.Value).Take(4)
            .Select(kv => new Bucket($"{kv.Key.Item1:X2}{kv.Key.Item2:X2}{kv.Key.Item3:X2}", kv.Value * 100.0 / total))
            .ToList();
    }

    private static string AsciiRender(Bitmap bmp, int maxW, int maxH)
    {
        double aspect = (double)bmp.Width / Math.Max(1, bmp.Height);
        int w = maxW;
        int h = Math.Clamp((int)(w / aspect / 2), 4, maxH);
        var sb = new StringBuilder();
        for (int row = 0; row < h; row++)
        {
            int y = (int)((row + 0.5) * bmp.Height / h);
            for (int col = 0; col < w; col++)
            {
                int x = (int)((col + 0.5) * bmp.Width / w);
                var c = bmp.GetPixel(Math.Min(x, bmp.Width - 1), Math.Min(y, bmp.Height - 1));
                double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
                int idx = Math.Clamp((int)(lum * ShadeRamp.Length), 0, ShadeRamp.Length - 1);
                // Invert: dark pixels are the drawing. Ramp darkest -> '@'.
                int charIdx = ShadeRamp.Length - 1 - idx;
                sb.Append(ShadeRamp[charIdx]);
            }

            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    [GeneratedRegex(@"(?:[A-Za-z]:)?(?:\\[^\s\""'`<>|]+)+?\.(?:png|jpe?g|bmp|gif|webp|tiff?)", RegexOptions.IgnoreCase)]
    private static partial Regex PathPattern();
}
