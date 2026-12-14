using System.Globalization;

namespace XUI.Charts;

/// <summary>
/// Scale helpers: nice ticks and number formatting.
/// </summary>
public static class ChartMath
{
    /// <summary>
    /// Round tick values covering [min, max] with about <paramref name="target"/> intervals.
    /// </summary>
    public static (double Min, double Max, double Step) NiceRange(double min, double max, int target = 5)
    {
        if (double.IsNaN(min) || double.IsNaN(max))
        {
            return (0, 1, 0.2);
        }

        if (max < min)
        {
            (min, max) = (max, min);
        }

        if (max == min)
        {
            double pad = max == 0 ? 1 : Math.Abs(max) * 0.1;
            min -= pad;
            max += pad;
        }

        double step = NiceNumber((max - min) / Math.Max(1, target), round: true);
        double lo = Math.Floor(min / step) * step;
        double hi = Math.Ceiling(max / step) * step;
        return (lo, hi, step);
    }

    private static double NiceNumber(double x, bool round)
    {
        double exp = Math.Floor(Math.Log10(x));
        double f = x / Math.Pow(10, exp);
        double nf = round ? (f < 1.5 ? 1 : f < 3 ? 2 : f < 7 ? 5 : 10) : (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10);
        return nf * Math.Pow(10, exp);
    }

    /// <summary>
    /// "1,284" under 10,000, otherwise compact "12.9K" / "4.2M" / "1.1B".
    /// </summary>
    public static string Compact(double v, int decimals = 1)
    {
        double a = Math.Abs(v);
        string Fmt(double x, string suffix) => x.ToString("0." + new string('#', decimals), CultureInfo.CurrentCulture) + suffix;
        if (a >= 1e9)
        {
            return Fmt(v / 1e9, "B");
        }

        if (a >= 1e6)
        {
            return Fmt(v / 1e6, "M");
        }

        if (a >= 1e4)
        {
            return Fmt(v / 1e3, "K");
        }

        return Math.Abs(v - Math.Round(v)) < 1e-9
            ? v.ToString("N0", CultureInfo.CurrentCulture)
            : v.ToString("#,##0.##", CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Formats with a .NET format string, or Compact when the format is empty.
    /// </summary>
    public static string Format(double v, string format, bool compact)
    {
        if (format.Length > 0)
        {
            try
            {
                return v.ToString(format, CultureInfo.CurrentCulture);
            }
            catch (FormatException)
            {
            }
        }

        return compact ? Compact(v) : v.ToString("#,##0.##", CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Tick labels for one axis use one style: compact on an axis that reaches 10,000, full below.
    /// </summary>
    public static string AxisLabel(double v, double axisMax, string format)
    {
        if (format.Length > 0)
        {
            return Format(v, format, false);
        }

        double m = Math.Abs(axisMax);
        if (m >= 1e4)
        {
            // one style for the whole axis: every tick in the axis' unit (5K, 10K... / 0.5M, 1M...)
            var (div, suffix) = m >= 1e9 ? (1e9, "B") : m >= 1e6 ? (1e6, "M") : (1e3, "K");
            return v == 0 ? "0" : (v / div).ToString("0.##", CultureInfo.CurrentCulture) + suffix;
        }

        return v.ToString("#,##0.##", CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Nice date ticks: picks hours / days / weeks / months / years for the span.
    /// </summary>
    public static (List<DateTime> Ticks, string Format) DateTicks(DateTime min, DateTime max, int target = 6)
    {
        var span = max - min;
        var ticks = new List<DateTime>();
        if (span.TotalDays <= 2)
        {
            int h = new[] { 1, 2, 3, 6, 12 }.FirstOrDefault(s => span.TotalHours / s <= target, 24);
            var t = new DateTime(min.Year, min.Month, min.Day, min.Hour / h * h, 0, 0);
            for (; t <= max; t = t.AddHours(h))
            {
                if (t >= min)
                {
                    ticks.Add(t);
                }
            }

            return (ticks, "HH:mm");
        }

        if (span.TotalDays <= 120)
        {
            int d = new[] { 1, 2, 7, 14 }.FirstOrDefault(s => span.TotalDays / s <= target, 21);
            var t = min.Date;
            if (d == 7 || d == 14)
            {
                while (t.DayOfWeek != CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek)
                {
                    t = t.AddDays(-1);
                }
            }

            for (; t <= max; t = t.AddDays(d))
            {
                if (t >= min)
                {
                    ticks.Add(t);
                }
            }

            return (ticks, "MMM d");
        }

        if (span.TotalDays <= 900)
        {
            int m = new[] { 1, 2, 3, 6 }.FirstOrDefault(s => span.TotalDays / 30.4 / s <= target, 6);
            var t = new DateTime(min.Year, (min.Month - 1) / m * m + 1, 1);
            for (; t <= max; t = t.AddMonths(m))
            {
                if (t >= min)
                {
                    ticks.Add(t);
                }
            }

            return (ticks, min.Year == max.Year ? "MMM" : "MMM yyyy");
        }

        int y = Math.Max(1, (int)NiceNumber(span.TotalDays / 365.25 / target, true));
        for (var t = new DateTime(min.Year / y * y, 1, 1); t <= max; t = t.AddYears(y))
        {
            if (t >= min)
            {
                ticks.Add(t);
            }
        }

        return (ticks, "yyyy");
    }
}
