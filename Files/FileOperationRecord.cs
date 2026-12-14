namespace XUI.Files;

/// <summary>
/// Undo record for a completed copy/move: source paths, the actual destination
/// paths created, and any directories created along the way.
/// </summary>
public sealed record FileOperationRecord(
    FileOperationKind Kind,
    IReadOnlyList<string> Sources,
    IReadOnlyList<string> Destinations,
    string DestinationFolder,
    IReadOnlyList<string>? CreatedDirectories = null);
