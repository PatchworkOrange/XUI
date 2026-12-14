namespace XUI.Boards;

/// <summary>
/// One card move between columns or swimlanes.
/// </summary>
public sealed record KanbanMove(
    KanbanCard Card,
    string FromColumn,
    string ToColumn,
    string FromSwimlane,
    string ToSwimlane,
    DateTime Time,
    string User)
{
    public bool ChangedColumn => FromColumn != ToColumn;
}
