namespace XUI.Forensics;

/// <summary>
/// Corroborated execution evidence for one program across artifact sources.
/// </summary>
public sealed record ExecutionRecord(
    string ProgramName,
    string? Path,
    DateTimeOffset? LastRun,
    int RunCount,
    int SourceCount,
    IReadOnlyList<string> Sources);
