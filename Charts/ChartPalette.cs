using System.Globalization;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// Chart colors. The categorical palette is a validated 8-slot set (fixed order — the order is what keeps adjacent
/// series apart for color-blind readers) with separate steps for light and dark surfaces. Validated on every XUI
/// theme surface: adjacent CVD ΔE 9.1 (light) / 8.4 (dark), normal-vision ΔE ≥ 19.3. Colors are assigned by the
/// series' position, never by rank, so hiding a series doesn't repaint the others. There is no 9th color: fold the
/// tail into "Other" or use small multiples.
/// </summary>
public static class ChartPalette
{
    private static readonly Color[] s_light = [
        Hex("2a78d6"),
        Hex("eb6834"),
        Hex("1baf7a"),
        Hex("eda100"),
        Hex("e87ba4"),
        Hex("008300"),
        Hex("6250d6"),
        Hex("e34948")];
    private static readonly Color[] s_dark = [
        Hex("3987e5"),
        Hex("d95926"),
        Hex("199e70"),
        Hex("c98500"),
        Hex("d55181"),
        Hex("0ca30c"),
        Hex("9085e9"),
        Hex("e66767")];

    /// <summary>
    /// Number of categorical slots.
    /// </summary>
    public const int SlotCount = 8;

    public static IReadOnlyList<Color> Light => s_light;
    public static IReadOnlyList<Color> Dark => s_dark;

    /// <summary>
    /// The categorical color for a slot (0-7) on a light or dark surface. Slots past 7 wrap, which you should avoid.
    /// </summary>
    public static Color Series(int slot, bool dark) => (dark ? s_dark : s_light)[((slot % SlotCount) + SlotCount) % SlotCount];

    /// <summary>
    /// Status colors (reserved for meaning: good / warning / serious / critical). Pair them with an icon or label.
    /// </summary>
    public static Color Good => Hex("0ca30c");

    public static Color Warning => Hex("fab219");
    public static Color Serious => Hex("ec835a");
    public static Color Critical => Hex("d03b3b");

    /// <summary>
    /// The sequential (magnitude) ramp, light → dark blue.
    /// </summary>
    public static IReadOnlyList<Color> SequentialBlue
 { get; } =
        [
            Hex("cde2fb"),
            Hex("b7d3f6"),
            Hex("9ec5f4"),
            Hex("86b6ef"),
            Hex("6da7ec"),
            Hex("5598e7"),
            Hex("3987e5"),
            Hex("2a78d6"),
            Hex("256abf"),
            Hex("1c5cab"),
            Hex("184f95"),
            Hex("104281"),
            Hex("0d366b")];

    /// <summary>
    /// Surface charts draw on: the theme's white surface in light themes (where the palette was validated), the window color in dark ones.
    /// </summary>
    public static Color Surface(XTheme t) => t.IsDark ? t.Window : t.Surface;

    public static Color Grid(XTheme t) => ColorUtil.Blend(Surface(t), t.Text, t.IsDark ? 0.10f : 0.09f);
    public static Color Baseline(XTheme t) => ColorUtil.Blend(Surface(t), t.Text, t.IsDark ? 0.22f : 0.24f);

    /// <summary>
    /// Text set inside a colored fill: white, or near-black on light fills (yellow, warning).
    /// </summary>
    public static Color TextOn(Color fill)
    {
        double l = 0.2126 * Lin(fill.R) + 0.7152 * Lin(fill.G) + 0.0722 * Lin(fill.B);
        return l > 0.36 ? Color.FromArgb(11, 11, 11) : Color.White;
        static double Lin(int c)
        {
            double v = c / 255.0;
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
    }

    /// <summary>
    /// Sequential (magnitude) color for t in 0..1: one hue, light to dark on light surfaces and dark to bright on dark
    /// ones, so "more" always stands out from the surface.
    /// </summary>
    public static Color Sequential(double t, bool dark)
    {
        t = Math.Clamp(double.IsNaN(t) ? 0 : t, 0, 1);
        var ramp = SequentialBlue;
        if (dark)
        {
            var lo = Hex("1d2b40");
            var hi = Hex("9ec5f4");
            return t < 0.5 ? Lerp(lo, ramp[6], t * 2) : Lerp(ramp[6], hi, (t - 0.5) * 2);
        }

        double pos = t * (ramp.Count - 1);
        int i = Math.Min(ramp.Count - 2, (int)pos);
        return Lerp(ramp[i], ramp[i + 1], pos - i);
    }

    /// <summary>
    /// Diverging (polarity) color for t in 0..1: blue below the midpoint, orange above, a neutral gray at 0.5 (never a
    /// hue at the midpoint). Blue/orange stays apart for every common color-vision deficiency.
    /// </summary>
    public static Color Diverging(double t, bool dark)
    {
        t = Math.Clamp(double.IsNaN(t) ? 0.5 : t, 0, 1);
        Color low = dark ? Hex("6da7ec") : Hex("184f95");
        Color mid = dark ? Hex("3b3d44") : Hex("e9e9ec");
        Color high = dark ? Hex("f0915f") : Hex("a33c0c");
        return t < 0.5 ? Lerp(low, mid, t * 2) : Lerp(mid, high, (t - 0.5) * 2);
    }

    /// <summary>
    /// Perceptual interpolation (OKLab), so steps look evenly spaced.
    /// </summary>
    public static Color Lerp(Color a, Color b, double t)
    {
        var (l1, a1, b1) = ToOklab(a);
        var (l2, a2, b2) = ToOklab(b);
        return FromOklab(l1 + (l2 - l1) * t, a1 + (a2 - a1) * t, b1 + (b2 - b1) * t);
    }

    private static (double L, double A, double B) ToOklab(Color c)
    {
        static double Lin(int v)
        {
            double x = v / 255.0;
            return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
        }

        double r = Lin(c.R);
        double g = Lin(c.G);
        double b = Lin(c.B);
        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s, 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s, 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    private static Color FromOklab(double L, double A, double B)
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

    private static Color Hex(string h) => Color.FromArgb(
        int.Parse(h[..2], NumberStyles.HexNumber),
        int.Parse(h[2..4], NumberStyles.HexNumber),
        int.Parse(h[4..6], NumberStyles.HexNumber));
}
