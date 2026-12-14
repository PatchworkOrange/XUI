using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// A task of <see cref="XGantt"/>. Durations are in working days of the chart's <see cref="GanttCalendar"/>;
/// a duration of 0 is a milestone. A task with <see cref="Children"/> is a summary: its dates and progress are
/// rolled up from them.
/// </summary>
[TypeConverter(typeof(ExpandableObjectConverter))]
public partial class GanttTask
{
    private string _name = "";
    private string _notes = "";
    private DateTime _start = DateTime.Today;
    private int _duration = 1;
    private int _progress;
    private int _color = -1;
    private bool _expanded = true;
    private bool _manual;
    private DateTime? _constraint;
    private DateTime? _baseStart;
    private DateTime? _baseEnd;

    public GanttTask() => Children = new GanttTaskCollection(this);

    public GanttTask(string name, DateTime start, int duration) : this()
    {
        _name = name ?? "";
        _start = start.Date;
        _duration = Math.Max(0, duration);
    }

    internal XGantt? Owner
 { get; set; }

    /// <summary>
    /// The summary task this one belongs to (null at the top level).
    /// </summary>
    [Browsable(false)]
    public GanttTask? Parent
 { get; internal set; }

    private void Changed(bool reschedule = true) => Owner?.OnTaskChanged(this, reschedule);

    public string Name
    {
        get => _name;
        set
        {
            _name = value ?? "";
            Changed(false);
        }
    }

    public string Notes
    {
        get => _notes;
        set
        {
            _notes = value ?? "";
            Changed(false);
        }
    }

    /// <summary>
    /// First day of the task. Auto-scheduled tasks with predecessors are moved by the scheduling engine.
    /// </summary>
    public DateTime Start
    {
        get => _start;
        set
        {
            _start = value.Date;
            Changed();
        }
    }

    /// <summary>
    /// Working days; 0 makes a milestone. Ignored for summary tasks (rolled up from the children).
    /// </summary>
    public int Duration
    {
        get => _duration;
        set
        {
            _duration = Math.Max(0, value);
            TrimSplits();
            Changed();
        }
    }

    /// <summary>
    /// Percent complete, 0 – 100.
    /// </summary>
    public int Progress
    {
        get => _progress;
        set
        {
            _progress = Math.Clamp(value, 0, 100);
            Changed(false);
        }
    }

    /// <summary>
    /// Chart palette slot (0-7) for the bar; -1 uses the chart's default bar color.
    /// </summary>
    public int ColorSlot
    {
        get => _color;
        set
        {
            _color = Math.Clamp(value, -1, 7);
            Changed(false);
        }
    }

    /// <summary>
    /// Manually scheduled tasks keep their start whatever their predecessors do.
    /// </summary>
    public bool Manual
    {
        get => _manual;
        set
        {
            _manual = value;
            Changed();
        }
    }

    /// <summary>
    /// "Start no earlier than": set when a linked task is dragged or its start typed, so the move sticks.
    /// </summary>
    public DateTime? StartConstraint
    {
        get => _constraint;
        set
        {
            _constraint = value?.Date;
            Changed();
        }
    }

    public DateTime? BaselineStart
    {
        get => _baseStart;
        set
        {
            _baseStart = value;
            Changed(false);
        }
    }

    /// <summary>
    /// End (exclusive) of the saved baseline.
    /// </summary>
    public DateTime? BaselineEnd
    {
        get => _baseEnd;
        set
        {
            _baseEnd = value;
            Changed(false);
        }
    }

    public bool Expanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value)
            {
                return;
            }

            _expanded = value;
            Owner?.OnTasksChanged(false);
        }
    }

    [Browsable(false)]
    public List<GanttResource> Resources { get; } = [];

    [Browsable(false)]
    public GanttTaskCollection Children
 { get; }

    [Browsable(false)]
    public bool IsSummary => Children.Count > 0;

    [Browsable(false)]
    public bool IsMilestone => !IsSummary && _duration == 0;

    public object? Tag
 { get; set; }

    /// <summary>
    /// End of the task, exclusive (the day after its last working day; equals Start for a milestone).
    /// </summary>
    [Browsable(false)]
    public DateTime End { get; internal set; } = DateTime.Today.AddDays(1);

    /// <summary>
    /// Last day of the task (inclusive), as shown in the Finish column.
    /// </summary>
    [Browsable(false)]
    public DateTime Finish => IsMilestone ? Start : End.AddDays(-1);

    /// <summary>
    /// Working days the task can slip without delaying the project (set by the engine).
    /// </summary>
    [Browsable(false)]
    public int TotalSlack
 { get; internal set; }

    [Browsable(false)]
    public bool IsCritical
 { get; internal set; }

    /// <summary>
    /// One of the task's resources has more work than its <see cref="GanttResource.MaxUnits"/> on a day of this task.
    /// </summary>
    [Browsable(false)]
    public bool IsOverallocated
 { get; internal set; }

    /// <summary>
    /// Outline number such as "2.1.3".
    /// </summary>
    [Browsable(false)]
    public string Wbs { get; internal set; } = "";

    /// <summary>
    /// Row number in the full outline (1-based), used by the Predecessors column.
    /// </summary>
    [Browsable(false)]
    public int Id
 { get; internal set; }

    [Browsable(false)]
    public int Level
    {
        get
        {
            int l = 0;
            for (var p = Parent; p != null; p = p.Parent)
            {
                l++;
            }

            return l;
        }
    }

    /// <summary>
    /// All descendants, depth first.
    /// </summary>
    public IEnumerable<GanttTask> Descendants()
    {
        foreach (var c in Children)
        {
            yield return c;
            foreach (var d in c.Descendants())
            {
                yield return d;
            }
        }
    }

    public bool IsAncestorOf(GanttTask t)
    {
        for (var p = t.Parent; p != null; p = p.Parent)
        {
            if (p == this)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Copies the current dates to the baseline.
    /// </summary>
    public void SetBaseline()
    {
        _baseStart = Start;
        _baseEnd = IsMilestone ? Start : End;
        Changed(false);
    }

    internal void SetComputed(DateTime start, DateTime end)
    {
        _start = start;
        End = end;
    }

    internal void SetDurationSilently(int d) => _duration = Math.Max(0, d);
    internal void SetProgressSilently(int p) => _progress = Math.Clamp(p, 0, 100);
    internal void SetConstraintSilently(DateTime? d) => _constraint = d?.Date;
    internal void SetExpandedSilently() => _expanded = true;

    internal void SetNameSilently(string name, string notes)
    {
        _name = name;
        _notes = notes;
    }

    internal void SetMiscSilently(int color, bool manual, bool expanded, DateTime? baseStart, DateTime? baseEnd)
    {
        _color = color;
        _manual = manual;
        _expanded = expanded;
        _baseStart = baseStart;
        _baseEnd = baseEnd;
    }

    public override string ToString() => _name;
}
