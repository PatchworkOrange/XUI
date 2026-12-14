namespace XUI.Forensics;

/// <summary>
/// One inventoried evidence file.
/// </summary>
public sealed record EvidenceItem(
    string Path,
    long Size,
    DateTime Created,
    DateTime Modified,
    DateTime Accessed);
