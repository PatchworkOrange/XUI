namespace XUI.Boards;

public partial class XKanban
{
    private sealed record Memento(
        string Label,
        List<(KanbanCard Card, KanbanCard Values)> Cards,
        List<(KanbanColumn Col, string Title, int Wip, bool Collapsed, int Color)> Columns,
        List<(KanbanSwimlane Lane, bool Collapsed)> Lanes,
        string Signature)
    {
        public KanbanMove[] History { get; init; } = [];
    }
}
