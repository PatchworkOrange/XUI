namespace XUI.Scheduling;

/// <summary>
/// How an appointment shows the owner's time (the stripe pattern at its left edge).
/// </summary>
public enum AppointmentStatus
{
    Busy,
    Free,
    Tentative,
    OutOfOffice,
    WorkingElsewhere
}
