using System.Collections.Concurrent;
using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// Time zone helpers for <see cref="XScheduler"/>: finding zones by Windows or IANA id, converting wall-clock times
/// safely across daylight-saving gaps, and short captions such as "UTC+9" or "UTC−3:30".
/// </summary>
public static partial class SchedulerTimeZones
{
    private static readonly ConcurrentDictionary<string, TimeZoneInfo?> s_cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The zone with a Windows ("Tokyo Standard Time") or IANA ("Asia/Tokyo") id; empty means this computer's zone; null when unknown.
    /// </summary>
    public static TimeZoneInfo? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return TimeZoneInfo.Local;
        }

        return s_cache.GetOrAdd(id.Trim(), static key =>
        {
            if (key.Equals("UTC", StringComparison.OrdinalIgnoreCase) || key == "Etc/UTC")
            {
                return TimeZoneInfo.Utc;
            }

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(key);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }

            if (TimeZoneInfo.TryConvertIanaIdToWindowsId(key, out var win))
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(win);
                }
                catch (TimeZoneNotFoundException)
                {
                }
            }

            if (TimeZoneInfo.TryConvertWindowsIdToIanaId(key, out var iana))
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(iana);
                }
                catch (TimeZoneNotFoundException)
                {
                }
            }

            return null;
        });
    }

    /// <summary>
    /// Converts a wall-clock time between zones. A time that doesn't exist in <paramref name="from"/> (the hour skipped
    /// when clocks go forward) is moved forward by the gap, as calendars do. The result's Kind is Unspecified.
    /// </summary>
    public static DateTime Convert(DateTime time, TimeZoneInfo from, TimeZoneInfo to)
    {
        if (from.Equals(to) || time == DateTime.MinValue || time == DateTime.MaxValue)
        {
            return time;
        }

        var t = time.Kind == DateTimeKind.Utc
            ? TimeZoneInfo.ConvertTimeFromUtc(time, from)
            : DateTime.SpecifyKind(time, DateTimeKind.Unspecified);
        t = DateTime.SpecifyKind(t, DateTimeKind.Unspecified);
        if (from.IsInvalidTime(t))
        {
            var rule = from.GetAdjustmentRules().FirstOrDefault(r => r.DateStart <= t && r.DateEnd >= t);
            t = t + (rule?.DaylightDelta is { } d && d > TimeSpan.Zero ? d : TimeSpan.FromHours(1));
            if (from.IsInvalidTime(t))
            {
                t = t.AddHours(1);
            }
        }

        try
        {
            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(t, from, to), DateTimeKind.Unspecified);
        }
        catch (ArgumentException)
        {
            return time;
        }
    }

    /// <summary>
    /// "UTC", "UTC+9", "UTC−5", "UTC+5:30" for the offset in effect at a (wall-clock) time in that zone.
    /// </summary>
    public static string OffsetCaption(TimeZoneInfo zone, DateTime at)
    {
        var off = zone.GetUtcOffset(DateTime.SpecifyKind(at, DateTimeKind.Unspecified));
        if (off == TimeSpan.Zero)
        {
            return "UTC";
        }

        string sign = off < TimeSpan.Zero ? "−" : "+";
        off = off.Duration();
        return off.Minutes == 0 ? $"UTC{sign}{off.Hours}" : $"UTC{sign}{off.Hours}:{off.Minutes:00}";
    }

    /// <summary>
    /// A short name for a zone: its city / region from the display name ("Tokyo", "Pacific Time"), or the id.
    /// </summary>
    public static string ShortName(TimeZoneInfo zone)
    {
        if (zone.Equals(TimeZoneInfo.Utc))
        {
            return "UTC";
        }

        string n = zone.DisplayName;
        int p = n.IndexOf(')');
        if (n.StartsWith("(UTC", StringComparison.Ordinal) && p > 0)
        {
            n = n[(p + 1)..].Trim();
        }

        int comma = n.IndexOf(',');
        if (comma > 0)
        {
            n = n[..comma];
        }

        n = n.Replace(" (US & Canada)", "", StringComparison.Ordinal).Trim();
        return n.Length > 0 ? n : zone.Id;
    }

    /// <summary>
    /// Parses a ';'-separated list of zone ids (each optionally "id|caption"); unknown ids are skipped.
    /// </summary>
    public static IReadOnlyList<Entry> ParseList(string? list)
    {
        var result = new List<Entry>();
        if (string.IsNullOrWhiteSpace(list))
        {
            return result;
        }

        foreach (var raw in list.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = raw.Split('|', 2, StringSplitOptions.TrimEntries);
            if (Find(parts[0]) is not { } z)
            {
                continue;
            }

            result.Add(new Entry(parts[0], parts.Length > 1 && parts[1].Length > 0 ? parts[1] : ShortName(z), z));
        }

        return result;
    }

    /// <summary>
    /// Every zone on this computer, ordered by UTC offset then name.
    /// </summary>
    public static IReadOnlyList<TimeZoneInfo> All => s_all ??= [.. TimeZoneInfo
        .GetSystemTimeZones()
        .OrderBy(z => z.BaseUtcOffset)
        .ThenBy(z => z.DisplayName, StringComparer.CurrentCulture)];

    private static IReadOnlyList<TimeZoneInfo>? s_all;
}
