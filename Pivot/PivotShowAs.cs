namespace XUI.Pivot;

/// <summary>
/// Shows a data field's value as itself or relative to others.
/// </summary>
public enum PivotShowAs
{
    Value,
    PercentOfGrandTotal,
    PercentOfRowTotal,
    PercentOfColumnTotal,
    RunningTotal,
    DifferenceFromPrevious,
    PercentDifferenceFromPrevious,
    Rank
}
