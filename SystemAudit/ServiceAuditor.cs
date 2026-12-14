namespace XUI.SystemAudit;

/// <summary>
/// Service misconfiguration checks (detection only): LocalSystem services whose
/// binary or its directory is writable by the current user, and unquoted
/// service paths containing spaces (with writable prefix directories).
/// </summary>
public static class ServiceAuditor
{
    public const string Category = "Services";

    public static async Task<List<ServiceInfo>> EnumerateAsync(CancellationToken ct = default)
    {
        var (_, output) = await CommandCapture.RunAsync("powershell.exe",
        [
            "-NoProfile", "-NonInteractive", "-Command",
            "Get-CimInstance Win32_Service | Select-Object Name,DisplayName,PathName,StartMode,StartName | ConvertTo-Csv -NoTypeInformation",
        ], timeoutSeconds: 60, ct).ConfigureAwait(false);
        return ParseCsv(output);
    }

    internal static List<ServiceInfo> ParseCsv(string csv)
    {
        var rows = CsvLineParser.Parse(csv);
        var result = new List<ServiceInfo>();
        if (rows.Count < 2)
        {
            return result;
        }

        var header = rows[0];
        int Col(string name) => Array.FindIndex(header, h => string.Equals(h, name, StringComparison.OrdinalIgnoreCase));
        int iName = Col("Name");
        int iDisplay = Col("DisplayName");
        int iPath = Col("PathName");
        int iMode = Col("StartMode");
        int iStart = Col("StartName");
        foreach (var row in rows.Skip(1))
        {
            string Get(int index) => index >= 0 && index < row.Length ? row[index] : "";
            result.Add(new ServiceInfo(
                Get(iName), Get(iDisplay),
                Get(iPath).Length > 0 ? Get(iPath) : null,
                Get(iMode).Length > 0 ? Get(iMode) : null,
                Get(iStart).Length > 0 ? Get(iStart) : null));
        }

        return result;
    }

    public static List<AuditFinding> Audit(IReadOnlyList<ServiceInfo> services, Action<string>? log = null)
    {
        var findings = new List<AuditFinding>();
        int systemServices = 0;

        foreach (var service in services)
        {
            bool runsAsSystem = service.StartName != null
                && service.StartName.Contains("LocalSystem", StringComparison.OrdinalIgnoreCase);
            if (!runsAsSystem || string.IsNullOrWhiteSpace(service.PathName))
            {
                continue;
            }

            systemServices++;

            string exePath = WritableProbe.ExtractExePath(service.PathName);
            if (exePath.Length == 0)
            {
                continue;
            }

            string expanded = Environment.ExpandEnvironmentVariables(exePath);

            if (File.Exists(expanded) && WritableProbe.CanWriteFile(expanded))
            {
                findings.Add(new AuditFinding(Category, "High",
                    $"Writable service binary: {service.Name}",
                    $"The LocalSystem service '{service.DisplayName}' binary can be written by the current user — replacing it would yield SYSTEM code execution.",
                    expanded,
                    "Restrict write permissions on the service binary to Administrators/SYSTEM only."));
            }

            string? dir = Path.GetDirectoryName(expanded);
            if (dir != null && Directory.Exists(dir) && WritableProbe.CanWriteDirectory(dir))
            {
                findings.Add(new AuditFinding(Category, "High",
                    $"Writable service directory: {service.Name}",
                    $"The directory containing the LocalSystem service '{service.DisplayName}' binary is writable by the current user.",
                    dir,
                    "Remove write permissions for standard users on the service directory."));
            }

            if (WritableProbe.IsUnquotedWithSpaces(service.PathName))
            {
                string? writablePrefix = FirstWritablePrefix(expanded);
                if (writablePrefix != null)
                {
                    findings.Add(new AuditFinding(Category, "High",
                        $"Unquoted service path with writable prefix: {service.Name}",
                        $"Service '{service.DisplayName}' has an unquoted path containing spaces, and '{writablePrefix}' is writable — a planted executable there would run as LocalSystem.",
                        service.PathName,
                        "Quote the service binary path in the registry (ImagePath) and remove user write access to the prefix folders."));
                }
                else
                {
                    findings.Add(new AuditFinding(Category, "Medium",
                        $"Unquoted service path: {service.Name}",
                        $"Service '{service.DisplayName}' has an unquoted path containing spaces. Windows may try intermediate paths first.",
                        service.PathName,
                        "Quote the service binary path in the registry (ImagePath)."));
                }
            }
        }

        findings.Add(new AuditFinding(Category, "Info",
            $"Services enumerated: {services.Count}",
            $"{systemServices} service(s) run as LocalSystem and were checked for writable binaries/directories and unquoted paths.",
            "Win32_Service (CIM)",
            "Review Medium/High findings above; Info rows are inventory."));
        log?.Invoke($"Services: checked {systemServices} LocalSystem services");
        return findings;
    }

    private static string? FirstWritablePrefix(string exePath)
    {
        // Candidate prefixes Windows would try for an unquoted path with spaces:
        // every directory boundary before the final component.
        string? dir = Path.GetDirectoryName(exePath);
        while (!string.IsNullOrEmpty(dir))
        {
            if (Directory.Exists(dir) && WritableProbe.CanWriteDirectory(dir))
            {
                return dir;
            }

            dir = Path.GetDirectoryName(dir);
        }

        return null;
    }
}
