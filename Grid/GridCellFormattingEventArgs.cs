namespace XUI.Grid;

public class GridCellFormattingEventArgs(int rowIndex, object? row, XGridColumn column, object? value, string text)
    : GridCellEventArgs(rowIndex, row, column)
{
    public object? Value { get; } = value;
    public string Text { get; set; } = text;

    public Color BackColor
 { get; set; }

    public Color ForeColor
 { get; set; }

    public Font? Font
 { get; set; }
}
