using System.Globalization;

namespace XUI.Scheduling;

/// <summary>
/// Columns of the task list.
/// </summary>
[Flags]
public enum GanttColumns
{
    None = 0,
    Id = 1,
    Wbs = 2,
    Name = 4,
    Duration = 8,
    Start = 16,
    Finish = 32,
    Progress = 64,
    Predecessors = 128,
    Resources = 256,
    /// <summary>
    /// Person-days of work (Duration × assigned units).
    /// </summary>
    Work = 512,
    /// <summary>
    /// The task's own calendar ("Standard" = the chart's).
    /// </summary>
    Calendar = 1024,
    /// <summary>
    /// Start of the shown baseline (<see cref="XGantt.ShownBaseline"/>).
    /// </summary>
    BaselineStart = 2048,
    BaselineFinish = 4096,
    /// <summary>
    /// Working days the start has slipped against the shown baseline.
    /// </summary>
    StartVariance = 8192,
    FinishVariance = 16384,
    Default = Wbs | Name | Duration | Start | Finish | Predecessors,
}
