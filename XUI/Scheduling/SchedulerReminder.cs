namespace XUI.Scheduling;

/// <summary>
/// A reminder that has come due (or is coming due).
/// </summary>
public sealed class SchedulerReminder(AppointmentOccurrence occurrence, DateTime due)
{
    public AppointmentOccurrence Occurrence { get; } = occurrence;
    public XAppointment Appointment => Occurrence.Appointment;

    /// <summary>
    /// When the reminder fires (start minus the reminder minutes, or the end of a snooze).
    /// </summary>
    public DateTime Due { get; internal set; } = due;

    internal (XAppointment, DateTime) Key => (Occurrence.Appointment, Occurrence.OriginalStart);

    public override string ToString() => $"{Appointment.Subject} at {Occurrence.Start:g}";
}
