using Microsoft.Win32;

namespace XUI.Uninstall;

/// <summary>
/// Post-uninstall leftover detection: registry key presence and folder remains.
/// </summary>
public static class LeftoverScanner
{
    public static bool RegistryExists(InstalledProgram program)
    {
        if (!TryOpenBase(program, writable: false, out var baseKey))
        {
            return false;
        }

        using var _ = baseKey;
        using var key = baseKey!.OpenSubKey(KeyNameOf(program));
        return key != null;
    }

    public static LeftoverReport Scan(InstalledProgram program)
    {
        string? folder = CleanInstallLocation(program.InstallLocation);
        long count = 0;
        long bytes = 0;
        if (folder != null && Directory.Exists(folder))
        {
            try
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                {
                    count++;
                    try
                    {
                        bytes += new FileInfo(file).Length;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                    }

                    if (count >= 200_000)
                    {
                        break;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        return new LeftoverReport(
            folder,
            count,
            bytes,
            RegistryExists(program),
            $"{program.HiveName}\\{program.KeyPath}");
    }

    public static string? CleanInstallLocation(string? location)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            return null;
        }

        string text = location.Trim().Trim('"');
        // Some installers append a trailing binary name; only trust existing dirs.
        return Directory.Exists(text) ? text : null;
    }

    internal static string KeyNameOf(InstalledProgram program) =>
        program.KeyPath;

    internal static bool TryOpenBase(InstalledProgram program, bool writable, out RegistryKey? baseKey)
    {
        baseKey = null;
        try
        {
            var hive = program.HiveName == "HKEY_CURRENT_USER"
                ? RegistryHive.CurrentUser
                : RegistryHive.LocalMachine;
            var view = program.RegistryViewName == "Registry32"
                ? RegistryView.Registry32
                : RegistryView.Registry64;
            baseKey = RegistryKey.OpenBaseKey(hive, view);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }
}
