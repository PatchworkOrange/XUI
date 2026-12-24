using System.ComponentModel;

namespace XUI.Navigation;

public class TreeLabelEditEventArgs(XTreeNode node, string label) : CancelEventArgs
{
    public XTreeNode Node { get; } = node;
    public string Label { get; set; } = label;
}
