namespace XUI.SystemAudit;

/// <summary>
/// Complete output of one <see cref="AuditEngine"/> run.
/// </summary>
public sealed class AuditReport
{
    public required SystemInfoSnapshot Snapshot
 { get; init; }

    public List<AuditFinding> Findings { get; } = [];

    public DateTimeOffset StartedAt
 { get; init; }

    public TimeSpan Duration
 { get; set; }

    public int CountBySeverity(string severity) =>
        Findings.Count(f => string.Equals(f.Severity, severity, StringComparison.OrdinalIgnoreCase));
}
