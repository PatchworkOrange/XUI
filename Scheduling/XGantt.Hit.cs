namespace XUI.Scheduling;

public partial class XGantt
{
    private readonly record struct Hit(
        HitKind Kind,
        int Row = -1,
        GanttTask? Task = null,
        GanttColumns Column = GanttColumns.None,
        GanttDependency? Link = null,
        int Part = -1);
}
