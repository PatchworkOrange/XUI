namespace XUI.Grid;

public partial class XGrid
{
    /// <summary>
    /// A display slot: a data row, a group row, or one slot of an expanded master-detail area.
    /// </summary>
    internal readonly record struct ViewRow(int DataIndex, GroupNode? Group, int DetailSlot = -1)
    {
        public bool IsGroup => Group != null;
        public bool IsDetail => DetailSlot >= 0;
        public bool IsData => Group == null && DetailSlot < 0;
    }
}
