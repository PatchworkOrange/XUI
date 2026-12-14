using System.ComponentModel;

namespace XUI.Navigation;

public class TreeNodeDropEventArgs(XTreeNode node, XTreeNode target, TreeDropPosition position) : CancelEventArgs
{
    public XTreeNode Node { get; } = node;
    public XTreeNode Target { get; } = target;
    public TreeDropPosition Position { get; } = position;
}
