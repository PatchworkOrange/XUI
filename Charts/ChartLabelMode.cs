namespace XUI.Charts;

public enum ChartLabelMode
{
    /// <summary>
    /// Lines: the last value; columns/bars: values when few enough to fit; parts: shares.
    /// </summary>
    Auto,
    None,
    /// <summary>
    /// The last point only.
    /// </summary>
    Last,
    /// <summary>
    /// The highest and lowest points.
    /// </summary>
    Extremes,
}
