namespace XUI.Forensics;

/// <summary>
/// One timestamp-consistency verdict for a PE file.
/// </summary>
public sealed record TimestampVerdict(string Severity, string Title, string Detail);
