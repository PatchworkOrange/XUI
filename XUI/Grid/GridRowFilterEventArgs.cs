namespace XUI.Grid;

public class GridRowFilterEventArgs(int rowIndex, object? row) : EventArgs
{
    public int RowIndex { get; } = rowIndex;
    public object? Row { get; } = row;

    /// <summary>
    /// Set false to hide the row.
    /// </summary>
    public bool Visible { get; set; } = true;
}
