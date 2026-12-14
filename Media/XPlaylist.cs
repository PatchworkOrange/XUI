using System.Globalization;
using System.Text;

namespace XUI.Media;

/// <summary>
/// Parse and write M3U / M3U8 playlists, including the extended form (<c>#EXTM3U</c> / <c>#EXTINF:dur,title</c>).
/// Pure and unit-testable.
/// </summary>
public static class XPlaylist
{
    /// <summary>
    /// Parse M3U/M3U8 text into entries.
    /// </summary>
    public static List<PlaylistEntry> ParseM3u(string text)
    {
        var entries = new List<PlaylistEntry>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return entries;
        }

        string? pendingTitle = null;
        double? pendingSeconds = null;
        foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
            {
                string meta = line["#EXTINF:".Length..];
                int comma = meta.IndexOf(',');
                if (comma >= 0)
                {
                    string durPart = meta[..comma].Split(' ')[0]; // ignore any attributes after the duration
                    if (double.TryParse(durPart, NumberStyles.Float, CultureInfo.InvariantCulture, out double sec) && sec >= 0)
                    {
                        pendingSeconds = sec;
                    }

                    pendingTitle = meta[(comma + 1)..].Trim();
                }

                continue;
            }

            if (line[0] == '#')
            {
                continue; // other directives/comments
            }

            entries.Add(new PlaylistEntry(line, pendingTitle, pendingSeconds));
            pendingTitle = null;
            pendingSeconds = null;
        }

        return entries;
    }

    public static List<PlaylistEntry> ParseFile(string path) => ParseM3u(File.ReadAllText(path));

    /// <summary>
    /// Write entries as an (optionally extended) M3U playlist.
    /// </summary>
    public static string WriteM3u(IEnumerable<PlaylistEntry> entries, bool extended = true)
    {
        var sb = new StringBuilder();
        if (extended)
        {
            sb.AppendLine("#EXTM3U");
        }

        foreach (var e in entries)
        {
            if (extended && (e.Title is { Length: > 0 } || e.Seconds is not null))
            {
                int dur = e.Seconds is { } s ? (int)Math.Round(s) : -1;
                sb.AppendLine($"#EXTINF:{dur},{e.Title}");
            }

            sb.AppendLine(e.Path);
        }

        return sb.ToString();
    }

    public static void Save(
        string path,
        IEnumerable<PlaylistEntry> entries,
        bool extended = true) => File.WriteAllText(path, WriteM3u(entries, extended));
}
