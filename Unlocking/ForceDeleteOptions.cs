using XUI.Shredding;

namespace XUI.Unlocking;

/// <summary>
/// Strategy options for a force-delete attempt.
/// </summary>
public sealed class ForceDeleteOptions
{
    /// <summary>
    /// Terminate locking processes (Restart Manager report) before deleting.
    /// </summary>
    public bool TerminateLockers
 { get; init; }

    /// <summary>
    /// Securely overwrite the file contents (XUI shredding) before deleting.
    /// </summary>
    public bool ShredBeforeDelete
 { get; init; }

    /// <summary>
    /// Overwrite plan used when <see cref="ShredBeforeDelete"/> is set.
    /// </summary>
    public ShredOptions? Shred
 { get; init; }

    /// <summary>
    /// Fall back to scheduling deletion at next reboot (MoveFileEx DELAY_UNTIL_REBOOT).
    /// </summary>
    public bool ScheduleRebootDelete { get; init; } = true;
}
