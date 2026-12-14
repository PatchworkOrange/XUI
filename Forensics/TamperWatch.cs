using Microsoft.Win32;
using XUI.SystemAudit;

namespace XUI.Forensics;

/// <summary>
/// Anti-forensic tamper heuristics (detection only): disabled prefetch,
/// missing PowerShell script-block/process-creation logging, tiny USN journal,
/// and evidence of cleared event logs (Event ID 104).
/// </summary>
public static class TamperWatch
{
    public const string Category = "Tamper Indicators";

    public static async Task<List<AuditFinding>> AuditAsync(
        Action<string>? log = null,
        CancellationToken ct = default)
    {
        var findings = new List<AuditFinding>();

        // Prefetching disabled (engine-level anti-forensics).
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters");
            int enablePrefetch = Convert.ToInt32(key?.GetValue("EnablePrefetch") ?? 1);
            if (enablePrefetch == 0)
            {
                findings.Add(new AuditFinding(Category, "Medium",
                    "Prefetching is disabled",
                    "EnablePrefetch=0 suppresses .pf execution artifacts, blinding run-history analysis.",
                    "HKLM\\SYSTEM\\...\\PrefetchParameters\\EnablePrefetch=0",
                    "Set EnablePrefetch to 1 (or 3) unless a measured performance case exists."));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }

        // PowerShell script block logging off.
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Policies\Microsoft\Windows\PowerShell\ScriptBlockLogging");
            int enabled = Convert.ToInt32(key?.GetValue("EnableScriptBlockLogging") ?? 0);
            if (enabled != 1)
            {
                findings.Add(new AuditFinding(Category, "Low",
                    "PowerShell script block logging off",
                    "ScriptBlockLogging is not enabled — PowerShell code execution leaves no central log.",
                    "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\PowerShell\\ScriptBlockLogging",
                    "Enable script block logging via GPO for forensic visibility."));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }

        // Process creation command-line logging off.
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System\Audit");
            int enabled = Convert.ToInt32(key?.GetValue("ProcessCreationIncludeCmdLine_Enable") ?? 0);
            if (enabled != 1)
            {
                findings.Add(new AuditFinding(Category, "Low",
                    "Process command-line logging off",
                    "ProcessCreationIncludeCmdLine_Enable is not set — Security 4688 events lack command lines.",
                    "HKLM\\...\\Policies\\System\\Audit\\ProcessCreationIncludeCmdLine_Enable",
                    "Enable command-line inclusion for process-creation auditing."));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }

        // USN journal size (fsutil). Small journals wrap quickly, erasing file history.
        try
        {
            var (_, output) = await CommandCapture.RunAsync("fsutil.exe",
                ["usn", "queryjournal", "C:"], timeoutSeconds: 15, ct).ConfigureAwait(false);
            long? maxSize = ParseUsnMaxSize(output);
            if (maxSize is { } size && size < 32L * 1024 * 1024)
            {
                findings.Add(new AuditFinding(Category, "Low",
                    "USN journal is small",
                    $"C: USN journal maximum size is {size / (1024 * 1024)} MB — file history wraps quickly.",
                    $"fsutil usn queryjournal C: -> Maximum Size 0x{size:X}",
                    "Increase the USN journal (fsutil usn createJournal) on forensic-critical volumes."));
            }
            else if (maxSize != null)
            {
                findings.Add(new AuditFinding(Category, "Info",
                    "USN journal present",
                    $"C: USN journal maximum size is {maxSize.Value / (1024 * 1024)} MB.",
                    "fsutil usn queryjournal C:",
                    "Inventory only."));
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            log?.Invoke($"USN journal check skipped: {ex.Message}");
        }

        // Cleared event logs (Event ID 104 in System/Security).
        foreach (string channel in new[] { "System", "Security", "Application" })
        {
            try
            {
                var query = $"*[System[(EventID=104)]]";
                var (_, output) = await CommandCapture.RunAsync("wevtutil.exe",
                    ["qe", channel, $"/q:{query}", "/c:3", "/f:text", "/rd:true"],
                    timeoutSeconds: 20, ct).ConfigureAwait(false);
                if (output.Contains("Event ID: 104", StringComparison.OrdinalIgnoreCase)
                    || output.Contains("Event ID:104", StringComparison.OrdinalIgnoreCase))
                {
                    findings.Add(new AuditFinding(Category, "Medium",
                        $"Event log '{channel}' was cleared",
                        $"The {channel} log contains Event ID 104 (log cleared) — check when and by whom in the event details.",
                        $"wevtutil qe {channel} (EventID=104)",
                        "Forward logs off-box (WEC/SIEM); investigate the clearing context."));
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                log?.Invoke($"Event log check for {channel} skipped: {ex.Message}");
            }
        }

        if (findings.Count == 0)
        {
            findings.Add(new AuditFinding(Category, "Info", "No tamper indicators detected",
                "Prefetch, PowerShell logging, USN journal, and event-log clearing checks came back clean.",
                "TamperWatch", "—"));
        }

        log?.Invoke($"TamperWatch: {findings.Count} finding(s)");
        return findings;
    }

    public static long? ParseUsnMaxSize(string output)
    {
        foreach (string line in output.Replace("\r\n", "\n").Split('\n'))
        {
            if (!line.Contains("Maximum Size", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int colon = line.IndexOf(':');
            if (colon < 0)
            {
                continue;
            }

            string token = line[(colon + 1)..].Trim();
            if (long.TryParse(token, System.Globalization.NumberStyles.Integer, null, out long dec))
            {
                return dec;
            }

            if (token.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                && long.TryParse(token[2..], System.Globalization.NumberStyles.HexNumber, null, out long hex))
            {
                return hex;
            }
        }

        return null;
    }
}
