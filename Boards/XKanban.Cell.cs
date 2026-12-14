namespace XUI.Boards;

public partial class XKanban
{
    private sealed class Cell
    {
        public required KanbanColumn Column;
        public KanbanSwimlane? Lane;
        public Rectangle Bounds;        // content coordinates
        public Rectangle Add;           // "+ Add card"
        public readonly List<KanbanCard> Cards = [];
    }
}
