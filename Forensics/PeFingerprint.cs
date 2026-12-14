namespace XUI.Forensics;

/// <summary>
/// Similarity feature sets extracted from one PE for genealogy clustering.
/// </summary>
public sealed record PeFingerprint(
    string Path,
    string Imphash,
    IReadOnlySet<string> Imports,
    IReadOnlySet<string> Sections,
    IReadOnlySet<string> RichProducts,
    IReadOnlySet<string> Strings);
