using System.Security.Cryptography.X509Certificates;

namespace XUI.SystemAudit;

/// <summary>
/// Kernel driver inventory via CIM Win32_SystemDriver with Authenticode
/// presence checks (detection only).
/// </summary>
public static class DriverAuditor
{
    public const string Category = "Drivers";

    public static async Task<List<ServiceInfo>> EnumerateAsync(CancellationToken ct = default)
    {
        var (_, output) = await CommandCapture.RunAsync("powershell.exe",
        [
            "-NoProfile", "-NonInteractive", "-Command",
            "Get-CimInstance Win32_SystemDriver | Select-Object Name,DisplayName,PathName,StartMode,State | ConvertTo-Csv -NoTypeInformation",
        ], timeoutSeconds: 60, ct).ConfigureAwait(false);

        var rows = CsvLineParser.Parse(output);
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
        foreach (var row in rows.Skip(1))
        {
            string Get(int index) => index >= 0 && index < row.Length ? row[index] : "";
            result.Add(new ServiceInfo(
                Get(iName), Get(iDisplay),
                Get(iPath).Length > 0 ? Get(iPath) : null,
                Get(iMode).Length > 0 ? Get(iMode) : null, null));
        }

        return result;
    }

    public static List<AuditFinding> Audit(IReadOnlyList<ServiceInfo> drivers, Action<string>? log = null)
    {
        var findings = new List<AuditFinding>();
        int unsigned = 0;

        foreach (var driver in drivers)
        {
            if (string.IsNullOrWhiteSpace(driver.PathName))
            {
                continue;
            }

            string exe = Environment.ExpandEnvironmentVariables(WritableProbe.ExtractExePath(driver.PathName));
            if (exe.Length == 0 || !File.Exists(exe))
            {
                continue;
            }

            if (!IsSigned(exe))
            {
                unsigned++;
                if (unsigned <= 25)
                {
                    findings.Add(new AuditFinding(Category, "Medium",
                        $"Unsigned kernel driver: {driver.Name}",
                        $"Driver '{driver.DisplayName}' has no valid Authenticode signature at {exe}. Unsigned drivers only load with test-signing/debug boot options, which weaken driver security policy.",
                        exe,
                        "Remove the driver or replace it with a signed vendor build; review bcdedit test-signing state."));
                }
            }
        }

        findings.Add(new AuditFinding(Category, "Info",
            $"Kernel drivers enumerated: {drivers.Count}",
            $"{unsigned} driver(s) without a valid Authenticode signature were found in the first-pass check.",
            "Win32_SystemDriver (CIM)",
            "Inventory only; review Medium findings."));
        log?.Invoke($"Drivers: {drivers.Count} enumerated, {unsigned} unsigned");
        return findings;
    }

    private static bool IsSigned(string path)
    {
        try
        {
            using var cert = X509Certificate.CreateFromSignedFile(path);
            return cert != null;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
