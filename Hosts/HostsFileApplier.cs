namespace XUI.Hosts;

/// <summary>
/// Applies a prepared hosts file over a protected target (used by the elevated
/// helper process: <c>--apply-hosts &lt;tempFile&gt; &lt;targetPath&gt;</c>), taking a
/// timestamped backup of the current target first.
/// </summary>
public static class HostsFileApplier
{
    /// <summary>
    /// Default system hosts path (%SystemRoot%\System32\drivers\etc\hosts).
    /// </summary>
    public static readonly string SystemHostsPath = Path.Combine(
        Environment.SystemDirectory, "drivers", "etc", "hosts");

    /// <summary>
    /// Backs up <paramref name="targetPath"/> (if it exists) and copies the temp file over it.
    /// </summary>
    /// <returns>Process exit code (0 = success).</returns>
    public static int Apply(string tempPath, string? targetPath = null)
    {
        string target = targetPath ?? SystemHostsPath;
        try
        {
            if (File.Exists(target))
            {
                string backup = target + ".bak." + DateTime.Now.ToString("yyyyMMddHHmmss");
                File.Copy(target, backup, overwrite: false);
            }

            File.Copy(tempPath, target, overwrite: true);
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 1;
        }
    }

    /// <summary>
    /// Creates a timestamped backup next to <paramref name="targetPath"/>; returns its path or null.
    /// </summary>
    public static string? Backup(string targetPath)
    {
        try
        {
            if (!File.Exists(targetPath))
            {
                return null;
            }

            string backup = targetPath + ".bak." + DateTime.Now.ToString("yyyyMMddHHmmss");
            File.Copy(targetPath, backup, overwrite: false);
            return backup;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
