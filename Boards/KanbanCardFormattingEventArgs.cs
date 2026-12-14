namespace XUI.Boards;

/// <summary>
/// Lets the app recolor a card's stripe or add a badge.
/// </summary>
public class KanbanCardFormattingEventArgs(KanbanCard card, Color stripe) : EventArgs
{
    public KanbanCard Card { get; } = card;
    public Color Stripe { get; set; } = stripe;

    /// <summary>
    /// Short text drawn as a badge at the top right ("Blocked", "v2.1"…).
    /// </summary>
    public string Badge { get; set; } = string.Empty;

    public Color BadgeColor { get; set; } = Color.Empty;
}
