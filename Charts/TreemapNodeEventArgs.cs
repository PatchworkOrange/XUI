using System.Data;

namespace XUI.Charts;

public sealed class TreemapNodeEventArgs(TreemapNode node) : EventArgs
{
    public TreemapNode Node { get; } = node;
}
