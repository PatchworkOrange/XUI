namespace XUI.Spreadsheet;

public sealed partial class Worksheet
{
    internal sealed record SheetState(
        Dictionary<CellAddress, Cell> Cells,
        List<KeyValuePair<int, int>> Cols,
        List<KeyValuePair<int, int>> Rows,
        int FrozenRows,
        int FrozenCols,
        FeatureState Features);
}
