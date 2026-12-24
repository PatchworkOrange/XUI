namespace XUI.Navigation;

public class TreeNodeEventArgs(XTreeNode node) : EventArgs
{
    public XTreeNode Node { get; } = node;
}
