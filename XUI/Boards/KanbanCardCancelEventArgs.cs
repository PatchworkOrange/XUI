using System.ComponentModel;

namespace XUI.Boards;

public class KanbanCardCancelEventArgs(KanbanCard card) : CancelEventArgs
{
    public KanbanCard Card { get; } = card;
}
