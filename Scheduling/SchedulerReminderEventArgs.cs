using System.ComponentModel;

namespace XUI.Scheduling;

public class SchedulerReminderEventArgs(IReadOnlyList<SchedulerReminder> reminders) : HandledEventArgs
{
    /// <summary>
    /// The reminders that just came due.
    /// </summary>
    public IReadOnlyList<SchedulerReminder> Reminders { get; } = reminders;
}
