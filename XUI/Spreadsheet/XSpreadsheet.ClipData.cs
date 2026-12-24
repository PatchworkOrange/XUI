namespace XUI.Spreadsheet;

public partial class XSpreadsheet
{
    private sealed record ClipData(Worksheet Sheet, CellRange Range, Dictionary<CellAddress, Cell> Cells, bool Cut, string Text);
}
