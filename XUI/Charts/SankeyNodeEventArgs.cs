using System.Data;

namespace XUI.Charts;

public sealed class SankeyNodeEventArgs(string node) : EventArgs
{
    public string Node { get; } = node;
}
