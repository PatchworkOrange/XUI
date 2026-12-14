namespace XUI.Renaming;

/// <summary>
/// Outcome of applying a rename plan.
/// </summary>
public sealed record RenameApplyResult(List<RenameOperation> Applied, List<string> Errors);
