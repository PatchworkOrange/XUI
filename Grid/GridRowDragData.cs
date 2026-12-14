namespace XUI.Grid;

/// <summary>
/// Payload of a row drag (also carries tab-separated text for other apps).
/// </summary>
public sealed class GridRowDragData(XGrid source, IReadOnlyList<int> rows, IReadOnlyList<object?> items)
{
    public XGrid Source { get; } = source;
    public IReadOnlyList<int> RowIndexes { get; } = rows;
    public IReadOnlyList<object?> Items { get; } = items;
}
