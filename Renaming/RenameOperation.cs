namespace XUI.Renaming;

/// <summary>
/// Record of one applied rename/move/copy (for undo and logging).
/// </summary>
public sealed record RenameOperation(string SourcePath, string DestinationPath, bool IsDirectory, RenameAction Action);
