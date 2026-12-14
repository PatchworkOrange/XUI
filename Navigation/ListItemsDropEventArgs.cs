using System.ComponentModel;

namespace XUI.Navigation;

public class ListItemsDropEventArgs(
    XListView? source,
    IReadOnlyList<XListItem> items,
    XListItem? target,
    int insertIndex,
    string? group,
    bool copy) : CancelEventArgs
{
    /// <summary>
    /// The list view the items came from (this one for a reorder).
    /// </summary>
    public XListView? Source { get; } = source;

    public IReadOnlyList<XListItem> Items { get; } = items;

    /// <summary>
    /// The item dropped onto (AllowDropOnItems), else null.
    /// </summary>
    public XListItem? TargetItem { get; } = target;

    /// <summary>
    /// Insert position in display order when not dropped onto an item.
    /// </summary>
    public int InsertIndex { get; } = insertIndex;

    /// <summary>
    /// The group the drop lands in (ShowGroups).
    /// </summary>
    public string? Group { get; } = group;

    /// <summary>
    /// Ctrl was held: copy instead of move.
    /// </summary>
    public bool Copy { get; } = copy;

    /// <summary>
    /// Tree nodes the items were made from (a drag from an <see cref="XTreeView"/>); a Move takes them out of their tree.
    /// </summary>
    public IReadOnlyList<XTreeNode> SourceNodes { get; init; } = [];
}
