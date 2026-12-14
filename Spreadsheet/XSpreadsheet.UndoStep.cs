namespace XUI.Spreadsheet;

public partial class XSpreadsheet
{
    private sealed record UndoStep(
        string Label,
        Worksheet Sheet,
        CellRange? Range,
        object Before,
        object After,
        CellAddress Active,
        CellAddress SelEnd);
}
