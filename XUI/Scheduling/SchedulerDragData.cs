using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// What other controls (or your code) drag onto an <see cref="XScheduler"/>: an appointment template whose subject,
/// label, location, resource, zone and duration are used; the drop point gives the start. Schedulers also put this on
/// the clipboard-style data object when an appointment is dragged out of them.
/// </summary>
public sealed class SchedulerDragData
{
    public SchedulerDragData(XAppointment appointment) => Appointment = appointment ?? throw new ArgumentNullException(nameof(appointment));

    /// <summary>
    /// The template: only its duration matters for timed items (all-day ones keep their day count).
    /// </summary>
    public XAppointment Appointment { get; }

    /// <summary>
    /// The scheduler the appointment is being dragged out of (null when it comes from elsewhere).
    /// </summary>
    public XScheduler? Source { get; init; }

    /// <summary>
    /// The dragged occurrence in <see cref="Source"/>.
    /// </summary>
    public AppointmentOccurrence? SourceOccurrence { get; init; }

    /// <summary>
    /// Set by a target scheduler that took the appointment, so a Move removes it from the source.
    /// </summary>
    public bool Accepted { get; internal set; }

    /// <summary>
    /// A template with a subject and a duration (e.g. for a list of unscheduled tasks).
    /// </summary>
    public static SchedulerDragData Create(string subject, TimeSpan duration, int label = 0) =>
        new(new XAppointment(
            subject,
            DateTime.Today,
            DateTime.Today + (duration <= TimeSpan.Zero ? TimeSpan.FromHours(1) : duration))
        { Label = label });

    /// <summary>
    /// A data object for DoDragDrop: this payload, plain text for other apps, and the appointment as iCalendar.
    /// </summary>
    public DataObject ToDataObject()
    {
        var d = new DataObject();
        d.SetData(typeof(SchedulerDragData), this);
        d.SetText(Appointment.Subject.Length > 0 ? Appointment.Subject : "(no subject)");
        d.SetData(XScheduler.CalendarFormat, ICalendar.Export([Appointment]));
        return d;
    }
}
