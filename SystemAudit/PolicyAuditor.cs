using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace XUI.SystemAudit;

/// <summary>
/// Local security policy checks (detection only): account password/lockout
/// policy (net accounts), UAC settings (registry), and firewall profile states
/// (netsh).
/// </summary>
public static partial class PolicyAuditor
{
    public const string Category = "Policies";

    [GeneratedRegex(@"Minimum password length\s*:?\s*(\d+)")]
    private static partial Regex MinLengthPattern();

    [GeneratedRegex(@"Lockout threshold\s*:?\s*(\d+)")]
    private static partial Regex LockoutThresholdPattern();

    [GeneratedRegex(@"Lockout duration \(minutes\)\s*:?\s*(\d+)")]
    private static partial Regex LockoutDurationPattern();

    public static (int? MinPasswordLength, int? LockoutThreshold, int? LockoutDuration) ParseNetAccounts(string output)
    {
        int? Parse(Regex regex)
        {
            var m = regex.Match(output);
            return m.Success && int.TryParse(m.Groups[1].Value, out int v) ? v : null;
        }

        return (Parse(MinLengthPattern()), Parse(LockoutThresholdPattern()), Parse(LockoutDurationPattern()));
    }

    public static List<(string Profile, bool On)> ParseFirewallStates(string output)
    {
        var result = new List<(string, bool)>();
        string? current = null;
        foreach (string rawLine in output.Replace("\r\n", "\n").Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.StartsWith("Profile ", StringComparison.OrdinalIgnoreCase))
            {
                current = line;
            }
            else if (current != null && line.StartsWith("State", StringComparison.OrdinalIgnoreCase))
            {
                bool on = line.Contains("ON", StringComparison.OrdinalIgnoreCase);
                result.Add((current, on));
                current = null;
            }
        }

        return result;
    }

    public static async Task<List<AuditFinding>> AuditAsync(CancellationToken ct = default)
    {
        var findings = new List<AuditFinding>();

        // --- Account policy ---
        try
        {
            var (_, output) = await CommandCapture.RunAsync("net.exe", ["accounts"], timeoutSeconds: 20, ct)
                .ConfigureAwait(false);
            var (minLength, lockoutThreshold, lockoutDuration) = ParseNetAccounts(output);

            if (minLength is { } min && min < 8)
            {
                findings.Add(new AuditFinding(Category, "Medium",
                    "Weak minimum password length",
                    $"Local policy allows passwords as short as {min} character(s) (net accounts).",
                    $"Minimum password length: {min}",
                    "Require at least 8 characters (14+ recommended) via local security policy/GPO."));
            }

            if (lockoutThreshold == 0)
            {
                findings.Add(new AuditFinding(Category, "Low",
                    "Account lockout disabled",
                    "net accounts reports no lockout threshold — unlimited online password guessing is possible.",
                    "Lockout threshold: Never",
                    "Set an account lockout threshold (e.g. 5-10 attempts) with a sane duration."));
            }
            else if (lockoutDuration == 0)
            {
                findings.Add(new AuditFinding(Category, "Low",
                    "Lockout duration is zero",
                    "Accounts lock until manually unlocked (duration 0), enabling denial of service against users.",
                    "Lockout duration: 0",
                    "Set a lockout duration of 15-30 minutes."));
            }

            findings.Add(new AuditFinding(Category, "Info",
                "Account policy snapshot",
                $"Min length: {minLength?.ToString() ?? "?"}, lockout threshold: {lockoutThreshold?.ToString() ?? "?"}, duration: {lockoutDuration?.ToString() ?? "?"} (minutes).",
                "net accounts",
                "Inventory only."));
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            findings.Add(new AuditFinding(Category, "Info", "Account policy check skipped",
                $"net accounts could not be read: {ex.Message}", "net.exe accounts", "Run elevated for full policy data."));
        }

        // --- UAC ---
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System");
            int enableLua = Convert.ToInt32(key?.GetValue("EnableLUA") ?? 1);
            int consent = Convert.ToInt32(key?.GetValue("ConsentPromptBehaviorAdmin") ?? 5);
            int secureDesktop = Convert.ToInt32(key?.GetValue("PromptOnSecureDesktop") ?? 1);

            if (enableLua == 0)
            {
                findings.Add(new AuditFinding(Category, "High",
                    "UAC is disabled (EnableLUA=0)",
                    "User Account Control is off — every process runs with full administrator token.",
                    "HKLM\\...\\Policies\\System\\EnableLUA=0",
                    "Re-enable UAC (EnableLUA=1) and reboot."));
            }
            else if (consent == 0)
            {
                findings.Add(new AuditFinding(Category, "Medium",
                    "UAC elevation without prompting",
                    "ConsentPromptBehaviorAdmin=0 elevates administrators with no consent prompt.",
                    "ConsentPromptBehaviorAdmin=0",
                    "Set ConsentPromptBehaviorAdmin to 5 (default prompt on secure desktop)."));
            }

            if (secureDesktop == 0 && enableLua != 0)
            {
                findings.Add(new AuditFinding(Category, "Low",
                    "UAC prompts not on secure desktop",
                    "PromptOnSecureDesktop=0: elevation prompts render on the normal desktop (credential UI-spoofing risk).",
                    "PromptOnSecureDesktop=0",
                    "Enable the secure desktop for UAC prompts."));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }

        // --- Firewall ---
        try
        {
            var (_, output) = await CommandCapture.RunAsync("netsh.exe",
                ["advfirewall", "show", "allprofiles"], timeoutSeconds: 30, ct).ConfigureAwait(false);
            foreach (var (profile, on) in ParseFirewallStates(output))
            {
                if (!on)
                {
                    findings.Add(new AuditFinding(Category, "Medium",
                        $"Firewall profile off: {profile}",
                        "A Windows Firewall profile is disabled, exposing listening services.",
                        profile,
                        "Turn the firewall profile on (netsh advfirewall set allprofiles state on)."));
                }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
        }

        return findings;
    }
}
