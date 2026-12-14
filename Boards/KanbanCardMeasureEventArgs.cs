namespace XUI.Boards;

/// <summary>
/// Sets the height of a card you draw yourself (set Height; 0 keeps the built-in height).
/// </summary>
public class KanbanCardMeasureEventArgs(KanbanCard card, int width) : EventArgs
{
    public KanbanCard Card { get; } = card;
    public int Width { get; } = width;

    public int Height
 { get; set; }
}
