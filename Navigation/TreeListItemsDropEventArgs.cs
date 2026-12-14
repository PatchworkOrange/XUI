using System.ComponentModel;

namespace XUI.Navigation;

/// <summary>
/// List-view items are being dropped on a tree: <see cref="Nodes"/> are the nodes about to be added (edit or replace them), or cancel.
/// </summary>
public class TreeListItemsDropEventArgs(
    XListView? source,
    IReadOnlyList<XListItem> items,
    XTreeNode? target,
    TreeDropPosition position,
    bool copy,
    List<XTreeNode> nodes) : CancelEventArgs
{
    /// <summary>
    /// The list view the items came from.
    /// </summary>
    public XListView? Source { get; } = source;

    public IReadOnlyList<XListItem> Items { get; } = items;

    /// <summary>
    /// The node dropped on, before or after (null = the end of the root level).
    /// </summary>
    public XTreeNode? Target { get; } = target;

    public TreeDropPosition Position { get; } = position;

    /// <summary>
    /// Ctrl was held: the items stay in the list.
    /// </summary>
    public bool Copy { get; } = copy;

    /// <summary>
    /// The nodes that will be added (one per item: text, glyph, tool tip, Tag, sub-items as Values).
    /// </summary>
    public List<XTreeNode> Nodes { get; } = nodes;

    /// <summary>
    /// Set true if you handled the drop yourself (nothing is added; a Move still takes the items out of the list unless Copy).
    /// </summary>
    public bool Handled
 { get; set; }
}
