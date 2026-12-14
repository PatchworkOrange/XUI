namespace XUI.Boards;

public class KanbanCardEventArgs(KanbanCard card) : EventArgs
{
    public KanbanCard Card { get; } = card;
}
