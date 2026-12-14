using System.Collections;
using System.Data;

namespace XUI.Charts;

/// <summary>
/// The five-number summary of a group of samples (Tukey whiskers: furthest samples within 1.5 × IQR).
/// </summary>
public sealed class BoxStats
{
    public required string Name
 { get; init; }

    public required double[] Samples
 { get; init; }

    public double Min
 { get; init; }

    public double Q1
 { get; init; }

    public double Median
 { get; init; }

    public double Q3
 { get; init; }

    public double Max
 { get; init; }

    public double Mean
 { get; init; }

    /// <summary>
    /// Lower whisker: the smallest sample at or above Q1 − 1.5 × IQR.
    /// </summary>
    public double LowerWhisker
 { get; init; }

    /// <summary>
    /// Upper whisker: the largest sample at or below Q3 + 1.5 × IQR.
    /// </summary>
    public double UpperWhisker
 { get; init; }

    public double[] Outliers { get; init; } = [];
    public double Iqr => Q3 - Q1;
    public int Count => Samples.Length;

    /// <summary>
    /// Quartiles by linear interpolation between order statistics (Excel's QUARTILE.INC / type 7).
    /// </summary>
    public static double Quantile(double[] sorted, double p)
    {
        if (sorted.Length == 0)
        {
            return double.NaN;
        }

        double h = (sorted.Length - 1) * p;
        int lo = (int)Math.Floor(h);
        int hi = Math.Min(lo + 1, sorted.Length - 1);
        return sorted[lo] + (h - lo) * (sorted[hi] - sorted[lo]);
    }

    public static BoxStats From(string name, IEnumerable<double> samples)
    {
        var s = samples.Where(v => !double.IsNaN(v) && !double.IsInfinity(v)).OrderBy(v => v).ToArray();
        if (s.Length == 0)
        {
            return new BoxStats
            {
                Name = name,
                Samples = s,
                Min = double.NaN,
                Q1 = double.NaN,
                Median = double.NaN,
                Q3 = double.NaN,
                Max = double.NaN,
                Mean = double.NaN,
                LowerWhisker = double.NaN,
                UpperWhisker = double.NaN
            };
        }

        double q1 = Quantile(s, 0.25);
        double q3 = Quantile(s, 0.75);
        double iqr = q3 - q1;
        double lo = q1 - 1.5 * iqr;
        double hi = q3 + 1.5 * iqr;
        return new BoxStats
        {
            Name = name,
            Samples = s,
            Min = s[0],
            Max = s[^1],
            Q1 = q1,
            Q3 = q3,
            Median = Quantile(s, 0.5),
            Mean = s.Average(),
            LowerWhisker = s.First(v => v >= lo),
            UpperWhisker = s.Last(v => v <= hi),
            Outliers = [.. s.Where(v => v < lo || v > hi)],
        };
    }
}
