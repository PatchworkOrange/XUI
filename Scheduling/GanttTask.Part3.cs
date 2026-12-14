using System.ComponentModel;
using System.Globalization;

namespace XUI.Scheduling;

public partial class GanttTask
{
    /// <summary>
    /// Baselines 0 – 10, like Microsoft Project (baseline 0 is <see cref="BaselineStart"/> / <see cref="BaselineEnd"/>).
    /// </summary>
    public const int BaselineCount = 11;

    private readonly List<GanttSplit> _splits = [];
    private readonly DateTime?[] _extraBaseStart = new DateTime?[BaselineCount];
    private readonly DateTime?[] _extraBaseEnd = new DateTime?[BaselineCount];
    private readonly Dictionary<GanttResource, int> _units = [];
    private GanttCalendar? _calendar;
    private bool _effortDriven;
    private List<(DateTime Start, DateTime End)> _segments = [];

    // ---- split tasks ----

    /// <summary>
    /// Interruptions, in order of <see cref="GanttSplit.After"/>. Empty for an ordinary task.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<GanttSplit> Splits => _splits;

    [Browsable(false)]
    public bool IsSplit => _splits.Count > 0 && !IsSummary && !IsMilestone;

    /// <summary>
    /// Working days of pause inside the task.
    /// </summary>
    [Browsable(false)]
    public int SplitDays => IsSplit ? _splits.Sum(s => s.Length) : 0;

    /// <summary>
    /// Working days from start to end including pauses (Duration + <see cref="SplitDays"/>).
    /// </summary>
    [Browsable(false)]
    public int Span => Duration + SplitDays;

    /// <summary>
    /// The task's working parts with exclusive ends (one part for an ordinary task). Set by the scheduling engine, so read
    /// it after the chart has rescheduled.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<(DateTime Start, DateTime End)> Segments => _segments.Count > 0 ? _segments : [(Start, End)];

    /// <summary>
    /// Pauses the task after <paramref name="afterWorkDays"/> days of work for <paramref name="length"/> working days.
    /// Splitting where a pause already starts lengthens it. Returns false when the point isn't inside the task.
    /// </summary>
    public bool Split(int afterWorkDays, int length = 1)
    {
        if (IsSummary || afterWorkDays <= 0 || afterWorkDays >= Duration || length <= 0)
        {
            return false;
        }

        int i = _splits.FindIndex(s => s.After == afterWorkDays);
        if (i >= 0)
        {
            _splits[i] = _splits[i] with
            {
                Length = _splits[i].Length + length
            };
        }
        else
        {
            _splits.Add(new GanttSplit(afterWorkDays, length));
            _splits.Sort((a, b) => a.After.CompareTo(b.After));
        }

        Changed();
        return true;
    }

    /// <summary>
    /// Changes a pause's length (0 removes it, joining the parts).
    /// </summary>
    public void SetSplitLength(int index, int length)
    {
        if (index < 0 || index >= _splits.Count)
        {
            return;
        }

        if (length <= 0)
        {
            _splits.RemoveAt(index);
        }
        else
        {
            _splits[index] = _splits[index] with
            {
                Length = length
            };
        }

        Changed();
    }

    public void RemoveSplit(int index) => SetSplitLength(index, 0);

    /// <summary>
    /// Joins all the parts back into one bar.
    /// </summary>
    public void ClearSplits()
    {
        if (_splits.Count == 0)
        {
            return;
        }

        _splits.Clear();
        Changed();
    }

    // ---- baselines 0..10 ----

    /// <summary>
    /// Start of baseline <paramref name="index"/> (0 – 10), or null when it was never saved.
    /// </summary>
    public DateTime? GetBaselineStart(int index) => index == 0 ? BaselineStart : InRange(index) ? _extraBaseStart[index] : null;

    /// <summary>
    /// End (exclusive) of baseline <paramref name="index"/>.
    /// </summary>
    public DateTime? GetBaselineEnd(int index) => index == 0 ? BaselineEnd : InRange(index) ? _extraBaseEnd[index] : null;

    /// <summary>
    /// Copies the current dates into baseline <paramref name="index"/> (0 – 10).
    /// </summary>
    public void SetBaseline(int index)
    {
        if (index == 0)
        {
            SetBaseline();
            return;
        }

        if (!InRange(index))
        {
            return;
        }

        _extraBaseStart[index] = Start;
        _extraBaseEnd[index] = IsMilestone ? Start : End;
        Changed(false);
    }

    /// <summary>
    /// Sets baseline <paramref name="index"/> to given dates (null clears it).
    /// </summary>
    public void SetBaselineDates(int index, DateTime? start, DateTime? end)
    {
        if (index == 0)
        {
            BaselineStart = start;
            BaselineEnd = end;
            return;
        }

        if (!InRange(index))
        {
            return;
        }

        _extraBaseStart[index] = start?.Date;
        _extraBaseEnd[index] = start == null ? null : (end ?? start)?.Date;
        Changed(false);
    }

    public void ClearBaseline(int index) => SetBaselineDates(index, null, null);

    private static bool InRange(int index) => index is >= 0 and < BaselineCount;

    // ---- calendar ----

    /// <summary>
    /// The task's own working days (a crew that works weekends, a 24/7 machine); null uses the chart's calendar.
    /// Lags between tasks still count in the chart's calendar.
    /// </summary>
    [Browsable(false), DefaultValue(null)]
    public GanttCalendar? Calendar
    {
        get => _calendar;
        set
        {
            _calendar = value;
            Changed();
        }
    }

    // ---- assignments and effort ----

    /// <summary>
    /// When on, the task's work stays the same as resources are assigned or removed (or their units change): two people
    /// finish a 10-day task in 5 days. When off (default), the duration stays and the work changes.
    /// </summary>
    public bool EffortDriven
    {
        get => _effortDriven;
        set
        {
            _effortDriven = value;
            Changed(false);
        }
    }

    /// <summary>
    /// A resource's share of its time on this task, in percent (100 when assigned with no units set).
    /// </summary>
    public int GetUnits(GanttResource resource) => Resources.Contains(resource) ? _units.GetValueOrDefault(resource, 100) : 0;

    /// <summary>
    /// Sum of the assigned units in percent (100 when nobody is assigned, so Work = Duration).
    /// </summary>
    [Browsable(false)]
    public int TotalUnits => Resources.Count == 0 ? 100 : Math.Max(1, Resources.Sum(r => _units.GetValueOrDefault(r, 100)));

    /// <summary>
    /// Person-days of work: Duration × total units. Setting it changes the duration to fit the assigned units.
    /// </summary>
    [Browsable(false)]
    public double Work
    {
        get => IsSummary ? Children.Sum(c => c.Work) : Duration * TotalUnits / 100.0;
        set
        {
            if (!IsSummary)
            {
                Duration = Math.Max(value > 0 ? 1 : 0, (int)Math.Round(value * 100 / TotalUnits));
            }
        }
    }

    /// <summary>
    /// Assigns a resource at <paramref name="units"/> percent (50 = half time), or changes its units. Effort-driven tasks
    /// keep their work, so the duration changes.
    /// </summary>
    public void Assign(GanttResource resource, int units = 100)
    {
        units = Math.Clamp(units, 1, 1000);
        bool keepWork = _effortDriven && Resources.Count > 0 && Duration > 0;
        double work = Work;
        if (!Resources.Contains(resource))
        {
            Resources.Add(resource);
        }

        if (units == 100)
        {
            _units.Remove(resource);
        }
        else
        {
            _units[resource] = units;
        }

        if (keepWork)
        {
            SetDurationForWork(work);
        }

        Changed();
    }

    /// <summary>
    /// Removes a resource from the task (effort-driven tasks lengthen to keep their work).
    /// </summary>
    public bool Unassign(GanttResource resource)
    {
        if (!Resources.Contains(resource))
        {
            return false;
        }

        bool keepWork = _effortDriven && Resources.Count > 1 && Duration > 0;
        double work = Work;
        Resources.Remove(resource);
        _units.Remove(resource);
        if (keepWork)
        {
            SetDurationForWork(work);
        }

        Changed();
        return true;
    }

    private void SetDurationForWork(double work)
    {
        SetDurationSilently(Math.Max(1, (int)Math.Round(work * 100 / TotalUnits)));
        TrimSplits();
    }

    /// <summary>
    /// "Jack Blades, Kelly Keagy [50%]" — the Resources column text.
    /// </summary>
    [Browsable(false)]
    public string ResourceText => string.Join(", ", Resources.Select(r => GetUnits(r) == 100 ? r.Name : $"{r.Name} [{GetUnits(r)}%]"));

    // ---- engine / undo plumbing ----

    internal void SetSegments(List<(DateTime Start, DateTime End)> segments) => _segments = segments;

    /// <summary>
    /// Splits beyond the duration no longer fall inside the task.
    /// </summary>
    internal void TrimSplits() => _splits.RemoveAll(s => s.After >= Duration);

    internal Extra CaptureExtra() => new([.. _splits], (DateTime?[])_extraBaseStart.Clone(), (DateTime?[])_extraBaseEnd.Clone(),
        [.. _units.Select(kv => (kv.Key, kv.Value))], _calendar, _effortDriven);

    internal void RestoreExtra(Extra x)
    {
        _splits.Clear();
        _splits.AddRange(x.Splits);
        Array.Copy(x.BaseStart, _extraBaseStart, BaselineCount);
        Array.Copy(x.BaseEnd, _extraBaseEnd, BaselineCount);
        _units.Clear();
        foreach (var (r, u) in x.Units)
        {
            _units[r] = u;
        }

        _calendar = x.Calendar;
        _effortDriven = x.EffortDriven;
    }

    internal void SetUnitsSilently(GanttResource r, int units)
    {
        if (units == 100)
        {
            _units.Remove(r);
        }
        else
        {
            _units[r] = Math.Clamp(units, 1, 1000);
        }
    }

    internal void SetSplitsSilently(IEnumerable<GanttSplit> splits)
    {
        _splits.Clear();
        _splits.AddRange(splits.Where(s => s.After > 0 && s.Length > 0).OrderBy(s => s.After));
    }

    internal void SetCalendarSilently(GanttCalendar? c) => _calendar = c;
    internal void SetEffortDrivenSilently(bool on) => _effortDriven = on;

    internal void SetExtraBaselineSilently(int index, DateTime? start, DateTime? end)
    {
        if (index is > 0 and < BaselineCount)
        {
            _extraBaseStart[index] = start;
            _extraBaseEnd[index] = end;
        }
    }

    /// <summary>
    /// "3/2, 7/1" — splits as text (after/length pairs), used for persistence.
    /// </summary>
    internal string SplitsText => string.Join(
        ", ",
        _splits.Select(s => string.Create(CultureInfo.InvariantCulture, $"{s.After}/{s.Length}")));

    internal static List<GanttSplit> ParseSplits(string? text)
    {
        var list = new List<GanttSplit>();
        foreach (var part in (text ?? "").Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (part.Split('/') is [var a, var l]
                && int.TryParse(a, NumberStyles.Integer, CultureInfo.InvariantCulture, out int after)
                && int.TryParse(l, NumberStyles.Integer, CultureInfo.InvariantCulture, out int len))
            {
                list.Add(new GanttSplit(after, len));
            }
        }

        return list;
    }
}
