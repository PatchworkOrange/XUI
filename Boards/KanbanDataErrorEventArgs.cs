namespace XUI.Boards;

/// <summary>
/// A value couldn't be written back to the bound row.
/// </summary>
public class KanbanDataErrorEventArgs(KanbanCard card, string member, Exception error) : EventArgs
{
    public KanbanCard Card { get; } = card;
    public string Member { get; } = member;
    public Exception Error { get; } = error;
}
