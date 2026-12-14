namespace XUI.Vpn;

/// <summary>
/// Locates an installed openvpn.exe (when the user has installed OpenVPN —
/// this suite bundles no OpenVPN binaries) and builds launch arguments.
/// </summary>
public static class OpenVpnLocator
{
    public static string? FindExe(string? extraDir = null)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(extraDir))
        {
            candidates.Add(Path.Combine(extraDir, "bin", "openvpn.exe"));
            candidates.Add(Path.Combine(extraDir, "openvpn.exe"));
        }

        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        candidates.Add(Path.Combine(programFiles, "OpenVPN", "bin", "openvpn.exe"));
        candidates.Add(Path.Combine(programFilesX86, "OpenVPN", "bin", "openvpn.exe"));

        foreach (string candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(pathEnv))
        {
            foreach (string dir in pathEnv.Split(Path.PathSeparator))
            {
                string trimmed = dir.Trim().Trim('"');
                if (trimmed.Length == 0)
                {
                    continue;
                }

                string candidate = Path.Combine(trimmed, "openvpn.exe");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Standard client launch arguments with the profile's own log file.
    /// </summary>
    public static string BuildArguments(string profilePath, string logPath) =>
        $"--config \"{Escape(profilePath)}\" --log \"{Escape(logPath)}\" --verb 3";

    private static string Escape(string path) => path.Replace("\"", "");
}
