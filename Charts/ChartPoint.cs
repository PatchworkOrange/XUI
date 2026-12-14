using System.Globalization;

namespace XUI.Charts;

/// <summary>
/// One data point: an argument (category text, number or date) and a value. Financial points also carry Open, High
/// and Low (the value is the close); use <see cref="Ohlc"/>.
/// </summary>
public readonly record struct ChartPoint(object Argument, double Value)
{
    public double Open { get; init; } = double.NaN;
    public double High { get; init; } = double.NaN;
    public double Low { get; init; } = double.NaN;

    /// <summary>
    /// The value, as the close of a financial point.
    /// </summary>
    public double Close => Value;

    public bool IsFinancial => !double.IsNaN(Open) && !double.IsNaN(High) && !double.IsNaN(Low);
    public bool IsRising => Value >= Open;

    public static ChartPoint Ohlc(object argument, double open, double high, double low, double close) =>
        new(argument, close)
        {
            Open = open,
            High = Math.Max(high, Math.Max(open, close)),
            Low = Math.Min(low, Math.Min(open, close))
        };

    public override string ToString() => IsFinancial
        ? $"{Argument}={Open.ToString(CultureInfo.InvariantCulture)}/{High.ToString(CultureInfo.InvariantCulture)}/{Low.ToString(CultureInfo.InvariantCulture)}/{Value.ToString(CultureInfo.InvariantCulture)}"
        : $"{Argument}={Value.ToString(CultureInfo.InvariantCulture)}";
}
