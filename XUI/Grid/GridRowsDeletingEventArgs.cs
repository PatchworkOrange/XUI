using System.ComponentModel;

namespace XUI.Grid;

public class GridRowsDeletingEventArgs(IReadOnlyList<int> rows) : CancelEventArgs
{
    public IReadOnlyList<int> RowIndexes { get; } = rows;
}
