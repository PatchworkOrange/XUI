using Microsoft.Win32;

namespace XUI.Uninstall;

/// <summary>
/// Enumerates installed programs from the four standard Uninstall registry
/// roots (HKLM/HKCU × 64/32-bit views), deduplicated by name+version+publisher.
/// </summary>
public static class InstalledProgramScanner
{
    private static readonly (string Hive, RegistryHive HiveKey, RegistryView View, string SubPath)[] Roots =
    [
        ("HKEY_LOCAL_MACHINE", RegistryHive.LocalMachine, RegistryView.Registry64,
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall"),
        ("HKEY_LOCAL_MACHINE", RegistryHive.LocalMachine, RegistryView.Registry32,
            @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
        ("HKEY_CURRENT_USER", RegistryHive.CurrentUser, RegistryView.Registry64,
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall"),
        ("HKEY_CURRENT_USER", RegistryHive.CurrentUser, RegistryView.Registry32,
            @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
    ];

    public static List<InstalledProgram> Scan()
    {
        var result = new List<InstalledProgram>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (hiveName, hive, view, subPath) in Roots)
        {
            RegistryKey? root;
            try
            {
                root = RegistryKey.OpenBaseKey(hive, view).OpenSubKey(subPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                continue;
            }

            if (root == null)
            {
                continue;
            }

            using (root)
            {
                foreach (string keyName in root.GetSubKeyNames())
                {
                    using var key = root.OpenSubKey(keyName);
                    if (key == null)
                    {
                        continue;
                    }

                    string? displayName = key.GetValue("DisplayName") as string;
                    if (string.IsNullOrWhiteSpace(displayName))
                    {
                        continue;
                    }

                    string? version = key.GetValue("DisplayVersion") as string;
                    string? publisher = key.GetValue("Publisher") as string;
                    string dedupeKey = $"{displayName}|{version}|{publisher}";
                    if (!seen.Add(dedupeKey))
                    {
                        continue;
                    }

                    result.Add(new InstalledProgram
                    {
                        DisplayName = displayName.Trim(),
                        DisplayVersion = version,
                        Publisher = publisher,
                        InstallLocation = key.GetValue("InstallLocation") as string,
                        UninstallString = key.GetValue("UninstallString") as string,
                        QuietUninstallString = key.GetValue("QuietUninstallString") as string,
                        EstimatedSizeKb = SafeLong(key.GetValue("EstimatedSize")),
                        InstallDateRaw = key.GetValue("InstallDate") as string,
                        HiveName = hiveName,
                        RegistryViewName = view.ToString(),
                        KeyPath = subPath + "\\" + keyName,
                    });
                }
            }
        }

        result.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
        return result;
    }

    private static long? SafeLong(object? value) => value switch
    {
        int i => i,
        long l => l,
        string s when long.TryParse(s, out long parsed) => parsed,
        _ => null,
    };
}
