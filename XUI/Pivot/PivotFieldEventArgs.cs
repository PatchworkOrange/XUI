namespace XUI.Pivot;

public class PivotFieldEventArgs(PivotField field) : EventArgs
{
    public PivotField Field { get; } = field;
}
