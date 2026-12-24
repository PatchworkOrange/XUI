using System.ComponentModel;

namespace XUI.Boards;

/// <summary>
/// A card is about to move (drag, keyboard or code); change the target or cancel.
/// </summary>
public class KanbanCardMovingEventArgs(KanbanCard card, string column, string swimlane, int index) : CancelEventArgs
{
    public KanbanCard Card { get; } = card;
    public string FromColumn { get; } = card.ColumnKey;
    public string FromSwimlane { get; } = card.SwimlaneKey;
    public string ToColumn { get; set; } = column;
    public string ToSwimlane { get; set; } = swimlane;

    /// <summary>
    /// Position among the target cell's cards.
    /// </summary>
    public int ToIndex { get; set; } = index;
}
