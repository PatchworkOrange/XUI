namespace XUI.SystemAudit;

/// <summary>
/// PATH environment writability checks (detection only).
/// </summary>
public static class PathAuditor
{
    public const string Category = "PATH & Environment";

    public static List<AuditFinding> Audit(Action<string>? log = null)
    {
        var findings = new List<AuditFinding>();
        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathEnv))
        {
            findings.Add(new AuditFinding(Category, "Info", "PATH is empty", "No PATH entries to check.", "PATH", "—"));
            return findings;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string rawEntry in pathEnv.Split(Path.PathSeparator))
        {
            string entry = rawEntry.Trim().Trim('"');
            if (entry.Length == 0)
            {
                continue;
            }

            string expanded = Environment.ExpandEnvironmentVariables(entry);
            if (!seen.Add(expanded))
            {
                continue;
            }

            if (!Directory.Exists(expanded))
            {
                continue;
            }

            if (WritableProbe.CanWriteDirectory(expanded))
            {
                findings.Add(new AuditFinding(Category, "Medium",
                    "Writable directory in PATH",
                    $"Directory '{expanded}' is in PATH and writable by the current user — planting an executable there can hijack privileged invocations.",
                    expanded,
                    "Remove write permissions for standard users from PATH directories, especially machine PATH entries."));
            }
        }

        findings.Add(new AuditFinding(Category, "Info",
            $"PATH entries checked: {seen.Count}",
            "Writable PATH entries are flagged individually above.",
            "PATH environment variable",
            "Inventory only."));
        log?.Invoke($"PATH: checked {seen.Count} directories");
        return findings;
    }
}
