namespace XUI.Scheduling;

public partial class XGantt
{
    /// <summary>
    /// The whole project at one moment: outline (same task objects), field values, links and resources.
    /// </summary>
    private sealed class Memento
    {
        public required string Label;

        public required List<(GanttTask Task, GanttTask? Parent, string Name, string Notes, DateTime Start, int Duration, int Progress, int Color, bool Manual,
            DateTime? Constraint, DateTime? BaseStart, DateTime? BaseEnd, bool Expanded, GanttResource[] Resources)> Tasks;

        public required List<(GanttTask P, GanttTask S, GanttLinkType Type, int Lag)> Links;
        public required GanttResource[] Resources;
        public required List<GanttTask.Extra> Extras;
        public required (string Name, WeekDays Days, DateTime[] Holidays) ChartCalendar;
        public required string Signature;
    }
}
