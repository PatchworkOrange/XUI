using Microsoft.Win32;

namespace XUI.SystemAudit;

/// <summary>
/// Registry autostart/persistence checks (detection only): Run/RunOnce entries
/// (with writable-binary checks), AlwaysInstallElevated, Winlogon Shell/Userinit
/// overrides, AppInit_DLLs, and IFEO debugger hijacks.
/// </summary>
public static class AutorunRegistryAuditor
{
    public const string Category = "Autoruns & Registry";

    private static readonly (string Label, RegistryHive Hive, RegistryView View, string Path)[] RunKeys =
    [
        ("HKLM", RegistryHive.LocalMachine, RegistryView.Registry64, @"Software\Microsoft\Windows\CurrentVersion\Run"),
        ("HKLM", RegistryHive.LocalMachine, RegistryView.Registry64, @"Software\Microsoft\Windows\CurrentVersion\RunOnce"),
        ("HKLM32", RegistryHive.LocalMachine, RegistryView.Registry32, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"),
        ("HKCU", RegistryHive.CurrentUser, RegistryView.Registry64, @"Software\Microsoft\Windows\CurrentVersion\Run"),
        ("HKCU", RegistryHive.CurrentUser, RegistryView.Registry64, @"Software\Microsoft\Windows\CurrentVersion\RunOnce"),
    ];

    public static List<AutorunEntry> EnumerateRunEntries()
    {
        var result = new List<AutorunEntry>();
        foreach (var (label, hive, view, path) in RunKeys)
        {
            try
            {
                using var key = RegistryKey.OpenBaseKey(hive, view).OpenSubKey(path);
                if (key == null)
                {
                    continue;
                }

                foreach (string name in key.GetValueNames())
                {
                    if (key.GetValue(name) is string command && command.Trim().Length > 0)
                    {
                        result.Add(new AutorunEntry(label, path, name, command.Trim()));
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
            }
        }

        return result;
    }

    public static List<AuditFinding> Audit(Action<string>? log = null)
    {
        var findings = new List<AuditFinding>();
        var runEntries = EnumerateRunEntries();

        findings.Add(new AuditFinding(Category, "Info",
            $"Autostart entries enumerated: {runEntries.Count}",
            "Run/RunOnce values across HKLM/HKCU (both views). Individual writable binaries are flagged below.",
            "Registry Run keys",
            "Inventory only."));

        foreach (var entry in runEntries)
        {
            string exe = Environment.ExpandEnvironmentVariables(WritableProbe.ExtractExePath(entry.Command));
            if (exe.Length > 0 && File.Exists(exe) && WritableProbe.CanWriteFile(exe))
            {
                findings.Add(new AuditFinding(Category, "Medium",
                    $"Writable autostart binary: {entry.Name}",
                    $"Autostart entry '{entry.Name}' ({entry.HiveLabel}) points to a binary the current user can write.",
                    entry.Command,
                    "Restrict write access on autostart binaries, or move them under protected directories."));
            }
        }

        CheckAlwaysInstallElevated(findings);
        CheckWinlogon(findings);
        CheckAppInit(findings);
        CheckIfeoDebuggers(findings);

        log?.Invoke($"Autoruns: {runEntries.Count} entries checked");
        return findings;
    }

    private static void CheckAlwaysInstallElevated(List<AuditFinding> findings)
    {
        foreach (var (label, hive, view) in new[]
        {
            ("HKLM", RegistryHive.LocalMachine, RegistryView.Registry64),
            ("HKCU", RegistryHive.CurrentUser, RegistryView.Registry64),
        })
        {
            try
            {
                using var key = RegistryKey.OpenBaseKey(hive, view)
                    .OpenSubKey(@"Software\Policies\Microsoft\Windows\Installer");
                if (Convert.ToInt32(key?.GetValue("AlwaysInstallElevated") ?? 0) == 1)
                {
                    findings.Add(new AuditFinding(Category, "High",
                        $"AlwaysInstallElevated enabled ({label})",
                        "MSI packages install with SYSTEM privileges for every user — a classic privilege-escalation primitive.",
                        $"{label}\\Software\\Policies\\Microsoft\\Windows\\Installer\\AlwaysInstallElevated=1",
                        "Set AlwaysInstallElevated to 0 (remove the value) in both HKLM and HKCU unless explicitly required."));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
            }
        }
    }

    private static void CheckWinlogon(List<AuditFinding> findings)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon");
            string? shell = key?.GetValue("Shell") as string;
            string? userinit = key?.GetValue("Userinit") as string;

            if (!string.IsNullOrWhiteSpace(shell)
                && !shell.Trim().Equals("explorer.exe", StringComparison.OrdinalIgnoreCase))
            {
                findings.Add(new AuditFinding(Category, "Medium",
                    "Winlogon Shell overridden",
                    $"Winlogon\\Shell is '{shell}' instead of explorer.exe — a known persistence mechanism.",
                    shell,
                    "Restore Shell to explorer.exe and investigate how it was changed."));
            }

            string expectedUserinit = @"C:\Windows\system32\userinit.exe";
            if (!string.IsNullOrWhiteSpace(userinit)
                && !userinit.Replace(" ", "").StartsWith(expectedUserinit, StringComparison.OrdinalIgnoreCase))
            {
                findings.Add(new AuditFinding(Category, "Medium",
                    "Winlogon Userinit overridden",
                    $"Winlogon\\Userinit is '{userinit}' instead of {expectedUserinit},",
                    userinit,
                    "Restore Userinit to the default and investigate how it was changed."));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
    }

    private static void CheckAppInit(List<AuditFinding> findings)
    {
        foreach (string path in new[]
        {
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Windows",
            @"SOFTWARE\WOW6432Node\Microsoft\Windows NT\CurrentVersion\Windows",
        })
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(path);
                string? appInit = key?.GetValue("AppInit_DLLs") as string;
                if (!string.IsNullOrWhiteSpace(appInit))
                {
                    findings.Add(new AuditFinding(Category, "Medium",
                        "AppInit_DLLs is populated",
                        $"AppInit_DLLs loads into many processes: {appInit}",
                        appInit,
                        "Clear AppInit_DLLs unless a managed line-of-business app requires it; verify the DLL provenance."));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
            }
        }
    }

    private static void CheckIfeoDebuggers(List<AuditFinding> findings)
    {
        int count = 0;
        try
        {
            using var ifeo = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)
                .OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options");
            if (ifeo == null)
            {
                return;
            }

            foreach (string subName in ifeo.GetSubKeyNames())
            {
                using var sub = ifeo.OpenSubKey(subName);
                if (sub?.GetValue("Debugger") is string debugger && debugger.Trim().Length > 0)
                {
                    count++;
                    if (count <= 20)
                    {
                        findings.Add(new AuditFinding(Category, "Medium",
                            $"IFEO debugger hijack: {subName}",
                            $"Image File Execution Options\\{subName} has a Debugger value ('{debugger}') — the target will launch the debugger instead (often as SYSTEM when triggered by services).",
                            debugger,
                            "Remove IFEO Debugger values unless a legitimate debugging scenario requires them."));
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }

        if (count > 20)
        {
            findings.Add(new AuditFinding(Category, "Info",
                $"…and {count - 20} more IFEO debugger entries", "See registry key.", "IFEO", "Review all entries."));
        }
    }
}
