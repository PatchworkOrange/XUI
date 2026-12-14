namespace XUI.Scheduling;

public class SchedulerDroppedEventArgs(IReadOnlyList<XAppointment> appointments, IDataObject data) : EventArgs
{
    public IReadOnlyList<XAppointment> Appointments { get; } = appointments;
    public IDataObject Data { get; } = data;
}
