namespace XUI.Forensics;

/// <summary>
/// One printable string carved from raw bytes.
/// </summary>
public sealed record ExtractedString(long Offset, string Encoding, string Text);
