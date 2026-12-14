using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// A drag or an edit is about to change a task; adjust the new values or cancel.
/// </summary>
public class GanttTaskChangingEventArgs(
    GanttTask task,
    GanttChangeKind kind,
    DateTime newStart,
    int newDuration,
    int newProgress) : CancelEventArgs
{
    public GanttTask Task { get; } = task;
    public GanttChangeKind Kind { get; } = kind;
    public DateTime NewStart { get; set; } = newStart;
    public int NewDuration { get; set; } = newDuration;
    public int NewProgress { get; set; } = newProgress;
}
