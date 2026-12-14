using System.Globalization;

namespace XUI.Charts;

internal static class GaugeRanges
{
    /// <summary>
    /// Parses "0-60:Good; 60-85:Warning; 85-100:Critical" (names: Good, Warning, Serious, Critical, Accent, or #RRGGBB).
    /// </summary>
    public static List<GaugeRange> Parse(string text)
    {
        var list = new List<GaugeRange>();
        foreach (var part in (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = part.Split(':', 2, StringSplitOptions.TrimEntries);
            if (kv.Length != 2)
            {
                continue;
            }

            int dash = kv[0].IndexOf('-', 1);
            if (dash < 0)
            {
                continue;
            }

            if (!double.TryParse(kv[0][..dash], NumberStyles.Float, CultureInfo.InvariantCulture, out var a) ||
                !double.TryParse(kv[0][(dash + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out var b))
            {
                continue;
            }

            list.Add(new GaugeRange(Math.Min(a, b), Math.Max(a, b), ColorOf(kv[1])));
        }

        return list;
    }

    private static Color ColorOf(string name) => name.ToLowerInvariant() switch
    {
        "good" or "ok" => ChartPalette.Good,
        "warning" or "warn" => ChartPalette.Warning,
        "serious" => ChartPalette.Serious,
        "critical" or "danger" or "bad" => ChartPalette.Critical,
        "accent" => ChartPalette.Series(0, false),
        _ when name.StartsWith('#')
            && name.Length == 7 => Color.FromArgb(int.Parse(name[1..], NumberStyles.HexNumber) | unchecked((int)0xFF000000)),
        _ => Color.Gray,
    };

    public static Color? At(List<GaugeRange> ranges, double v) => ranges
        .Where(r => v >= r.From && v <= r.To)
        .Select(r => (Color?)r.Color)
        .LastOrDefault();
}
