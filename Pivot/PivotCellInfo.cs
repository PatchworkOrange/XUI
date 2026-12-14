namespace XUI.Pivot;

/// <summary>
/// Everything about one data cell (or a header cell, with DataField null).
/// </summary>
public sealed class PivotCellInfo
{
    internal PivotCellInfo(PivotResult r, PivotLine row, PivotLine col, int dataIndex)
    {
        Result = r;
        RowLine = row;
        ColumnLine = col;
        DataIndex = dataIndex;
        DataField = dataIndex >= 0 && dataIndex < r.DataFields.Count ? r.DataFields[dataIndex] : null;
        Value = DataField != null ? r.GetValue(row.Node, col.Node, dataIndex) : null;
        ShownValue = DataField != null ? r.Shown(row.Node, col.Node, dataIndex) : null;
        Text = DataField?.FormatData(ShownValue) ?? "";
    }

    public PivotResult Result
 { get; }

    public PivotLine RowLine
 { get; }

    public PivotLine ColumnLine
 { get; }

    public PivotField? DataField
 { get; }

    public int DataIndex
 { get; }

    /// <summary>
    /// The summary before ShowAs.
    /// </summary>
    public double? Value
 { get; }

    /// <summary>
    /// The value after ShowAs (what the cell shows).
    /// </summary>
    public double? ShownValue
 { get; }

    public string Text
 { get; }

    public object?[] RowValues => RowLine.Node.Values;
    public object?[] ColumnValues => ColumnLine.Node.Values;
    public bool IsTotal => RowLine.IsTotal || ColumnLine.IsTotal;
    public bool IsGrandTotal => RowLine.IsGrandTotal || ColumnLine.IsGrandTotal;

    /// <summary>
    /// The source rows behind the cell.
    /// </summary>
    public List<object> GetRows() => Result.GetRows(RowLine.Node, ColumnLine.Node);
}
