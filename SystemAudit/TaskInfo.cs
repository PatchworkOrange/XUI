namespace XUI.SystemAudit;

/// <summary>
/// One scheduled task as reported by schtasks /query /v.
/// </summary>
public sealed record TaskInfo(string Name, string? RunAsUser, string? TaskToRun, string? ScheduleType);
