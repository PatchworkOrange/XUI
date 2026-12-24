using XUI.Syntax;

namespace XUI.Theming;

/// <summary>
/// WCAG contrast audit and repair for themes: text on every surface and fill 4.5:1, inactive titles 3:1, accent /
/// focus / status colors against the surface 3:1, syntax tokens 4.5:1 on the editor background (3:1 for comments
/// and punctuation). <see cref="AutoFix"/> moves the failing colors' lightness (keeping hue) until they pass.
/// </summary>
public static class ThemeContrast
{
    /// <summary>
    /// Background key for the code editor (computed from the theme, not editable directly).
    /// </summary>
    public const string EditorBackgroundKey = "(editor background)";

    private static readonly (string Fg, string Bg, double Min, string What)[] s_rules = BuildRules();

    private static (string, string, double, string)[] BuildRules()
    {
        var r = new List<(string, string, double, string)>();
        foreach (var bg in new[] {
            "Window",
            "Surface",
            "SurfaceHover",
            "SurfacePressed",
            "InputBack",
            "MenuBack",
            "MenuHover",
            "RibbonBack",
            "TabStripBack" })
        {
            r.Add(("Text", bg, 4.5, "Text on " + ThemeSlots.Words(bg).ToLowerInvariant()));
        }

        r.Add(("TextMuted", "Surface", 4.5, "Muted text on surface"));
        r.Add(("TextMuted", "Window", 4.5, "Muted text on window"));
        foreach (var bg in new[] { "Accent", "AccentHover", "AccentPressed", "AccentGradientEnd" })
        {
            r.Add(("AccentText", bg, 4.5, "Accent text on " + ThemeSlots.Words(bg).ToLowerInvariant()));
        }

        r.Add(("SelectionText", "Selection", 4.5, "Selected text"));
        r.Add(("TitleBarText", "TitleBarBack", 4.5, "Title text"));
        r.Add(("TitleBarText", "TitleBarBackEnd", 4.5, "Title text on gradient end"));
        r.Add(("TitleBarTextInactive", "TitleBarBackInactive", 3, "Inactive title text"));
        r.Add(("CloseButtonHoverText", "CloseButtonHover", 4.5, "Close glyph"));
        r.Add(("TabSelectedText", "TabSelected", 4.5, "Selected tab text"));
        r.Add(("RibbonGroupCaption", "RibbonBack", 4.5, "Ribbon group captions"));
        r.Add(("RibbonAppButtonText", "RibbonAppButton", 4.5, "Application button text"));
        r.Add(("Accent", "Surface", 3, "Accent against surface"));
        r.Add(("BorderFocused", "Surface", 3, "Focus outline against surface"));
        r.Add(("Danger", "Surface", 3, "Danger against surface"));
        r.Add(("Success", "Surface", 3, "Success against surface"));
        r.Add(("Warning", "Surface", 3, "Warning against surface"));
        foreach (var k in Enum.GetValues<TokenKind>())
        {
            r.Add(("Syntax." + k, EditorBackgroundKey, k is TokenKind.Comment or TokenKind.DocComment or TokenKind.Punctuation
                ? 3
                : 4.5, "Code: " + ThemeSlots.Words(k.ToString()).ToLowerInvariant()));
        }

        return [.. r];
    }

    /// <summary>
    /// The code editor's background for a theme (as XCodeEditor paints it).
    /// </summary>
    public static Color EditorBackground(XTheme t) => t.IsDark ? ColorUtil.Darken(t.Window, 0.12f) : t.Surface;

    private static Color Value(XTheme t, string key) => key == EditorBackgroundKey ? EditorBackground(t) : ThemeSlots.Find(key)!.Get(t);

    /// <summary>
    /// Every applicable check (pairs with an empty optional color are skipped).
    /// </summary>
    public static List<ContrastCheck> Audit(XTheme t)
    {
        var list = new List<ContrastCheck>();
        foreach (var (fgKey, bgKey, min, what) in s_rules)
        {
            var fg = Value(t, fgKey);
            var bg = Value(t, bgKey);
            if (fg.IsEmpty || bg.IsEmpty)
            {
                continue;
            }

            list.Add(new ContrastCheck(what, fgKey, bgKey, fg, bg, Ratio(Over(fg, bg), bg), min));
        }

        return list;
    }

    /// <summary>
    /// Checks that involve a slot (as foreground or background).
    /// </summary>
    public static List<ContrastCheck> AuditSlot(XTheme t, string key) => Audit(t)
        .Where(c => c.ForegroundKey == key || c.BackgroundKey == key)
        .ToList();

    /// <summary>
    /// WCAG 2 contrast ratio (1..21).
    /// </summary>
    public static double Ratio(Color a, Color b)
    {
        double x = RelativeLuminance(a);
        double y = RelativeLuminance(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    public static double RelativeLuminance(Color c) => 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);

    private static double Lin(int v)
    {
        double c = v / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    /// <summary>
    /// A translucent color composited over its background.
    /// </summary>
    public static Color Over(Color top, Color under) => top.A == 255 ? top
        : Color.FromArgb(
            255,
            (top.R * top.A + under.R * (255 - top.A)) / 255,
            (top.G * top.A + under.G * (255 - top.A)) / 255,
            (top.B * top.A + under.B * (255 - top.A)) / 255);

    /// <summary>
    /// The closest color to <paramref name="fg"/> (same hue, lightness moved away from the background) that reaches
    /// <paramref name="min"/>:1 on <paramref name="bg"/>. Returns <paramref name="fg"/> if it already passes; returns
    /// pure black or white (whichever is better) when nothing on that hue can reach it.
    /// </summary>
    public static Color FixForeground(Color fg, Color bg, double min)
    {
        if (Ratio(fg, bg) >= min)
        {
            return fg;
        }

        var (l, a, b) = ToOklab(fg);
        double bgL = ToOklab(bg).L;
        foreach (bool up in new[] { bgL < 0.6, bgL >= 0.6 })
        {
            double lo = l;
            double hi = up ? 1.0 : 0.0;
            var end = FromOklab(hi, a * (up ? 0.2 : 0.4), b * (up ? 0.2 : 0.4));
            if (Ratio(end, bg) < min)
            {
                continue;
            }

            // binary search the smallest lightness move that passes
            for (int i = 0; i < 24; i++)
            {
                double mid = (lo + hi) / 2;
                double keep = 1 - Math.Abs(mid - l) * 0.8; // reduce chroma as we approach black/white so it stays in gamut
                if (Ratio(FromOklab(mid, a * keep, b * keep), bg) >= min)
                {
                    hi = mid;
                }
                else
                {
                    lo = mid;
                }
            }

            double k2 = 1 - Math.Abs(hi - l) * 0.8;
            return Color.FromArgb(fg.A, FromOklab(hi, a * k2, b * k2));
        }

        return Ratio(Color.Black, bg) >= Ratio(Color.White, bg) ? Color.Black : Color.White;
    }

    /// <summary>
    /// Black or white, whichever reads better on a fill.
    /// </summary>
    public static Color BestTextOn(Color fill) => Ratio(Color.Black, fill) >= Ratio(Color.White, fill) ? Color.Black : Color.White;

    /// <summary>
    /// Repairs every failing check (foreground first; if the foreground can't get there, the background is moved
    /// instead). Returns the keys that changed. Edits <paramref name="t"/> in place; syntax gets its own palette copy.
    /// </summary>
    public static List<string> AutoFix(XTheme t)
    {
        var changed = new List<string>();
        void Mark(string key)
        {
            if (!changed.Contains(key))
            {
                changed.Add(key);
            }
        }

        for (int pass = 0; pass < 8; pass++)
        {
            var audit = Audit(t);
            var failingFgs = audit.Where(c => !c.Passes).Select(c => c.ForegroundKey).Distinct().ToList();
            if (failingFgs.Count == 0)
            {
                break;
            }

            foreach (var fgKey in failingFgs)
            {
                // one foreground often sits on several backgrounds (accent text on accent / hover / pressed):
                // pick the closest candidate that passes on all of them
                var mine = Audit(t).Where(c => c.ForegroundKey == fgKey).ToList();
                if (mine.All(c => c.Passes))
                {
                    continue;
                }

                var fgSlot = ThemeSlots.Find(fgKey)!;
                var fg = mine[0].Foreground;
                var candidates = mine.Where(c => !c.Passes).Select(c => FixForeground(
                    fg,
                    c.Background,
                    c.Required)).Append(Color.Black).Append(Color.White)
                    .Select(c => Color.FromArgb(fg.A, c)).Distinct().OrderBy(c => Distance(c, fg)).ToList();
                var pick = candidates.FirstOrDefault(cand => mine.All(c => Ratio(Over(cand, c.Background), c.Background) >= c.Required));
                if (!pick.IsEmpty)
                {
                    fgSlot.Set(t, pick);
                    Mark(fgKey);
                    continue;
                }

                // no single foreground works: settle the foreground once (the current color, black or white, whichever
                // has the best worst-case ratio over all its backgrounds), then move only the backgrounds that still fail
                var settled = new[] { fg, Color.FromArgb(fg.A, Color.Black), Color.FromArgb(fg.A, Color.White) }
                    .OrderByDescending(cand => mine.Min(c => Ratio(Over(cand, c.Background), c.Background) / c.Required)).First();
                if (settled.ToArgb() != fg.ToArgb())
                {
                    fgSlot.Set(t, settled);
                    Mark(fgKey);
                }

                foreach (var c in mine)
                {
                    if (Ratio(Over(settled, c.Background), c.Background) >= c.Required)
                    {
                        continue;
                    }

                    if (c.BackgroundKey == EditorBackgroundKey || ThemeSlots.Find(c.BackgroundKey) is not { } bgSlot)
                    {
                        continue;
                    }

                    bgSlot.Set(t, Color.FromArgb(c.Background.A, FixForeground(c.Background, settled, c.Required)));
                    Mark(bgSlot.Key);
                }
            }
        }

        return changed;
    }

    /// <summary>
    /// Perceptual distance (OKLab).
    /// </summary>
    private static double Distance(Color a, Color b)
    {
        var (l1, a1, b1) = ToOklab(a);
        var (l2, a2, b2) = ToOklab(b);
        return Math.Sqrt((l1 - l2) * (l1 - l2) + (a1 - a2) * (a1 - a2) + (b1 - b2) * (b1 - b2));
    }

    #region OKLab

    internal static (double L, double A, double B) ToOklab(Color c)
    {
        double r = Lin(c.R);
        double g = Lin(c.G);
        double b = Lin(c.B);
        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s, 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s, 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    internal static Color FromOklab(double L, double A, double B)
    {
        double l = Math.Pow(L + 0.3963377774 * A + 0.2158037573 * B, 3);
        double m = Math.Pow(L - 0.1055613458 * A - 0.0638541728 * B, 3);
        double s = Math.Pow(L - 0.0894841775 * A - 1.2914855480 * B, 3);
        double r = 4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s;
        double g = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s;
        double b = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s;
        static int Gam(double x)
        {
            x = Math.Clamp(x, 0, 1);
            return (int)Math.Round(255 * (x <= 0.0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - 0.055));
        }

        return Color.FromArgb(Gam(r), Gam(g), Gam(b));
    }

    /// <summary>
    /// OKLCH: lightness 0..1, chroma ~0..0.37, hue in degrees.
    /// </summary>
    internal static Color FromOklch(double L, double C, double hueDeg)
    {
        double h = hueDeg * Math.PI / 180;
        return FromOklab(L, C * Math.Cos(h), C * Math.Sin(h));
    }

    internal static double HueOf(Color c)
    {
        var (_, a, b) = ToOklab(c);
        return Math.Atan2(b, a) * 180 / Math.PI;
    }

    internal static double ChromaOf(Color c)
    {
        var (_, a, b) = ToOklab(c);
        return Math.Sqrt(a * a + b * b);
    }

    #endregion
}
