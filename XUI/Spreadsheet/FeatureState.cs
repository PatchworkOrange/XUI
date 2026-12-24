namespace XUI.Spreadsheet;

internal sealed record FeatureState(
    HashSet<int> HiddenRows,
    HashSet<int> HiddenCols,
    HashSet<int> FilteredRows,
    List<CellRange> Merges,
    Dictionary<CellAddress, string> Notes,
    List<DataValidation> Validations,
    List<ConditionalFormat> Formats,
    CellRange? Filter,
    Dictionary<int, HashSet<string>> Filters);
