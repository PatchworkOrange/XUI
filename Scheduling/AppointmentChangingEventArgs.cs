using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// A drag is about to move, resize or copy an appointment; adjust the new values or cancel.
/// </summary>
public class AppointmentChangingEventArgs(
    XAppointment appointment,
    AppointmentOccurrence occurrence,
    AppointmentChangeKind kind,
    DateTime newStart,
    DateTime newEnd,
    object? newResourceId) : CancelEventArgs
{
    public XAppointment Appointment { get; } = appointment;
    public AppointmentOccurrence Occurrence { get; } = occurrence;
    public AppointmentChangeKind Kind { get; } = kind;
    public DateTime NewStart { get; set; } = newStart;
    public DateTime NewEnd { get; set; } = newEnd;
    public object? NewResourceId { get; set; } = newResourceId;
}
