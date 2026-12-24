namespace XUI.Grid;

public class GridDetailEventArgs(int rowIndex, object? row, XGrid detailGrid) : EventArgs
{
    public int RowIndex { get; } = rowIndex;
    public object? Row { get; } = row;

    /// <summary>
    /// The child grid; customize columns/options here.
    /// </summary>
    public XGrid DetailGrid { get; } = detailGrid;
}
