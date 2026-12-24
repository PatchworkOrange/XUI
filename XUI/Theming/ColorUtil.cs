namespace XUI.Theming;

public static class ColorUtil
{
    public static Color Blend(Color from, Color to, float t)
    {
        if (t <= 0)
        {
            return from;
        }

        if (t >= 1)
        {
            return to;
        }

        return Color.FromArgb(
            (int)(from.A + (to.A - from.A) * t),
            (int)(from.R + (to.R - from.R) * t),
            (int)(from.G + (to.G - from.G) * t),
            (int)(from.B + (to.B - from.B) * t));
    }

    public static Color Lighten(Color c, float amount) => Blend(c, Color.FromArgb(c.A, 255, 255, 255), amount);
    public static Color Darken(Color c, float amount) => Blend(c, Color.FromArgb(c.A, 0, 0, 0), amount);
    public static Color WithAlpha(Color c, int alpha) => Color.FromArgb(Math.Clamp(alpha, 0, 255), c.R, c.G, c.B);

    public static double Luminance(Color c) => (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;

    /// <summary>
    /// Returns <paramref name="value"/> unless it is empty, in which case <paramref name="fallback"/>.
    /// </summary>
    public static Color Or(this Color value, Color fallback) => value.IsEmpty ? fallback : value;

    public static Color Hex(string hex)
    {
        hex = hex.TrimStart('#');
        int v = Convert.ToInt32(hex, 16);
        return hex.Length == 8
            ? Color.FromArgb((v >> 24) & 255, (v >> 16) & 255, (v >> 8) & 255, v & 255)
            : Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255);
    }
}
