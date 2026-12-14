using System.Diagnostics;
using System.IO.Compression;

namespace XUI.AnonNet;

/// <summary>
/// Post-download setup actions: safe ZIP extraction (path-traversal guarded),
/// launching downloaded installers, and locating executables in a tree.
/// Installers are only ever launched explicitly by the caller after download.
/// </summary>
public static class AnonNetworkSetup
{
    public static void ExtractZip(string zipPath, string destDir)
    {
        Directory.CreateDirectory(destDir);
        string root = Path.GetFullPath(destDir);
        using var archive = ZipFile.OpenRead(zipPath);
        foreach (var entry in archive.Entries)
        {
            if (entry.FullName.Length == 0)
            {
                continue;
            }

            string target = Path.GetFullPath(Path.Combine(root, entry.FullName));
            if (!target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(target, root, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"ZIP entry escapes destination: {entry.FullName}");
            }

            if (entry.Name.Length == 0)
            {
                Directory.CreateDirectory(target);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target, overwrite: true);
        }
    }

    /// <summary>
    /// Launches a downloaded installer (.exe/.msi) so the user can complete its wizard.
    /// </summary>
    public static Process? LaunchInstaller(string installerPath)
    {
        var psi = new ProcessStartInfo(installerPath) { UseShellExecute = true };
        return Process.Start(psi);
    }

    /// <summary>
    /// Finds the shallowest file under <paramref name="root"/> whose name matches one of <paramref name="names"/>.
    /// </summary>
    public static string? FindFirstExecutable(string root, IReadOnlyList<string> names)
    {
        if (!Directory.Exists(root) || names.Count == 0)
        {
            return null;
        }

        var wanted = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
        string? best = null;
        int bestDepth = int.MaxValue;
        try
        {
            foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                string fileName = Path.GetFileName(file);
                if (!wanted.Contains(fileName))
                {
                    continue;
                }

                int depth = fileName.Length == 0 ? 0 : file[root.Length..].Count(c => c == Path.DirectorySeparatorChar);
                if (depth < bestDepth)
                {
                    bestDepth = depth;
                    best = file;
                    if (depth == 0)
                    {
                        break;
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        return best;
    }

    /// <summary>
    /// Starts a portable executable detached (tracked by the caller for Stop).
    /// </summary>
    public static Process StartDetached(string exePath, string arguments = "", string? workingDirectory = null)
    {
        var psi = new ProcessStartInfo(exePath, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory ?? Path.GetDirectoryName(exePath) ?? rootFallback(),
        };
        return Process.Start(psi) ?? throw new InvalidOperationException($"Failed to start {exePath}.");

        static string rootFallback() =>
            Directory.GetCurrentDirectory();
    }
}
