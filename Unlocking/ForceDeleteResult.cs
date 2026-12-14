namespace XUI.Unlocking;

/// <summary>
/// Outcome of one force-delete attempt.
/// </summary>
public sealed record ForceDeleteResult(
    ForceDeleteOutcome Outcome,
    int LockersFound,
    int LockersTerminated,
    string? Error);
