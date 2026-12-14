namespace XUI.Scheduling;

/// <summary>
/// One visible occurrence: a plain appointment, or one instance of a series.
/// </summary>
public sealed record AppointmentOccurrence(XAppointment Appointment, DateTime Start, DateTime End, bool IsRecurring, DateTime OriginalStart)
{
    /// <summary>
    /// All-day or 24 hours or longer (drawn as a bar); shorter ones that cross midnight are split per day.
    /// </summary>
    public bool IsLong => Appointment.AllDay || End - Start >= TimeSpan.FromDays(1);
}
