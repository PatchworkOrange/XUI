namespace XUI.Spreadsheet;

public class CellEventArgs(Worksheet sheet, CellAddress cell) : EventArgs
{
    public Worksheet Sheet { get; } = sheet;

    public CellAddress Cell { get; } = cell;
}
