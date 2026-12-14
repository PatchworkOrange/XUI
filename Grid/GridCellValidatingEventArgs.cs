using System.ComponentModel;

namespace XUI.Grid;

public class GridCellValidatingEventArgs(int rowIndex, object? row, XGridColumn column, object? newValue, string text)
    : CancelEventArgs
{
    public int RowIndex { get; } = rowIndex;
    public object? Row { get; } = row;
    public XGridColumn Column { get; } = column;
    public object? NewValue { get; set; } = newValue;
    public string EditText { get; } = text;

    public string? ErrorText
 { get; set; }
}
