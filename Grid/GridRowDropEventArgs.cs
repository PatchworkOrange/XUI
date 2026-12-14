using System.ComponentModel;

namespace XUI.Grid;

public class GridRowDropEventArgs(GridRowDragData data, int targetRowIndex) : CancelEventArgs
{
    public GridRowDragData Data { get; } = data;

    /// <summary>
    /// Data-source index the rows are dropped before (RowCount = append).
    /// </summary>
    public int TargetRowIndex { get; } = targetRowIndex;

    /// <summary>
    /// Set true if you moved the data yourself.
    /// </summary>
    public bool Handled
 { get; set; }
}
