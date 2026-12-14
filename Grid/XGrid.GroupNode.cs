namespace XUI.Grid;

public partial class XGrid
{
    internal sealed class GroupNode
    {
        public required XGridColumn Column;
        public object? Key;
        public int Level;
        public required string Path;
        public readonly List<int> Rows = [];
        public readonly List<GroupNode> Children = [];
        public Dictionary<XGridColumn, object?>? Summaries;
    }
}
