using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Cognition;

/// <summary>
/// Drawing cell ("hand"): renders pictures from words — ASCII art inline,
/// SVG markup, and PNG files (caller chooses a charter-legal destination).
/// Deliberately a small honest library: shapes, a heart, a star, a house,
/// a cat face — drawn for real, pixel by pixel, no pretending.
/// </summary>
public static partial class DrawingEngine
{
    public static bool TryDrawAscii(string text, out string art)
    {
        art = "";
        string t = text.ToLowerInvariant();
        if (!Regex.IsMatch(t, @"draw|sketch|picture of|illustration|ascii"))
        {
            return false;
        }

        if (t.Contains("cat"))
        {
            art = Cat;
            return true;
        }

        if (t.Contains("owl"))
        {
            art = Owl;
            return true;
        }

        if (t.Contains("heart"))
        {
            art = Heart;
            return true;
        }

        if (t.Contains("star"))
        {
            art = Star;
            return true;
        }

        if (t.Contains("house"))
        {
            art = House;
            return true;
        }

        if (t.Contains("tree"))
        {
            art = Tree;
            return true;
        }

        if (t.Contains("circle"))
        {
            art = Circle(19);
            return true;
        }

        if (t.Contains("triangle"))
        {
            art = Triangle(11);
            return true;
        }

        if (t.Contains("rectangle") || t.Contains("box"))
        {
            art = Rectangle(34, 11);
            return true;
        }

        if (t.Contains("spiral"))
        {
            art = Spiral(35, 17);
            return true;
        }

        art = "I can draw these for you — try:\n" +
              "• draw a cat   • draw a heart   • draw a star\n" +
              "• draw a house • draw a tree     • draw an owl\n" +
              "• draw a circle / triangle / rectangle / spiral\n" +
              "Say \"draw a heart as png\" and I'll also save a real PNG you can open.";
        return true;
    }

    /// <summary>
    /// Renders the named subject to a PNG file at <paramref name="pngPath"/> (parent dirs created).
    /// </summary>
    public static bool TrySavePng(string text, string pngPath, out string message)
    {
        message = "";
        string t = text.ToLowerInvariant();
        using var bmp = new Bitmap(640, 420);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(24, 26, 30));
            using var pen = new Pen(Color.FromArgb(240, 120, 70), 5);
            using var fill = new SolidBrush(Color.FromArgb(90, 200, 190));
            int w = bmp.Width;
            int h = bmp.Height;
            if (t.Contains("circle"))
            {
                g.FillEllipse(fill, 140, 40, 360, 340);
                g.DrawEllipse(pen, 140, 40, 360, 340);
            }
            else if (t.Contains("triangle"))
            {
                var pts = new[] { new Point(320, 50), new Point(80, 370), new Point(560, 370) };
                g.FillPolygon(fill, pts);
                g.DrawPolygon(pen, pts);
            }
            else if (t.Contains("heart"))
            {
                var pts = HeartPoints(w / 2, h / 2, 150);
                g.FillPolygon(new SolidBrush(Color.FromArgb(230, 80, 110)), pts);
            }
            else if (t.Contains("star"))
            {
                var pts = StarPoints(w / 2, h / 2, 180, 80, 10);
                g.FillPolygon(new SolidBrush(Color.FromArgb(250, 200, 80)), pts);
            }
            else if (t.Contains("house"))
            {
                g.FillRectangle(fill, 190, 220, 260, 160);
                g.FillPolygon(new SolidBrush(Color.FromArgb(230, 80, 110)),
                    new[] { new Point(160, 220), new Point(320, 90), new Point(480, 220) });
                g.FillRectangle(new SolidBrush(Color.FromArgb(70, 50, 30)), 295, 300, 50, 80);
            }
            else
            {
                g.DrawEllipse(pen, 140, 40, 360, 340);
                g.DrawLine(pen, 80, 380, 560, 380);
            }
        }

        string? dir = Path.GetDirectoryName(Path.GetFullPath(pngPath));
        if (dir != null)
        {
            Directory.CreateDirectory(dir);
        }

        bmp.Save(pngPath, System.Drawing.Imaging.ImageFormat.Png);
        message = $"Drawing saved to {pngPath} ({new FileInfo(pngPath).Length:N0} bytes). Ask me to look at it and I'll describe my own artwork back.";
        return true;
    }

    public static string ToSvg(string text)
    {
        string t = text.ToLowerInvariant();
        string shape;
        if (t.Contains("circle"))
        {
            shape = "<circle cx=\"320\" cy=\"210\" r=\"170\" fill=\"#5ac8be\" stroke=\"#f07846\" stroke-width=\"5\"/>";
        }
        else if (t.Contains("triangle"))
        {
            shape = "<polygon points=\"320,40 80,380 560,380\" fill=\"#5ac8be\" stroke=\"#f07846\" stroke-width=\"5\"/>";
        }
        else if (t.Contains("heart"))
        {
            var pts = string.Join(" ", HeartPoints(320, 210, 150).Select(p => $"{p.X},{p.Y}"));
            shape = $"<polygon points=\"{pts}\" fill=\"#e6506e\"/>";
        }
        else if (t.Contains("star"))
        {
            var pts = string.Join(" ", StarPoints(320, 210, 180, 80, 10).Select(p => $"{p.X},{p.Y}"));
            shape = $"<polygon points=\"{pts}\" fill=\"#fac850\"/>";
        }
        else
        {
            shape = "<rect x=\"140\" y=\"60\" width=\"360\" height=\"300\" fill=\"none\" stroke=\"#5ac8be\" stroke-width=\"5\"/>";
        }

        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"640\" height=\"420\" viewBox=\"0 0 640 420\">\n" +
               "<rect width=\"640\" height=\"420\" fill=\"#181a1e\"/>\n" + shape + "\n</svg>";
    }

    // ------------------------------------------------------------------ ASCII library

    private const string Cat =
        " /\\_/\\\n" +
        "( o.o )\n" +
        " > ^ <";

    private const string Owl =
        "  /\\  /\\\n" +
        " (o)(o)\n" +
        "  \\ vv /\n" +
        " /|~~~~|\\\n" +
        "  |    |";

    private const string Heart =
        "  ♥♥♥   ♥♥♥\n" +
        " ♥♥♥♥♥ ♥♥♥♥♥\n" +
        "♥♥♥♥♥♥♥♥♥♥♥\n" +
        " ♥♥♥♥♥♥♥♥♥\n" +
        "  ♥♥♥♥♥♥♥\n" +
        "   ♥♥♥♥♥\n" +
        "    ♥♥♥\n" +
        "     ♥";

    private const string Star =
        "        *\n" +
        "       ***\n" +
        "  *************\n" +
        "   ***********\n" +
        "    *********\n" +
        "   **** ****\n" +
        "  ***     ***";

    private const string House =
        "     /\\\n" +
        "    /  \\\n" +
        "   /____\\\n" +
        "  |  __  |\n" +
        "  | |  | |\n" +
        "  |_|__|_|";

    private const string Tree =
        "     ^\n" +
        "    ***\n" +
        "   *****\n" +
        "  *******\n" +
        "    |||\n" +
        "    |||";

    private static string Circle(int radius)
    {
        var sb = new StringBuilder();
        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius * 2; x <= radius * 2; x++)
            {
                double dx = x / 2.0;
                double dy = y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                sb.Append(Math.Abs(d - radius) < 0.8 ? '*' : ' ');
            }

            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    private static string Triangle(int height)
    {
        var sb = new StringBuilder();
        for (int row = 0; row < height; row++)
        {
            sb.Append(' ', (height - row) * 2);
            sb.Append('*', row * 4 + 1);
            sb.AppendLine();
        }

        sb.Append('*', height * 4 + 1);
        return sb.ToString().TrimEnd();
    }

    private static string Rectangle(int w, int h)
    {
        var sb = new StringBuilder();
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                sb.Append(y == 0 || y == h - 1 || x == 0 || x == w - 1 ? '*' : ' ');
            }

            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    private static string Spiral(int w, int h)
    {
        var grid = new char[h, w];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                grid[y, x] = ' ';
            }
        }

        double cx = w / 2.0;
        double cy = h / 2.0;
        for (double t = 0; t < Math.PI * 6; t += 0.05)
        {
            double r = t * 0.9;
            int x = (int)(cx + r * Math.Cos(t) * 1.6);
            int y = (int)(cy + r * Math.Sin(t));
            if (x >= 0 && x < w && y >= 0 && y < h)
            {
                grid[y, x] = '*';
            }
        }

        var sb = new StringBuilder();
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                sb.Append(grid[y, x]);
            }

            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    private static Point[] HeartPoints(int cx, int cy, int scale)
    {
        var pts = new List<Point>();
        for (double t = 0; t <= Math.PI * 2; t += 0.05)
        {
            double x = 16 * Math.Pow(Math.Sin(t), 3);
            double y = 13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t);
            pts.Add(new Point(cx + (int)(x * scale / 16), cy - (int)(y * scale / 16)));
        }

        return pts.ToArray();
    }

    private static Point[] StarPoints(int cx, int cy, int outer, int inner, int points)
    {
        var pts = new Point[points * 2];
        for (int i = 0; i < points * 2; i++)
        {
            double r = i % 2 == 0 ? outer : inner;
            double a = -Math.PI / 2 + i * Math.PI / points;
            pts[i] = new Point(cx + (int)(r * Math.Cos(a)), cy + (int)(r * Math.Sin(a)));
        }

        return pts;
    }
}
