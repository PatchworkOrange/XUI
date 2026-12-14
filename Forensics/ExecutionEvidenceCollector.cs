using Microsoft.Win32;

namespace XUI.Forensics;

/// <summary>
/// Corroborates program execution evidence across UserAssist (ROT13-encoded
/// Explorer MRU with run counts/timestamps), AppCompatCache (shimcache), and
/// Prefetch file names/times — grouping by executable and scoring agreement.
/// Enumeration only; nothing is executed.
/// </summary>
public static partial class ExecutionEvidenceCollector
{
    public static string Rot13Decode(string text)
    {
        char[] chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            char c = chars[i];
            if (c is >= 'a' and <= 'z')
            {
                chars[i] = (char)('a' + (c - 'a' + 13) % 26);
            }
            else if (c is >= 'A' and <= 'Z')
            {
                chars[i] = (char)('A' + (c - 'A' + 13) % 26);
            }
        }

        return new string(chars);
    }

    public static List<ExecutionRecord> Collect()
    {
        var byExe = new Dictionary<string, Accumulator>(StringComparer.OrdinalIgnoreCase);

        Accumulator For(string exeName)
        {
            if (!byExe.TryGetValue(exeName, out var acc))
            {
                acc = new Accumulator { ProgramName = exeName };
                byExe[exeName] = acc;
            }

            return acc;
        }

        CollectUserAssist(For);
        CollectAppCompatCache(For);
        CollectPrefetchNames(For);

        return byExe.Values
            .Select(a => new ExecutionRecord(
                a.ProgramName, a.Path, a.LastRun, a.RunCount, a.Sources.Count,
                a.Sources.OrderBy(s => s, StringComparer.Ordinal).ToList()))
            .OrderByDescending(r => r.SourceCount)
            .ThenByDescending(r => r.LastRun ?? DateTimeOffset.MinValue)
            .ToList();
    }

    // ---------------------------------------------------------------- UserAssist

    private static void CollectUserAssist(Func<string, Accumulator> forExe)
    {
        try
        {
            using var ua = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist");
            if (ua == null)
            {
                return;
            }

            foreach (string guidName in ua.GetSubKeyNames())
            {
                using var count = ua.OpenSubKey(guidName + @"\Count");
                if (count == null)
                {
                    continue;
                }

                DateTimeOffset? keyWrite = RegistryLastWrite.Get(count);

                foreach (string valueName in count.GetValueNames())
                {
                    if (count.GetValue(valueName) is not byte[] data || data.Length < 8)
                    {
                        continue;
                    }

                    string decoded = Rot13Decode(valueName);
                    string exeName = Path.GetFileName(decoded).Trim();
                    if (exeName.Length == 0)
                    {
                        continue;
                    }

                    int runs = data.Length >= 8 ? BitConverter.ToInt32(data, 4) : 0;
                    if (runs < 0 || runs > 1_000_000)
                    {
                        runs = 0;
                    }

                    DateTimeOffset? lastRun = null;
                    if (data.Length >= 68)
                    {
                        long ft = BitConverter.ToInt64(data, 60);
                        try
                        {
                            var candidate = DateTimeOffset.FromFileTime(ft);
                            if (candidate.Year is >= 2000 and <= 2100)
                            {
                                lastRun = candidate;
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }

                    lastRun ??= keyWrite;
                    forExe(exeName).Note(lastRun, runs, "UserAssist", decoded);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
    }

    // ---------------------------------------------------------------- AppCompatCache

    private static void CollectAppCompatCache(Func<string, Accumulator> forExe)
    {
        foreach (string viewPath in new[]
        {
            @"SYSTEM\CurrentControlSet\Control\Session Manager",
            @"SYSTEM\ControlSet001\Control\Session Manager",
        })
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(viewPath);
                if (key?.GetValue("AppCompatCache") is not byte[] data)
                {
                    continue;
                }

                foreach (var (path, lastModified) in ParseAppCompatCache(data))
                {
                    string exeName = Path.GetFileName(path);
                    if (exeName.Length == 0)
                    {
                        continue;
                    }

                    forExe(exeName).Note(lastModified, 0, "AppCompatCache", path);
                }

                return; // first readable view wins
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
            }
        }
    }

    /// <summary>
    /// Parses the Windows 10 AppCompatCache blob: 128-byte header, then entries
    /// of signature 0x80, size, FILETIME, path-size (bytes), UTF-16 path, data.
    /// </summary>
    public static List<(string Path, DateTimeOffset? LastModified)> ParseAppCompatCache(byte[] data)
    {
        var result = new List<(string, DateTimeOffset?)>();
        int pos = 128;
        while (pos + 20 <= data.Length)
        {
            uint signature = BitConverter.ToUInt32(data, pos);
            if (signature != 0x80)
            {
                break;
            }

            uint entrySize = BitConverter.ToUInt32(data, pos + 4);
            if (entrySize < 20 || pos + entrySize > data.Length)
            {
                break;
            }

            long ft = BitConverter.ToInt64(data, pos + 8);
            int pathSize = BitConverter.ToInt32(data, pos + 16);
            DateTimeOffset? modified = null;
            try
            {
                var candidate = DateTimeOffset.FromFileTime(ft);
                if (candidate.Year is >= 2000 and <= 2100)
                {
                    modified = candidate;
                }
            }
            catch (Exception)
            {
            }

            int pathStart = pos + 20;
            int available = Math.Min(pathSize, Math.Max(0, (int)entrySize - 20));
            if (available >= 2)
            {
                string path = System.Text.Encoding.Unicode.GetString(data, pathStart, available).TrimEnd('\0');
                if (path.Length > 0)
                {
                    result.Add((path, modified));
                }
            }

            pos += (int)entrySize;
        }

        return result;
    }

    // ---------------------------------------------------------------- Prefetch names

    private static void CollectPrefetchNames(Func<string, Accumulator> forExe)
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch");
        if (!Directory.Exists(dir))
        {
            return;
        }

        try
        {
            foreach (string file in Directory.EnumerateFiles(dir, "*.pf"))
            {
                var info = new FileInfo(file);
                string exeName = TimelineCollector.ExecutableNameFromPrefetch(file);
                if (exeName.Length == 0)
                {
                    continue;
                }

                forExe(exeName).Note(new DateTimeOffset(info.LastWriteTime), 0, "Prefetch", null);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
