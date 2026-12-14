using System.ComponentModel;

namespace XUI.Boards;

/// <summary>
/// Owner-draw a card: draw into <see cref="Bounds"/> and set Handled.
/// </summary>
public class KanbanCardPaintEventArgs(Graphics graphics, KanbanCard card, Rectangle bounds, bool selected) : HandledEventArgs
{
    public Graphics Graphics { get; } = graphics;
    public KanbanCard Card { get; } = card;
    public Rectangle Bounds { get; } = bounds;
    public bool Selected { get; } = selected;
}
