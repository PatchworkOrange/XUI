using System.Globalization;

namespace XUI.Navigation;

/// <summary>
/// Draws icon-font glyphs (Segoe Fluent Icons on Windows 11, Segoe MDL2 Assets on Windows 10), so navigation
/// items need no image files. Glyph strings may be the character itself or its hex code ("E80F", "U+E80F").
/// </summary>
public static class GlyphPainter
{
    public static readonly string FontName =
        FontFamily.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

    private static readonly Dictionary<int, Font> Fonts = [];

    /// <summary>
    /// Turns "E80F" / "U+E80F" / an icon name ("Cut", see <see cref="Icons.XIcons"/>) / "" into the glyph character.
    /// Anything else (the character itself, or several characters) is returned unchanged.
    /// </summary>
    public static string Resolve(string? glyph)
    {
        if (string.IsNullOrEmpty(glyph))
        {
            return "";
        }

        var g = glyph.Trim();
        if (g.StartsWith("U+", StringComparison.OrdinalIgnoreCase))
        {
            g = g[2..];
        }

        if (g.Length is >= 4 and <= 5
            && int.TryParse(g, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code)
            && code <= 0x10FFFF)
        {
            return char.ConvertFromUtf32(code);
        }

        if (g.Length >= 2 && char.IsAsciiLetter(g[0]) && Icons.XIcons.Find(g) is { } icon)
        {
            return icon.Text;
        }

        return glyph;
    }

    private static readonly Dictionary<int, Font> SymbolFonts = [];

    /// <summary>
    /// The icon font at a pixel size (cached; do not dispose).
    /// </summary>
    public static Font GetFont(float pixelSize)
    {
        int key = (int)Math.Round(pixelSize * 10);
        if (!Fonts.TryGetValue(key, out var f))
        {
            Fonts[key] = f = new Font(FontName, pixelSize, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        return f;
    }

    /// <summary>
    /// The right font for a resolved glyph string: the icon font for private-use code points, Segoe UI Symbol for
    /// ordinary Unicode symbols (cached; do not dispose).
    /// </summary>
    public static Font GetFontFor(string resolved, float pixelSize)
    {
        if (resolved.Length == 0 || Icons.XIcons.IsIconFontCode(char.ConvertToUtf32(resolved, 0)))
        {
            return GetFont(pixelSize);
        }

        int key = (int)Math.Round(pixelSize * 10);
        if (!SymbolFonts.TryGetValue(key, out var f))
        {
            SymbolFonts[key] = f = new Font(Icons.XIcons.SymbolFontName, pixelSize, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        return f;
    }

    public static void Draw(Graphics g, string? glyph, Rectangle bounds, Color color, float pixelSize)
    {
        var s = Resolve(glyph);
        if (s.Length == 0)
        {
            return;
        }

        TextRenderer.DrawText(g, s, GetFontFor(s, pixelSize), bounds, color,
            TextFormatFlags.HorizontalCenter
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.NoPadding
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.PreserveGraphicsClipping);
    }

    /// <summary>
    /// Renders a glyph to a new bitmap the caller owns (for menus and other places that need an Image).
    /// </summary>
    public static Bitmap ToBitmap(string? glyph, int size, Color color) => Icons.XIcons.Render(glyph, size, color);

    /// <summary>
    /// Draws an image if present, else the glyph.
    /// </summary>
    public static void DrawIcon(
        Graphics g,
        Image? image,
        string? glyph,
        Rectangle bounds,
        Color color,
        float pixelSize,
        bool enabled = true)
    {
        if (image != null)
        {
            int s = (int)pixelSize;
            var r = new Rectangle(bounds.X + (bounds.Width - s) / 2, bounds.Y + (bounds.Height - s) / 2, s, s);
            Drawing.Painter.DrawImage(g, image, r, enabled);
        }
        else
        {
            Draw(g, glyph, bounds, color, pixelSize);
        }
    }

    /// <summary>
    /// Parses an indented outline ("Parent", "  Child|E80F") into (level, text, glyph) entries.
    /// Indent = tabs or pairs of spaces; "|" separates an optional glyph code.
    /// </summary>
    public static List<(int Level, string Text, string Glyph)> ParseOutline(string? text)
    {
        var result = new List<(int, string, string)>();
        foreach (var raw in (text ?? "").Replace("\r\n", "\n").Split('\n'))
        {
            if (raw.Trim().Length == 0)
            {
                continue;
            }

            int spaces = 0;
            foreach (char c in raw)
            {
                if (c == ' ')
                {
                    spaces++;
                }
                else if (c == '\t')
                {
                    spaces += 2;
                }
                else
                {
                    break;
                }
            }

            var line = raw.Trim();
            int bar = line.LastIndexOf('|');
            string t = bar >= 0 ? line[..bar].Trim() : line;
            string glyph = bar >= 0 ? line[(bar + 1)..].Trim() : "";
            result.Add((spaces / 2, t, glyph));
        }

        return result;
    }
}
