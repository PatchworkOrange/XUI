namespace XUI.Renaming;

/// <summary>
/// One file/folder queued for renaming.
/// </summary>
public sealed record RenameCandidate(string Path, bool IsDirectory);
