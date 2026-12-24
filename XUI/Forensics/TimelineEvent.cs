namespace XUI.Forensics;

/// <summary>
/// One timestamped event on the unified forensic timeline.
/// </summary>
public sealed record TimelineEvent(
    DateTimeOffset Time,
    string Source,
    string Description,
    string? Path);
