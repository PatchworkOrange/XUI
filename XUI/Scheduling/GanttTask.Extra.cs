using System.Globalization;

namespace XUI.Scheduling;

public partial class GanttTask
{
    internal sealed record Extra(
        GanttSplit[] Splits,
        DateTime?[] BaseStart,
        DateTime?[] BaseEnd,
        (GanttResource, int)[] Units,
        GanttCalendar? Calendar,
        bool EffortDriven)
    {
        public string Signature => string.Join(
            ",",
            Splits.Select(s => $"{s.After}/{s.Length}")) + ";" + string.Join(",", BaseStart.Select(d => d?.Ticks)) + ";"
            + string.Join(",", BaseEnd.Select(d => d?.Ticks)) + ";" + string.Join(
                ",",
                Units.Select(u => $"{u.Item1.GetHashCode()}={u.Item2}")) + ";" + Calendar?.GetHashCode() + ";" + EffortDriven;
    }
}
