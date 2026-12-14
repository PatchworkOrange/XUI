using System.ComponentModel;

namespace XUI.Scheduling;

public class GanttTaskCancelEventArgs(GanttTask task) : CancelEventArgs
{
    public GanttTask Task { get; } = task;
}
