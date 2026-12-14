namespace XUI.Grid;

/// <summary>
/// What is under a point in the grid.
/// </summary>
public readonly record struct GridHitInfo(HitArea Area, int ViewRow, int RowIndex, XGridColumn? Column)
{
    internal XGridColumn? Header => Area is HitArea.Header or HitArea.HeaderResize or HitArea.HeaderFilterButton ? Column : null;
    internal XGridColumn? Chip => Area is HitArea.GroupChip or HitArea.GroupChipClose ? Column : null;
    internal XGridColumn? ChipClose => Area == HitArea.GroupChipClose ? Column : null;
    internal XGridColumn? FilterColumn => Area == HitArea.FilterRow ? Column : null;
}
