namespace XUI.Grid;

public partial class XGrid
{
    private sealed class DragState
    {
        public required XGridColumn Column;
        public Point Start;
        public Point Current;
        public bool Active;
        public bool OverGroupPanel;
        public int DropIndex = -1;
    }
}
