using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace XUI.Scheduling;

/// <summary>
/// A repeat pattern (the useful subset of iCalendar RRULE): every N days / weeks (on chosen weekdays) / months (on a
/// day number, or "the 2nd Tuesday", "the last Friday") / years, ending never, after a count, or on a date.
/// Converts to and from RRULE text (<see cref="ToString"/> / <see cref="Parse"/>) and describes itself in English.
/// </summary>
[TypeConverter(typeof(RecurrenceRuleConverter))]
public sealed class RecurrenceRule
{
    public RecurrenceFrequency Frequency { get; set; } = RecurrenceFrequency.Weekly;

    /// <summary>
    /// Every Nth day / week / month / year.
    /// </summary>
    public int Interval
    {
        get;
        set
        {
            field = Math.Max(1, value);
        }
    } = 1;

    /// <summary>
    /// Weekly: the days it happens on (None = the start's weekday). Daily: limits to these days. Monthly/yearly with WeekOfMonth: the weekday(s).
    /// </summary>
    public WeekDays Days
 { get; set; }

    /// <summary>
    /// Monthly / yearly: day of the month (0 = the start's day). Months without that day are skipped, as in iCalendar.
    /// </summary>
    public int DayOfMonth
    {
        get;
        set
        {
            field = Math.Clamp(value, 0, 31);
        }
    }

    /// <summary>
    /// Monthly / yearly: 1-4 = "first".."fourth", -1 = "last" weekday given by Days; 0 = use DayOfMonth.
    /// </summary>
    public int WeekOfMonth
    {
        get;
        set
        {
            field = value is >= -1 and <= 5 ? value : 0;
        }
    }

    /// <summary>
    /// Yearly: month (0 = the start's month).
    /// </summary>
    public int Month
    {
        get;
        set
        {
            field = Math.Clamp(value, 0, 12);
        }
    }

    /// <summary>
    /// Stop after this many occurrences (null = no limit).
    /// </summary>
    public int? Count
 { get; set; }

    /// <summary>
    /// Stop after this date, inclusive (null = no end).
    /// </summary>
    public DateTime? Until
 { get; set; }

    /// <summary>
    /// First day of the week for "every 2 weeks" counting (iCalendar WKST, default Monday).
    /// </summary>
    public DayOfWeek WeekStart { get; set; } = DayOfWeek.Monday;

    public RecurrenceRule Clone() => (RecurrenceRule)MemberwiseClone();

    public static RecurrenceRule Daily(int interval = 1) => new()
    {
        Frequency = RecurrenceFrequency.Daily,
        Interval = interval
    };

    public static RecurrenceRule Weekly(WeekDays days, int interval = 1) => new()
    {
        Frequency = RecurrenceFrequency.Weekly,
        Days = days,
        Interval = interval
    };

    public static RecurrenceRule Monthly(int dayOfMonth = 0, int interval = 1) => new()
    {
        Frequency = RecurrenceFrequency.Monthly,
        DayOfMonth = dayOfMonth,
        Interval = interval
    };

    /// <summary>
    /// "The <paramref name="week"/>th <paramref name="day"/> of every month" (week -1 = last).
    /// </summary>
    public static RecurrenceRule MonthlyByWeekday(int week, DayOfWeek day, int interval = 1) => new()
    {
        Frequency = RecurrenceFrequency.Monthly,
        WeekOfMonth = week,
        Days = ToFlag(day),
        Interval = interval
    };

    public static RecurrenceRule Yearly(int interval = 1) => new()
    {
        Frequency = RecurrenceFrequency.Yearly,
        Interval = interval
    };

    internal static WeekDays ToFlag(DayOfWeek d) => (WeekDays)(1 << (int)d);
    internal static bool Has(WeekDays days, DayOfWeek d) => (days & ToFlag(d)) != 0;

    private const int MaxIterations = 200_000;

    /// <summary>
    /// Occurrence start times of a series starting at <paramref name="seriesStart"/> that fall in [from, to),
    /// in order. Count and Until are measured from the series start.
    /// </summary>
    public IEnumerable<DateTime> Occurrences(DateTime seriesStart, DateTime from, DateTime to)
    {
        var time = seriesStart.TimeOfDay;
        int produced = 0;
        DateTime? until = Until?.Date.AddDays(1); // inclusive date
        foreach (var day in CandidateDays(seriesStart.Date))
        {
            var t = day + time;
            if (t < seriesStart)
            {
                continue;
            }

            if (until.HasValue && t >= until.Value)
            {
                yield break;
            }

            if (Count.HasValue && produced >= Count.Value)
            {
                yield break;
            }

            produced++;
            if (t >= to)
            {
                yield break;
            }

            if (t >= from)
            {
                yield return t;
            }
        }
    }

    /// <summary>
    /// Candidate dates in order (unbounded; the caller stops).
    /// </summary>
    private IEnumerable<DateTime> CandidateDays(DateTime start)
    {
        int guard = 0;
        switch (Frequency)
        {
            case RecurrenceFrequency.Daily:
                for (var d = start; guard++ < MaxIterations && d.Year < 9999; d = d.AddDays(Interval))
                {
                    if (Days == WeekDays.None || Has(Days, d.DayOfWeek))
                    {
                        yield return d;
                    }
                }

                break;

            case RecurrenceFrequency.Weekly:
                {
                    var days = Days == WeekDays.None ? ToFlag(start.DayOfWeek) : Days;
                    var week = start.AddDays(-(((int)start.DayOfWeek - (int)WeekStart + 7) % 7));
                    for (; guard++ < MaxIterations && week.Year < 9999; week = week.AddDays(7 * Interval))
                    {
                        for (int i = 0; i < 7; i++)
                        {
                            var d = week.AddDays(i);
                            if (Has(days, d.DayOfWeek))
                            {
                                yield return d;
                            }
                        }
                    }

                    break;
                }

            case RecurrenceFrequency.Monthly:
            case RecurrenceFrequency.Yearly:
                {
                    bool yearly = Frequency == RecurrenceFrequency.Yearly;
                    int month = yearly && Month > 0 ? Month : start.Month;
                    var first = new DateTime(start.Year, yearly ? month : start.Month, 1);
                    for (int k = 0; guard++ < MaxIterations; k++)
                    {
                        var m = yearly ? first.AddYears(k * Interval) : first.AddMonths(k * Interval);
                        if (m.Year >= 9999)
                        {
                            yield break;
                        }

                        if (WeekOfMonth != 0 && Days != WeekDays.None)
                        {
                            foreach (var d in NthWeekdays(m, WeekOfMonth, Days))
                            {
                                yield return d;
                            }
                        }
                        else
                        {
                            int dom = DayOfMonth > 0 ? DayOfMonth : start.Day;
                            if (dom <= DateTime.DaysInMonth(m.Year, m.Month))
                            {
                                yield return new DateTime(m.Year, m.Month, dom);
                            }
                        }
                    }

                    break;
                }
        }
    }

    /// <summary>
    /// The nth (or last) occurrence of each chosen weekday in a month, in date order.
    /// </summary>
    private static IEnumerable<DateTime> NthWeekdays(DateTime month, int n, WeekDays days)
    {
        int dim = DateTime.DaysInMonth(month.Year, month.Month);
        var list = new List<DateTime>();
        for (int wd = 0; wd < 7; wd++)
        {
            if (!Has(days, (DayOfWeek)wd))
            {
                continue;
            }

            if (n > 0)
            {
                int firstDay = 1 + ((wd - (int)month.DayOfWeek + 7) % 7);
                int day = firstDay + (n - 1) * 7;
                if (day <= dim)
                {
                    list.Add(new DateTime(month.Year, month.Month, day));
                }
            }
            else
            {
                var last = new DateTime(month.Year, month.Month, dim);
                list.Add(last.AddDays(-(((int)last.DayOfWeek - wd + 7) % 7)));
            }
        }

        list.Sort();
        return list;
    }

    #region RRULE text

    private static readonly string[] s_dayCodes = ["SU", "MO", "TU", "WE", "TH", "FR", "SA"];

    /// <summary>
    /// The rule as iCalendar RRULE text, e.g. "FREQ=WEEKLY;INTERVAL=2;BYDAY=MO,WE;COUNT=10".
    /// </summary>
    public override string ToString()
    {
        var sb = new StringBuilder("FREQ=").Append(Frequency.ToString().ToUpperInvariant());
        if (Interval > 1)
        {
            sb.Append(";INTERVAL=").Append(Interval);
        }

        if (Days != WeekDays.None)
        {
            string prefix = WeekOfMonth != 0 && Frequency is RecurrenceFrequency.Monthly or RecurrenceFrequency.Yearly
                ? WeekOfMonth.ToString(CultureInfo.InvariantCulture)
                : "";
            sb
                .Append(";BYDAY=")
                .Append(string.Join(",", Enumerable.Range(0, 7).Where(i => Has(Days, (DayOfWeek)i)).Select(i => prefix + s_dayCodes[i])));
        }

        if (DayOfMonth > 0 && WeekOfMonth == 0)
        {
            sb.Append(";BYMONTHDAY=").Append(DayOfMonth);
        }

        if (Month > 0 && Frequency == RecurrenceFrequency.Yearly)
        {
            sb.Append(";BYMONTH=").Append(Month);
        }

        if (WeekStart != DayOfWeek.Monday)
        {
            sb.Append(";WKST=").Append(s_dayCodes[(int)WeekStart]);
        }

        if (Count.HasValue)
        {
            sb.Append(";COUNT=").Append(Count.Value);
        }
        else if (Until.HasValue)
        {
            sb.Append(";UNTIL=").Append(Until.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
        }

        return sb.ToString();
    }

    /// <summary>
    /// Parses RRULE text (with or without the "RRULE:" prefix). Unsupported parts are ignored.
    /// </summary>
    public static RecurrenceRule Parse(string text)
    {
        if (!TryParse(text, out var r))
        {
            throw new FormatException($"Not a recurrence rule: {text}");
        }

        return r!;
    }

    public static bool TryParse(string? text, out RecurrenceRule? rule)
    {
        rule = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        text = text.Trim();
        if (text.StartsWith("RRULE:", StringComparison.OrdinalIgnoreCase))
        {
            text = text[6..];
        }

        var r = new RecurrenceRule();
        bool freq = false;
        foreach (var part in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = part.IndexOf('=');
            if (eq <= 0)
            {
                continue;
            }

            string key = part[..eq].Trim().ToUpperInvariant();
            string val = part[(eq + 1)..].Trim().ToUpperInvariant();
            switch (key)
            {
                case "FREQ":
                    if (!Enum.TryParse<RecurrenceFrequency>(val, true, out var f))
                    {
                        return false;
                    }

                    r.Frequency = f;
                    freq = true;
                    break;
                case "INTERVAL" when int.TryParse(val, out int iv):
                    r.Interval = iv;
                    break;
                case "COUNT" when int.TryParse(val, out int cnt):
                    r.Count = Math.Max(1, cnt);
                    break;
                case "UNTIL":
                    r.Until = ParseDate(val);
                    break;
                case "BYMONTHDAY" when int.TryParse(val.Split(',')[0], out int dom) && dom > 0:
                    r.DayOfMonth = dom;
                    break;
                case "BYMONTH" when int.TryParse(val.Split(',')[0], out int mo):
                    r.Month = mo;
                    break;
                case "WKST" when Array.IndexOf(s_dayCodes, val) is int ws and >= 0:
                    r.WeekStart = (DayOfWeek)ws;
                    break;
                case "BYSETPOS" when int.TryParse(val, out int pos):
                    r.WeekOfMonth = pos;
                    break;
                case "BYDAY":
                    foreach (var d in val.Split(','))
                    {
                        var code = d.Length >= 2 ? d[^2..] : d;
                        int i = Array.IndexOf(s_dayCodes, code);
                        if (i < 0)
                        {
                            continue;
                        }

                        r.Days |= ToFlag((DayOfWeek)i);
                        if (d.Length > 2 && int.TryParse(d[..^2], out int n))
                        {
                            r.WeekOfMonth = n;
                        }
                    }

                    break;
            }
        }

        if (!freq)
        {
            return false;
        }

        rule = r;
        return true;
    }

    internal static DateTime? ParseDate(string v)
    {
        v = v.TrimEnd('Z');
        if (DateTime.TryParseExact(
            v,
            ["yyyyMMdd'T'HHmmss", "yyyyMMdd'T'HHmm", "yyyyMMdd"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var d))
        {
            return d;
        }

        return null;
    }

    #endregion

    /// <summary>
    /// Plain-English summary, e.g. "Every 2 weeks on Monday and Wednesday, 10 times".
    /// </summary>
    public string Describe(DateTime? seriesStart = null)
    {
        var ci = CultureInfo.CurrentCulture.DateTimeFormat;
        string unit = Frequency switch
        {
            RecurrenceFrequency.Daily => "day",
            RecurrenceFrequency.Weekly => "week",
            RecurrenceFrequency.Monthly => "month",
            _ => "year"
        };
        var sb = new StringBuilder(Interval == 1
            ? (Frequency == RecurrenceFrequency.Daily && Days == WeekDays.WorkDays ? "Every weekday" : $"Every {unit}")
            : $"Every {Interval} {unit}s");
        string DayList(WeekDays days)
        {
            var names = Enumerable
                .Range(0, 7)
                .Select(i => (DayOfWeek)(((int)ci.FirstDayOfWeek + i) % 7))
                .Where(d => Has(days, d))
                .Select(d => ci.GetDayName(d))
                .ToList();
            return names.Count <= 1 ? string.Concat(names) : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
        }

        string Ordinal(int n) => n switch
        {
            1 => "first",
            2 => "second",
            3 => "third",
            4 => "fourth",
            5 => "fifth",
            _ => "last"
        };
        switch (Frequency)
        {
            case RecurrenceFrequency.Daily when Days != WeekDays.None && Days != WeekDays.WorkDays:
                sb.Append(" on ").Append(DayList(Days));
                break;
            case RecurrenceFrequency.Weekly:
                sb
                    .Append(" on ")
                    .Append(DayList(Days == WeekDays.None && seriesStart.HasValue ? ToFlag(seriesStart.Value.DayOfWeek) : Days));
                break;
            case RecurrenceFrequency.Monthly or RecurrenceFrequency.Yearly:
                {
                    string month = Frequency == RecurrenceFrequency.Yearly
                        ? " of " + ci.GetMonthName(Month > 0 ? Month : seriesStart?.Month ?? 1)
                        : "";
                    if (WeekOfMonth != 0 && Days != WeekDays.None)
                    {
                        sb.Append(" on the ").Append(Ordinal(WeekOfMonth)).Append(' ').Append(DayList(Days)).Append(month);
                    }
                    else
                    {
                        int dom = DayOfMonth > 0 ? DayOfMonth : seriesStart?.Day ?? 1;
                        sb.Append(" on day ").Append(dom).Append(month);
                    }

                    break;
                }
        }

        if (Count.HasValue)
        {
            sb.Append(", ").Append(Count.Value == 1 ? "once" : $"{Count.Value} times");
        }
        else if (Until.HasValue)
        {
            sb.Append(", until ").Append(Until.Value.ToString("d", CultureInfo.CurrentCulture));
        }

        return sb.ToString();
    }
}
