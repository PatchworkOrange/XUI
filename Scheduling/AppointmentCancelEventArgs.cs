using System.ComponentModel;

namespace XUI.Scheduling;

public class AppointmentCancelEventArgs(XAppointment appointment, AppointmentOccurrence? occurrence) : CancelEventArgs
{
    public XAppointment Appointment { get; } = appointment;
    public AppointmentOccurrence? Occurrence { get; } = occurrence;
}
