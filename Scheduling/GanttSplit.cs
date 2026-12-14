namespace XUI.Scheduling;

/// <summary>
/// An interruption of a split task: after <see cref="After"/> working days of work the task pauses for
/// <see cref="Length"/> working days, then resumes.
/// </summary>
public readonly record struct GanttSplit(int After, int Length);
