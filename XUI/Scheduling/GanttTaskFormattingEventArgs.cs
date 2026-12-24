namespace XUI.Scheduling;

/// <summary>
/// Lets the app color a bar or change its label (e.g. from data in Tag).
/// </summary>
public class GanttTaskFormattingEventArgs(GanttTask task, Color color, string label) : EventArgs
{
    public GanttTask Task { get; } = task;
    public Color Color { get; set; } = color;
    public string Label { get; set; } = label;
}
