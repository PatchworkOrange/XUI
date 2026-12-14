namespace XUI.Pivot;

/// <summary>
/// How a row / column field groups its values (dates by year, quarter, month…; text by first letter).
/// </summary>
public enum PivotGroupInterval
{
    None,
    Year,
    Quarter,
    Month,
    YearMonth,
    DayOfWeek,
    Date,
    Alphabetical,
    Range
}
