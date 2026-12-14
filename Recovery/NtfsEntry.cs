namespace XUI.Recovery;

/// <summary>
/// Parsed view of one NTFS MFT file record (base records only).
/// </summary>
public sealed record NtfsEntry(
    int Index,
    bool InUse,
    bool IsDirectory,
    ulong BaseRecordIndex,
    string? FileName,
    ulong ParentIndex,
    DateTime Modified,
    byte[]? ResidentData,
    List<(long Lcn, ulong Length)>? Runs,
    ulong DataSize);
