namespace XUI.Charts;

public enum ChartAnnotationKind
{
    /// <summary>
    /// A reference line at a value (a target, a threshold, an average).
    /// </summary>
    ValueLine,
    /// <summary>
    /// A shaded range of values (a normal range, a goal zone).
    /// </summary>
    ValueBand,
    /// <summary>
    /// A line at an argument (an event, a release date).
    /// </summary>
    ArgumentLine,
    /// <summary>
    /// A shaded range of arguments (a period: a sale, a recession, an outage).
    /// </summary>
    ArgumentBand,
    /// <summary>
    /// A callout pinned to one point (Argument, Value).
    /// </summary>
    Label,
}
