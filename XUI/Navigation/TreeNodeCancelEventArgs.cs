using System.ComponentModel;

namespace XUI.Navigation;

public class TreeNodeCancelEventArgs(XTreeNode node) : CancelEventArgs
{
    public XTreeNode Node { get; } = node;
}
