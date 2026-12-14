namespace XUI.Unlocking;

/// <summary>
/// How a force-delete attempt concluded.
/// </summary>
public enum ForceDeleteOutcome
{
    /// <summary>
    /// File/folder deleted (possibly after unlocking).
    /// </summary>
    Deleted,

    /// <summary>
    /// Could not delete now; scheduled for deletion at next reboot.
    /// </summary>
    ScheduledForReboot,

    /// <summary>
    /// Deletion failed (see Error).
    /// </summary>
    Failed,
}
