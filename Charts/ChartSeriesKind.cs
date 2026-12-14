namespace XUI.Charts;

public enum ChartSeriesKind
{
    Line,
    Spline,
    Area,
    StackedArea,
    Column,
    StackedColumn,
    Bar,
    StackedBar,
    Scatter,
    /// <summary>
    /// Part-to-whole ring (at most MaxSegments parts; the rest fold into "Other").
    /// </summary>
    Doughnut,
    /// <summary>
    /// Part-to-whole as one tall bar split into labeled blocks (better than a doughnut for close values).
    /// </summary>
    SegmentedBar,
    /// <summary>
    /// Financial: open-high-low-close candles (hollow = rising, filled = falling).
    /// </summary>
    Candlestick,
    /// <summary>
    /// Financial: open-high-low-close bars (a tick left for the open, right for the close).
    /// </summary>
    Ohlc,
}
