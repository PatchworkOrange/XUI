namespace XUI.Boards;

public partial class XKanban
{
    private readonly record struct Hit(
        HitKind Kind,
        KanbanCard? Card = null,
        Cell? Cell = null,
        KanbanColumn? Column = null,
        KanbanSwimlane? Lane = null);
}
