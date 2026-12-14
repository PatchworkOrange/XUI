namespace XUI.Pivot;

/// <summary>
/// One line of the row (or column) axis: a value, or the total of an expanded value / the grand total.
/// </summary>
public readonly record struct PivotLine(PivotNode Node, bool IsTotal)
{
    public bool IsGrandTotal => Node.IsRoot;
}
