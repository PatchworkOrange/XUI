using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Media;

/// <summary>
/// Parse and write subtitle files: SubRip (.srt) and WebVTT (.vtt). Timestamps allow <c>,</c> or <c>.</c> for
/// milliseconds. Pure and unit-testable.
/// </summary>
public static partial class XSubtitles
{
    [GeneratedRegex(@"(\d{1,2}):(\d{2}):(\d{2})[.,](\d{1,3})")]
    private static partial Regex TimeRx();

    /// <summary>
    /// Parse SubRip (.srt) text into cues.
    /// </summary>
    public static List<SubtitleCue> ParseSrt(string text) => ParseBlocks(text, requireArrow: true);

    /// <summary>
    /// Parse WebVTT (.vtt) text into cues.
    /// </summary>
    public static List<SubtitleCue> ParseVtt(string text)
    {
        // strip the WEBVTT header line and any NOTE/STYLE blocks are handled by the generic block parser
        int nl = text.IndexOf('\n');
        if (text.StartsWith("WEBVTT", StringComparison.OrdinalIgnoreCase) && nl >= 0)
        {
            text = text[(nl + 1)..];
        }

        return ParseBlocks(text, requireArrow: true);
    }

    /// <summary>
    /// Parse an .srt or .vtt file by extension.
    /// </summary>
    public static List<SubtitleCue> ParseFile(string path)
    {
        string text = File.ReadAllText(path);
        return Path.GetExtension(path).Equals(".vtt", StringComparison.OrdinalIgnoreCase) ? ParseVtt(text) : ParseSrt(text);
    }

    private static List<SubtitleCue> ParseBlocks(string text, bool requireArrow)
    {
        var cues = new List<SubtitleCue>();
        foreach (string block in text.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var lines = block.Split('\n');
            int timeLine = Array.FindIndex(lines, l => l.Contains("-->"));
            if (timeLine < 0)
            {
                continue;
            }

            var times = TimeRx().Matches(lines[timeLine]);
            if (times.Count < 2)
            {
                continue;
            }

            var start = ToTime(times[0]);
            var end = ToTime(times[1]);
            string body = string.Join("\n", lines[(timeLine + 1)..]).Trim();
            if (body.Length > 0)
            {
                cues.Add(new SubtitleCue(start, end, body));
            }
        }

        return cues;
    }

    private static TimeSpan ToTime(Match m) => new(0,
        int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value),
        int.Parse(m.Groups[4].Value.PadRight(3, '0')));

    /// <summary>
    /// Write cues as SubRip (.srt) text.
    /// </summary>
    public static string WriteSrt(IEnumerable<SubtitleCue> cues)
    {
        var sb = new StringBuilder();
        int i = 1;
        foreach (var c in cues)
        {
            sb.AppendLine((i++).ToString(CultureInfo.InvariantCulture));
            sb.AppendLine($"{Fmt(c.Start)} --> {Fmt(c.End)}");
            sb.AppendLine(c.Text);
            sb.AppendLine();
        }

        return sb.ToString();
        static string Fmt(TimeSpan t) => $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00},{t.Milliseconds:000}";
    }

    /// <summary>
    /// Write cues as WebVTT (.vtt) text.
    /// </summary>
    public static string WriteVtt(IEnumerable<SubtitleCue> cues)
    {
        var sb = new StringBuilder("WEBVTT\n\n");
        foreach (var c in cues)
        {
            sb.AppendLine($"{Fmt(c.Start)} --> {Fmt(c.End)}");
            sb.AppendLine(c.Text);
            sb.AppendLine();
        }

        return sb.ToString();
        static string Fmt(TimeSpan t) => $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}.{t.Milliseconds:000}";
    }
}
