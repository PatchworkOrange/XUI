namespace XUI.Grid;

public class GridCellValueEventArgs(int rowIndex, object? row, XGridColumn column) : GridCellEventArgs(rowIndex, row, column)
{
    public object? Value
 { get; set; }
}
