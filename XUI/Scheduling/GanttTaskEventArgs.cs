namespace XUI.Scheduling;

public class GanttTaskEventArgs(GanttTask task) : EventArgs
{
    public GanttTask Task { get; } = task;
}
