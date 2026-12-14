namespace XUI.SystemAudit;

/// <summary>
/// One audit observation with severity grading and remediation guidance.
/// </summary>
public sealed record AuditFinding(
    string Category,
    string Severity,
    string Title,
    string Detail,
    string Evidence,
    string Recommendation);
