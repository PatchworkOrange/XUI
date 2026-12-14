using Microsoft.Win32;

namespace XUI.Uninstall;

/// <summary>
/// Guarded force removal: deletes the program's Uninstall registry entry and
/// its install folder. Folder deletion refuses system locations (Windows
/// directory, Program Files roots, drive/user-profile roots) outright.
/// </summary>
public static class ForceRemover
{
    public static (bool Success, string? Error) RemoveRegistryEntry(InstalledProgram program)
    {
        try
        {
            if (!LeftoverScanner.TryOpenBase(program, writable: true, out var baseKey) || baseKey == null)
            {
                return (false, "Cannot open the registry hive (administrator rights may be required).");
            }

            using (baseKey)
            {
                string path = LeftoverScanner.KeyNameOf(program);
                string parentPath = Path.GetDirectoryName(path.Replace('\\', Path.DirectorySeparatorChar)) ?? "";
                string leaf = Path.GetFileName(path);
                using var parent = baseKey.OpenSubKey(parentPath, writable: true);
                if (parent == null)
                {
                    return (false, "Uninstall key parent not found.");
                }

                parent.DeleteSubKeyTree(leaf, throwOnMissingSubKey: false);
            }

            return (true, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return (false, ex.Message);
        }
    }

    public static (bool Success, string? Error) DeleteFolder(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return (false, "No install folder recorded for this program.");
        }

        string full;
        try
        {
            full = Path.GetFullPath(path.Trim().Trim('"'));
        }
        catch (Exception ex) when (ex is ArgumentException or PathTooLongException)
        {
            return (false, ex.Message);
        }

        if (IsProtected(full))
        {
            return (false, $"Refusing to delete protected location: {full}");
        }

        if (!Directory.Exists(full))
        {
            return (false, $"Folder not found: {full}");
        }

        try
        {
            Directory.Delete(full, recursive: true);
            return (true, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (false, ex.Message);
        }
    }

    private static bool IsProtected(string fullPath)
    {
        string normalized = fullPath.TrimEnd('\\', '/');
        foreach (string root in ProtectedRoots())
        {
            string protectedRoot = root.TrimEnd('\\', '/');
            if (string.Equals(normalized, protectedRoot, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (normalized.StartsWith(protectedRoot + "\\", StringComparison.OrdinalIgnoreCase)
                && IsShallowProtectedChild(normalized, protectedRoot))
            {
                return true;
            }
        }

        string? driveRoot = Path.GetPathRoot(normalized);
        return driveRoot != null && string.Equals(normalized, driveRoot.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsShallowProtectedChild(string path, string protectedRoot)
    {
        // We only hard-refuse the protected roots themselves (and drive roots);
        // deeper paths such as Program Files\App are legitimate uninstall targets.
        // The check above therefore only fires when path == protectedRoot (handled
        // by the equality branch); this helper keeps the intent explicit.
        return false;
    }

    private static IEnumerable<string> ProtectedRoots()
    {
        string[] candidates =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.System),
        ];
        foreach (string candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                yield return candidate;
            }
        }
    }
}
