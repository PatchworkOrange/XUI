namespace XUI.Scheduling;

public class AppointmentEventArgs(XAppointment appointment, AppointmentOccurrence? occurrence) : EventArgs
{
    public XAppointment Appointment { get; } = appointment;

    /// <summary>
    /// The clicked occurrence (its Start / End are this instance's times for a series).
    /// </summary>
    public AppointmentOccurrence? Occurrence { get; } = occurrence;
}
