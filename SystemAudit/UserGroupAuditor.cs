namespace XUI.SystemAudit;

/// <summary>
/// Local group/privilege context checks (detection only).
/// </summary>
public static class UserGroupAuditor
{
    public const string Category = "Users & Groups";

    /// <summary>
    /// Parses the member list section of `net localgroup administrators` output.
    /// </summary>
    public static List<string> ParseAdminMembers(string output)
    {
        var result = new List<string>();
        bool inList = false;
        foreach (string rawLine in output.Replace("\r\n", "\n").Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.StartsWith("---", StringComparison.Ordinal))
            {
                inList = true;
                continue;
            }

            if (!inList)
            {
                continue;
            }

            if (line.StartsWith("The command completed", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            if (line.Length > 0)
            {
                result.Add(line);
            }
        }

        return result;
    }

    public static async Task<List<AuditFinding>> AuditAsync(CancellationToken ct = default)
    {
        var findings = new List<AuditFinding>();
        var snapshot = SystemInfoCollector.Collect();

        bool isAdminGroup = snapshot.GroupNames.Any(g =>
            g.EndsWith(@"Administrators", StringComparison.OrdinalIgnoreCase)
            || g.Contains("S-1-5-32-544", StringComparison.Ordinal));
        if (isAdminGroup)
        {
            findings.Add(new AuditFinding(Category, "Info",
                "Current user is in Administrators",
                "This session already has a full administrator token context; privilege-escalation findings are less relevant for standard-user hardening reviews.",
                string.Join(", ", snapshot.GroupNames.Take(8)),
                "Use a standard-user account when auditing escalation paths."));
        }

        try
        {
            var (_, output) = await CommandCapture.RunAsync("net.exe",
                ["localgroup", "administrators"], timeoutSeconds: 20, ct).ConfigureAwait(false);
            var members = ParseAdminMembers(output);
            if (members.Count > 0)
            {
                findings.Add(new AuditFinding(Category, "Info",
                    $"Local Administrators members: {members.Count}",
                    string.Join(", ", members.Take(12)) + (members.Count > 12 ? "…" : ""),
                    "net localgroup administrators",
                    "Inventory only — review membership for least-privilege compliance."));
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
        }

        try
        {
            var (_, guestOutput) = await CommandCapture.RunAsync("net.exe",
                ["user", "guest"], timeoutSeconds: 20, ct).ConfigureAwait(false);
            if (guestOutput.Contains("Account active", StringComparison.OrdinalIgnoreCase)
                && guestOutput.Contains("Yes", StringComparison.OrdinalIgnoreCase))
            {
                findings.Add(new AuditFinding(Category, "Low",
                    "Guest account is enabled",
                    "`net user guest` reports the built-in Guest account as active.",
                    "net user guest",
                    "Disable the Guest account unless explicitly required."));
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
        }

        return findings;
    }
}
