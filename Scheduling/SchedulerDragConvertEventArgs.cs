namespace XUI.Scheduling;

/// <summary>
/// Data entered the scheduler: inspect <see cref="Data"/> and fill / edit <see cref="Appointments"/> (the templates to drop).
/// </summary>
public class SchedulerDragConvertEventArgs(IDataObject data, List<XAppointment> appointments) : EventArgs
{
    public IDataObject Data { get; } = data;

    /// <summary>
    /// Templates the built-in conversion made (subject, duration…); add your own, or clear to refuse the drop.
    /// </summary>
    public List<XAppointment> Appointments { get; } = appointments;
}
