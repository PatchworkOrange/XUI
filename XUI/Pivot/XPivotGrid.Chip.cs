namespace XUI.Pivot;

public partial class XPivotGrid
{
    private sealed record Chip(PivotField Field, PivotArea Area, int Index, Rectangle Bounds, Rectangle FilterButton);
}
