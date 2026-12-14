using Microsoft.Win32;
using XUI.PE;

namespace XUI.Forensics;

/// <summary>
/// Collects timestamped events from several artifact sources into one timeline:
/// filesystem files (created/modified/accessed), PE COFF/debug timestamps,
/// Prefetch file times, and uninstall-registry key write times.
/// </summary>
public static class TimelineCollector
{
    public static List<TimelineEvent> Collect(
        string? directory = null,
        bool includePrefetch = true,
        bool includeRegistry = true,
        int maxFiles = 5000)
    {
        var events = new List<TimelineEvent>();

        if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
        {
            int count = 0;
            foreach (string file in SafeEnumerateFiles(directory))
            {
                if (++count > maxFiles)
                {
                    break;
                }

                var info = new FileInfo(file);
                AddFileEvent(events, info, "Created", info.CreationTime);
                AddFileEvent(events, info, "Modified", info.LastWriteTime);
                AddFileEvent(events, info, "Accessed", info.LastAccessTime);

                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext is ".exe" or ".dll" or ".sys")
                {
                    try
                    {
                        var pe = PeFileReader.Read(file);
                        var deep = PeDeepParser.Parse(pe);
                        if (deep.CoffTimestampUtc is { } coff)
                        {
                            events.Add(new TimelineEvent(coff, "PE header",
                                $"PE COFF timestamp ({pe.Machine})", file));
                        }

                        foreach (var debug in deep.DebugEntries.Where(d => d.Type == 2))
                        {
                            if (debug.TimeDateStamp > 0)
                            {
                                events.Add(new TimelineEvent(
                                    DateTimeOffset.FromUnixTimeSeconds(debug.TimeDateStamp),
                                    "PE debug", $"CodeView debug timestamp {debug.PdbPath ?? ""}".Trim(), file));
                            }
                        }
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                               or InvalidDataException or BadImageFormatException)
                    {
                    }
                }
            }
        }

        if (includePrefetch)
        {
            string prefetchDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch");
            foreach (string file in SafeEnumerateFiles(prefetchDir, topDirectoryOnly: true))
            {
                var info = new FileInfo(file);
                string exeName = ExecutableNameFromPrefetch(file);
                events.Add(new TimelineEvent(new DateTimeOffset(info.LastWriteTime),
                    "Prefetch", $"Program run (prefetch updated): {exeName}", file));
            }
        }

        if (includeRegistry)
        {
            foreach (string subPath in new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall",
            })
            {
                try
                {
                    using var root = Registry.LocalMachine.OpenSubKey(subPath);
                    if (root == null)
                    {
                        continue;
                    }

                    foreach (string keyName in root.GetSubKeyNames())
                    {
                        using var key = root.OpenSubKey(keyName);
                        if (key == null)
                        {
                            continue;
                        }

                        string? name = key.GetValue("DisplayName") as string;
                        AddRegistryEvent(events, key, name ?? keyName);
                        if (events.Count > maxFiles * 4)
                        {
                            break;
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
                {
                }
            }
        }

        events.Sort((a, b) => a.Time.CompareTo(b.Time));
        return events;
    }

    private static void AddFileEvent(List<TimelineEvent> events, FileInfo info, string kind, DateTime time)
    {
        if (time.Year < 1980)
        {
            return;
        }

        events.Add(new TimelineEvent(new DateTimeOffset(time), "Files",
            $"{kind}: {info.Name}", info.FullName));
    }

    private static void AddRegistryEvent(List<TimelineEvent> events, RegistryKey key, string description)
    {
        var lastWrite = RegistryLastWrite.Get(key);
        if (lastWrite is { } time && time.Year >= 1980)
        {
            events.Add(new TimelineEvent(time, "Registry",
                $"Uninstall entry written: {description}", null));
        }
    }

    /// <summary>
    /// Prefetch file names look like EXENAME-HASH.pf (exe name itself may contain dashes).
    /// </summary>
    public static string ExecutableNameFromPrefetch(string fileName)
    {
        string name = Path.GetFileNameWithoutExtension(fileName);
        int lastDash = name.LastIndexOf('-');
        if (lastDash > 0
            && lastDash + 1 < name.Length
            && name[(lastDash + 1)..].All(Uri.IsHexDigit))
        {
            return name[..lastDash];
        }

        return name;
    }

    private static IEnumerable<string> SafeEnumerateFiles(string dir, bool topDirectoryOnly = false)
    {
        if (!Directory.Exists(dir))
        {
            yield break;
        }

        IEnumerator<string> enumerator;
        try
        {
            enumerator = Directory.EnumerateFiles(dir, "*", topDirectoryOnly
                ? SearchOption.TopDirectoryOnly
                : SearchOption.AllDirectories).GetEnumerator();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            yield break;
        }

        using (enumerator)
        {
            while (true)
            {
                bool moved;
                try
                {
                    moved = enumerator.MoveNext();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    yield break;
                }

                if (!moved)
                {
                    break;
                }

                yield return enumerator.Current;
            }
        }
    }
}
