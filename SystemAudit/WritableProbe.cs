namespace XUI.SystemAudit;

/// <summary>
/// Empirical writability probes used by several auditors: opening a file for
/// write access, and creating+deleting a probe file inside a directory.
/// </summary>
public static class WritableProbe
{
    public static bool CanWriteFile(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.Read);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static bool CanWriteDirectory(string dir)
    {
        string probe = Path.Combine(dir, ".winpeas64probe_" + Guid.NewGuid().ToString("N"));
        try
        {
            using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
            }

            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try
            {
                if (File.Exists(probe))
                {
                    File.Delete(probe);
                }
            }
            catch (Exception)
            {
            }

            return false;
        }
    }

    /// <summary>
    /// Extracts the executable path from a service/task command string.
    /// </summary>
    public static string ExtractExePath(string command)
    {
        string text = command.Trim().Trim('"');
        if (text.Length == 0)
        {
            return "";
        }

        if (command.TrimStart().StartsWith('"'))
        {
            int close = command.IndexOf('"', 1);
            if (close > 1)
            {
                return command.Substring(1, close - 1);
            }
        }

        int exeEnd = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        if (exeEnd > 0)
        {
            return text[..(exeEnd + 4)];
        }

        int space = text.IndexOf(' ');
        return space > 0 ? text[..space] : text;
    }

    /// <summary>
    /// True when the path contains spaces and is not quoted (the classic unquoted-service-path pattern).
    /// </summary>
    public static bool IsUnquotedWithSpaces(string command)
    {
        string trimmed = command.Trim();
        if (trimmed.StartsWith('"'))
        {
            return false;
        }

        string exe = ExtractExePath(trimmed);
        return exe.Contains(' ') && exe.Length > 0;
    }
}
