namespace XUI.Grid;

public class GridCellEventArgs(int rowIndex, object? row, XGridColumn? column) : EventArgs
{
    /// <summary>
    /// Index in the data source (stable across sorting/filtering).
    /// </summary>
    public int RowIndex { get; } = rowIndex;

    /// <summary>
    /// The data item (null in virtual mode).
    /// </summary>
    public object? Row { get; } = row;

    public XGridColumn? Column { get; } = column;
}
