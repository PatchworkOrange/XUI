using System.Data;

namespace XUI.Charts;

/// <summary>
/// What the pointer (or keyboard) is on. Series is null for a crosshair over an argument.
/// </summary>
public sealed class ChartHoverEventArgs(XChartSeries? series, object argument, double value) : EventArgs
{
    public XChartSeries? Series { get; } = series;
    public object Argument { get; } = argument;
    public double Value { get; } = value;
}
