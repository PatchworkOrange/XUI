using System.Globalization;

namespace XUI.Scheduling;

/// <summary>
/// A dependency between two tasks, with a lag (or lead, when negative) in working days.
/// </summary>
public sealed class GanttDependency
{
    public GanttDependency(GanttTask predecessor, GanttTask successor, GanttLinkType type = GanttLinkType.FinishToStart, int lag = 0)
    {
        Predecessor = predecessor;
        Successor = successor;
        Type = type;
        Lag = lag;
    }

    public GanttTask Predecessor
 { get; }

    public GanttTask Successor
 { get; }

    public GanttLinkType Type
 { get; internal set; }

    public int Lag
 { get; internal set; }

    /// <summary>
    /// "FS", "SS", "FF" or "SF".
    /// </summary>
    public static string Code(GanttLinkType t) => t switch
    {
        GanttLinkType.StartToStart => "SS",
        GanttLinkType.FinishToFinish => "FF",
        GanttLinkType.StartToFinish => "SF",
        _ => "FS"
    };

    public static string Describe(GanttLinkType t) => t switch
    {
        GanttLinkType.StartToStart => "Start-to-Start",
        GanttLinkType.FinishToFinish => "Finish-to-Finish",
        GanttLinkType.StartToFinish => "Start-to-Finish",
        _ => "Finish-to-Start",
    };

    public override string ToString() => $"{Predecessor.Name} → {Successor.Name} ({Code(Type)}{(Lag != 0 ? Lag.ToString("+0;-0", CultureInfo.InvariantCulture) + "d" : "")})";
}
