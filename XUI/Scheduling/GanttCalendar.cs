using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// Working days and holidays used to turn durations into dates.
/// </summary>
[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed partial class GanttCalendar
{
    private WeekDays _workDays = WeekDays.WorkDays;
    internal Action? Changed;

    [DefaultValue(WeekDays.WorkDays)]
    public WeekDays WorkDays
    {
        get => _workDays;
        set
        {
            _workDays = value == WeekDays.None ? WeekDays.WorkDays : value;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Non-working dates (public holidays, shutdowns). Call <see cref="XGantt.Reschedule"/> after editing.
    /// </summary>
    [Browsable(false)]
    public HashSet<DateTime> Holidays { get; } = [];

    public bool IsWorkDay(DateTime d) => RecurrenceRule.Has(_workDays, d.DayOfWeek) && !Holidays.Contains(d.Date);

    /// <summary>
    /// The date itself when it is a working day, otherwise the next working day.
    /// </summary>
    public DateTime NextWorkDay(DateTime d)
    {
        d = d.Date;
        for (int guard = 0; guard < 3660 && !IsWorkDay(d); guard++)
        {
            d = d.AddDays(1);
        }

        return d;
    }

    /// <summary>
    /// Moves a day boundary by <paramref name="days"/> working days (backwards when negative).
    /// </summary>
    public DateTime AddWorkDays(DateTime d, int days)
    {
        d = d.Date;
        if (days > 0)
        {
            for (int i = 0; i < days; i++)
            {
                d = NextWorkDay(d);
                d = d.AddDays(1);
            }
        }
        else
        {
            for (int i = 0; i < -days; i++)
            {
                d = d.AddDays(-1);
                for (int guard = 0; guard < 3660 && !IsWorkDay(d); guard++)
                {
                    d = d.AddDays(-1);
                }
            }
        }

        return d;
    }

    /// <summary>
    /// End (exclusive) of a task starting on <paramref name="start"/> lasting <paramref name="duration"/> working days.
    /// </summary>
    public DateTime EndOf(DateTime start, int duration) => duration <= 0 ? start.Date : AddWorkDays(NextWorkDay(start), duration);

    /// <summary>
    /// Start of a task that must end (exclusive) on <paramref name="end"/>.
    /// </summary>
    public DateTime StartFor(DateTime end, int duration) => duration <= 0 ? end.Date : AddWorkDays(end, -duration);

    /// <summary>
    /// Working days in [from, to) — negative when <paramref name="to"/> is earlier.
    /// </summary>
    public int WorkDaysBetween(DateTime from, DateTime to)
    {
        from = from.Date;
        to = to.Date;
        if (to < from)
        {
            return -WorkDaysBetween(to, from);
        }

        int n = 0;
        for (var d = from; d < to; d = d.AddDays(1))
        {
            if (IsWorkDay(d))
            {
                n++;
            }
        }

        return n;
    }
}
