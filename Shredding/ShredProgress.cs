namespace XUI.Shredding;

/// <summary>
/// Progress snapshot emitted while shredding (file- and pass-level).
/// </summary>
public sealed record ShredProgress(
    string CurrentPath,
    int Pass,
    int PassCount,
    long BytesInPass,
    long FileSize,
    int FilesCompleted,
    int FilesTotal);
