using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// Templates are about to be dropped: the new appointments are ready (times and resource set); edit or cancel.
/// </summary>
public class SchedulerDropEventArgs(
    IDataObject data,
    IReadOnlyList<XAppointment> appointments,
    DateTime start,
    object? resourceId,
    bool allDay,
    DragDropEffects effect) : CancelEventArgs
{
    public IDataObject Data { get; } = data;

    /// <summary>
    /// The appointments that will be added (in drop order, back to back from <see cref="Start"/>).
    /// </summary>
    public IReadOnlyList<XAppointment> Appointments { get; } = appointments;

    public DateTime Start { get; } = start;
    public object? ResourceId { get; } = resourceId;
    public bool AllDay { get; } = allDay;
    public DragDropEffects Effect { get; } = effect;
}
