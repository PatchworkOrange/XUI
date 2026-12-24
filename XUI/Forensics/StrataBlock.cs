namespace XUI.Forensics;

/// <summary>
/// One block in a binary stratigraphy scan.
/// </summary>
public sealed record StrataBlock(
    long Offset,
    int Size,
    double Entropy,
    double PrintableRatio,
    string? Signature);
