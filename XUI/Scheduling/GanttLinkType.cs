namespace XUI.Scheduling;

/// <summary>
/// How a successor depends on its predecessor (Finish-to-Start is the usual one).
/// </summary>
public enum GanttLinkType
{
    FinishToStart,
    StartToStart,
    FinishToFinish,
    StartToFinish
}
