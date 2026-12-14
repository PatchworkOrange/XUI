namespace XUI.SystemAudit;

/// <summary>
/// Baseline system/user facts collected before the checks run.
/// </summary>
public sealed record SystemInfoSnapshot(
    string OsCaption,
    string HostName,
    string UserName,
    string Domain,
    string IntegrityLevel,
    bool IsElevated,
    bool Is64BitOs,
    DateTimeOffset? BootTime,
    IReadOnlyList<string> GroupNames);
