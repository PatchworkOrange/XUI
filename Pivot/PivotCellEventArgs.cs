namespace XUI.Pivot;

public class PivotCellEventArgs(PivotCellInfo cell) : EventArgs
{
    public PivotCellInfo Cell { get; } = cell;

    /// <summary>
    /// Set to skip the default action (drill-down on double-click).
    /// </summary>
    public bool Handled
 { get; set; }
}
