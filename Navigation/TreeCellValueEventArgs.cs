using System.ComponentModel;

namespace XUI.Navigation;

/// <summary>
/// A tree-list cell is about to change; set Cancel (and ErrorText) to reject the value.
/// </summary>
public class TreeCellValueEventArgs(XTreeNode node, XListColumn column, object? oldValue, object? newValue) : CancelEventArgs
{
    public XTreeNode Node { get; } = node;
    public XListColumn Column { get; } = column;
    public object? OldValue { get; } = oldValue;

    /// <summary>
    /// The value about to be written; handlers may replace it (e.g. to normalize).
    /// </summary>
    public object? NewValue { get; set; } = newValue;

    /// <summary>
    /// Shown under the cell when the edit is rejected.
    /// </summary>
    public string? ErrorText
 { get; set; }
}
