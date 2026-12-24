using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Scheduling;

/// <summary>
/// Gantt chart with a task list: summary tasks, milestones, four link types with lag, auto-scheduling on a working
/// calendar (live while dragging), critical path and slack, baselines, progress, resources, drag to move / resize /
/// set progress / link, inline editing of every column (including "3FS+2d" predecessor text), indent / outdent,
/// continuous zoom from days to years, and a today line.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(TaskChanged)), DefaultProperty(nameof(Zoom))]
[Designer("XUI.Design.XGanttDesigner, XUI")]
[Design.SmartTag(nameof(Zoom), nameof(Columns), nameof(GridWidth), nameof(RowHeight), nameof(BarLabel), nameof(ShowCriticalPath), nameof(ShowBaseline), nameof(ShownBaseline), nameof(ShowToday), nameof(ShowResourceUsage), nameof(ShowGrid), nameof(AllowEdit))]
[Docking(DockingBehavior.Ask)]
[Description("Project Gantt chart with task list, dependencies, auto-scheduling, critical path and baselines.")]
public partial class XGantt : XControl
{
    private readonly List<GanttDependency> _deps = [];
    private float _dayWidth = 14;
    private int _rowHeight = 30;
    private int _gridWidth = 470;
    private GanttColumns _columns = GanttColumns.Default;
    private GanttBarLabel _barLabel = GanttBarLabel.Resources;
    private bool _showCritical;
    private bool _showBaseline;
    private bool _showToday = true;
    private bool _showGrid = true;
    private bool _allowEdit = true;
    private bool _showWeekends = true;
    private DateTime _viewStart = DateTime.Today.AddDays(-7);
    private bool _viewInit;
    private int _scrollY;
    private int _updating;

    private readonly XScrollBar _vbar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private readonly XScrollBar _hbar = new() { Orientation = Orientation.Horizontal };

    private readonly XScrollBar _gbar = new()
    {
        Orientation = Orientation.Horizontal,
        Visible = false
    };

    private int _gridScrollX;
    private readonly Dictionary<GanttColumns, int> _colWidths = [];
    private XToolTip? _tip;
    private object? _tipKey;

    public XGantt()
    {
        Tasks = new GanttTaskCollection(this);
        Calendar.Changed = Reschedule;
        SetStyle(ControlStyles.Selectable, true);
        _vbar.Scroll += (_, _) => SetScrollY(_vbar.Value);
        _hbar.Scroll += (_, _) => SetScrollX(_hbar.Value);
        _gbar.Scroll += (_, _) => SetGridScroll(_gbar.Value);
        _vbar.Cursor = _hbar.Cursor = _gbar.Cursor = Cursors.Default;
        Controls.Add(_gbar);
        Controls.Add(_vbar);
        Controls.Add(_hbar);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(900, 460);

    #region Events

    public event EventHandler<GanttTaskEventArgs>? TaskClick;

    /// <summary>
    /// Double-click on a bar or row; cancel to stop the name editor from opening.
    /// </summary>
    public event EventHandler<GanttTaskCancelEventArgs>? TaskDoubleClick;

    public event EventHandler<GanttTaskChangingEventArgs>? TaskChanging;
    public event EventHandler<GanttTaskEventArgs>? TaskChanged;
    public event EventHandler<GanttTaskCancelEventArgs>? TaskAdding;
    public event EventHandler<GanttTaskEventArgs>? TaskAdded;
    public event EventHandler<GanttTaskCancelEventArgs>? TaskDeleting;
    public event EventHandler<GanttDependencyEventArgs>? DependencyAdding;
    public event EventHandler<GanttDependencyEventArgs>? DependencyAdded;
    public event EventHandler<GanttDependencyEventArgs>? DependencyRemoved;
    public event EventHandler<GanttTaskFormattingEventArgs>? TaskFormatting;
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// The scheduling engine ran (dates, slack or the critical path may have changed).
    /// </summary>
    public event EventHandler? Rescheduled;

    #endregion

    #region Properties

    /// <summary>
    /// Top-level tasks; summary tasks hold theirs in <see cref="GanttTask.Children"/>.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public GanttTaskCollection Tasks { get; }

    [Browsable(false)]
    public IReadOnlyList<GanttDependency> Dependencies => _deps;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Collection<GanttResource> Resources { get; } = [];

    [Category("Behavior"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Description("Working days and holidays.")]
    public GanttCalendar Calendar { get; } = new();

    /// <summary>
    /// Logical pixels per day; Ctrl+wheel changes it continuously and the time scale follows.
    /// </summary>
    [Category("Layout"), DefaultValue(14f), Description("Width of one day in 96-DPI pixels (0.4 – 120).")]
    public float DayWidth
    {
        get => _dayWidth;
        set
        {
            value = Math.Clamp(value, 0.4f, 120f);
            if (_dayWidth == value)
            {
                return;
            }

            _dayWidth = value;
            Relayout();
        }
    }

    private static readonly float[] s_zoomWidths = [40f, 14f, 4.5f, 1.6f, 0.6f];

    [Category("Appearance"), DefaultValue(GanttZoom.Weeks), Description("Days, Weeks, Months, Quarters or Years.")]
    public GanttZoom Zoom
    {
        get
        {
            int best = 0;
            for (int i = 1; i < s_zoomWidths.Length; i++)
            {
                if (Math.Abs(Math.Log(s_zoomWidths[i] / _dayWidth)) < Math.Abs(Math.Log(s_zoomWidths[best] / _dayWidth)))
                {
                    best = i;
                }
            }

            return (GanttZoom)best;
        }
        set
        {
            if (_viewInit && IsHandleCreated)
            {
                ZoomAround(s_zoomWidths[(int)value], null);
            }
            else
            {
                DayWidth = s_zoomWidths[(int)value];
            }
        }
    }

    [Category("Layout"), DefaultValue(30), Description("Row height (96-DPI pixels).")]
    public int RowHeight
    {
        get => _rowHeight;
        set
        {
            _rowHeight = Math.Clamp(value, 18, 80);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(470), Description("Width of the task list (96-DPI pixels); drag the splitter to change it.")]
    public int GridWidth
    {
        get => _gridWidth;
        set
        {
            _gridWidth = Math.Clamp(value, 60, 2000);
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(GanttColumns.Default), Editor("System.ComponentModel.Design.FlagsEnumEditor", typeof(System.Drawing.Design.UITypeEditor))]
    public GanttColumns Columns
    {
        get => _columns;
        set
        {
            _columns = value == GanttColumns.None ? GanttColumns.Name : value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Shows the task list to the left of the chart.")]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(GanttBarLabel.Resources)]
    public GanttBarLabel BarLabel
    {
        get => _barLabel;
        set
        {
            _barLabel = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Colors the tasks and links that drive the project's finish.")]
    public bool ShowCriticalPath
    {
        get => _showCritical;
        set
        {
            _showCritical = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Draws each task's saved baseline under its bar.")]
    public bool ShowBaseline
    {
        get => _showBaseline;
        set
        {
            _showBaseline = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowToday
    {
        get => _showToday;
        set
        {
            _showToday = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Shades non-working days and holidays.")]
    public bool ShowNonWorkingDays
    {
        get => _showWeekends;
        set
        {
            _showWeekends = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Drag bars, draw links, edit cells, add / delete / indent tasks.")]
    public bool AllowEdit
    {
        get => _allowEdit;
        set
        {
            _allowEdit = value;
            if (!value)
            {
                CancelEdit();
            }
        }
    }

    /// <summary>
    /// Date at the left edge of the chart.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime ViewStart
    {
        get => _viewStart;
        set
        {
            _viewStart = value;
            _viewInit = true;
            Relayout();
        }
    }

    /// <summary>
    /// Earliest start of all tasks (today when empty).
    /// </summary>
    [Browsable(false)]
    public DateTime ProjectStart => AllTasks.Count == 0 ? DateTime.Today : AllTasks.Min(t => t.Start);

    /// <summary>
    /// Latest end (exclusive) of all tasks.
    /// </summary>
    [Browsable(false)]
    public DateTime ProjectEnd => AllTasks.Count == 0 ? DateTime.Today : AllTasks.Max(t => t.IsMilestone ? t.Start.AddDays(1) : t.End);

    #endregion

    #region Data

    private List<GanttTask> _all = [];

    /// <summary>
    /// Every task of the outline, depth first.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<GanttTask> AllTasks => _all;

    /// <summary>
    /// Batch changes: scheduling and layout wait for <see cref="EndUpdate"/>.
    /// </summary>
    public void BeginUpdate() => _updating++;

    public void EndUpdate()
    {
        if (_updating > 0 && --_updating == 0)
        {
            Reschedule();
        }
    }

    internal void OnTaskChanged(GanttTask t, bool reschedule)
    {
        if (_updating > 0 || _engineBusy)
        {
            return;
        }

        if (reschedule)
        {
            Reschedule();
        }
        else
        {
            Relayout();
        }
    }

    internal void OnTasksChanged(bool reschedule)
    {
        if (_updating > 0)
        {
            return;
        }

        if (reschedule)
        {
            Reschedule();
        }
        else
        {
            RebuildRows();
            Relayout();
        }
    }

    internal void OnTaskRemoved(GanttTask? t)
    {
        if (_moving)
        {
            return;
        }

        var gone = t == null ? null : new HashSet<GanttTask>(t.Descendants().Prepend(t));
        int before = _deps.Count;
        var removed = _deps.Where(d => gone == null || gone.Contains(d.Predecessor) || gone.Contains(d.Successor)).ToList();
        foreach (var d in removed)
        {
            _deps.Remove(d);
        }

        if (gone == null)
        {
            _selection.Clear();
        }
        else
        {
            _selection.RemoveAll(gone.Contains);
        }

        if (_focused != null && (gone == null || gone.Contains(_focused)))
        {
            _focused = _selection.LastOrDefault();
        }

        if (_selLink != null && !_deps.Contains(_selLink))
        {
            _selLink = null;
        }

        foreach (var d in removed)
        {
            DependencyRemoved?.Invoke(this, new GanttDependencyEventArgs(d));
        }

        if (_updating == 0)
        {
            Reschedule();
        }

        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool _engineBusy;

    /// <summary>
    /// Runs the scheduling engine (dates, roll-ups, slack, critical path) and redraws.
    /// </summary>
    public void Reschedule()
    {
        if (_updating > 0 || _engineBusy)
        {
            return;
        }

        _engineBusy = true;
        try
        {
            GanttEngine.Schedule(Tasks, _deps, Calendar);
        }
        finally
        {
            _engineBusy = false;
        }

        _all = GanttEngine.Flatten(Tasks);
        ComputeLoads();
        RebuildRows();
        Relayout();
        Rescheduled?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Links two tasks (raising DependencyAdding / Added). Returns null when the link would be a loop, joins a summary
    /// task, duplicates an existing link (whose type and lag are updated instead) or is cancelled.
    /// </summary>
    public GanttDependency? AddDependency(
        GanttTask predecessor,
        GanttTask successor,
        GanttLinkType type = GanttLinkType.FinishToStart,
        int lag = 0)
    {
        using var undo = Undoable("Link");
        if (predecessor.IsSummary || successor.IsSummary)
        {
            return null;
        }

        var existing = _deps.FirstOrDefault(d => d.Predecessor == predecessor && d.Successor == successor);
        if (existing != null)
        {
            existing.Type = type;
            existing.Lag = lag;
            Reschedule();
            return existing;
        }

        if (GanttEngine.WouldCycle(_deps, predecessor, successor))
        {
            return null;
        }

        var dep = new GanttDependency(predecessor, successor, type, lag);
        var args = new GanttDependencyEventArgs(dep);
        DependencyAdding?.Invoke(this, args);
        if (args.Cancel)
        {
            return null;
        }

        _deps.Add(dep);
        Reschedule();
        DependencyAdded?.Invoke(this, new GanttDependencyEventArgs(dep));
        return dep;
    }

    public bool RemoveDependency(GanttDependency dep)
    {
        using var undo = Undoable("Delete link");
        if (!_deps.Remove(dep))
        {
            return false;
        }

        if (_selLink == dep)
        {
            _selLink = null;
        }

        Reschedule();
        DependencyRemoved?.Invoke(this, new GanttDependencyEventArgs(dep));
        return true;
    }

    /// <summary>
    /// Changes a link's type and lag.
    /// </summary>
    public void SetDependency(GanttDependency dep, GanttLinkType type, int lag)
    {
        using var undo = Undoable("Change link");
        dep.Type = type;
        dep.Lag = lag;
        Reschedule();
    }

    /// <summary>
    /// Removes every link of the task (as predecessor and successor).
    /// </summary>
    public void Unlink(GanttTask t)
    {
        using var undo = Undoable("Unlink");
        foreach (var d in _deps.Where(d => d.Predecessor == t || d.Successor == t).ToList())
        {
            RemoveDependency(d);
        }
    }

    /// <summary>
    /// Copies every task's current dates to baseline <paramref name="index"/> (0 – 10).
    /// </summary>
    public void SetBaseline(int index = 0)
    {
        using var undo = Undoable(index == 0 ? "Set baseline" : $"Set baseline {index}");
        BeginUpdate();
        foreach (var t in _all)
        {
            t.SetBaseline(index);
        }

        EndUpdate();
    }

    public void ClearBaseline(int index = 0)
    {
        using var undo = Undoable(index == 0 ? "Clear baseline" : $"Clear baseline {index}");
        BeginUpdate();
        foreach (var t in _all)
        {
            t.ClearBaseline(index);
        }

        EndUpdate();
    }

    /// <summary>
    /// Baselines that some task has saved (0 – 10).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<int> SavedBaselines => [.. Enumerable
        .Range(0, GanttTask.BaselineCount)
        .Where(i => _all.Any(t => t.GetBaselineStart(i) != null))];

    private int _shownBaseline;

    /// <summary>
    /// Which baseline (0 – 10) the bars, baseline columns and variances compare against.
    /// </summary>
    [Category("Appearance"), DefaultValue(0), Description("Which baseline (0 – 10) is drawn under the bars and used by the baseline and variance columns.")]
    public int ShownBaseline
    {
        get => _shownBaseline;
        set
        {
            _shownBaseline = Math.Clamp(value, 0, GanttTask.BaselineCount - 1);
            Invalidate();
        }
    }

    /// <summary>
    /// Named calendars tasks can use (a weekend crew, a 24/7 machine). The task editor and the Calendar column offer them;
    /// "Standard" is the chart's own <see cref="Calendar"/>.
    /// </summary>
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden), Browsable(false)]
    public Collection<GanttCalendar> Calendars { get; } = [];

    /// <summary>
    /// Finds a named calendar ("Standard" or empty = null, the chart's).
    /// </summary>
    public GanttCalendar? FindCalendar(string? name) =>
        string.IsNullOrWhiteSpace(name) || name.Trim().Equals("Standard", StringComparison.CurrentCultureIgnoreCase) ? null
        : Calendars.FirstOrDefault(c => c.Name.Equals(name.Trim(), StringComparison.CurrentCultureIgnoreCase));

    /// <summary>
    /// Splits a task at a date: the work before it stays, then the task pauses <paramref name="days"/> working days.
    /// Returns false when the date isn't inside the task's work. One undo step.
    /// </summary>
    public bool SplitTask(GanttTask t, DateTime at, int days = 1)
    {
        if (!_allowEdit || t.IsSummary || t.IsMilestone || t.Duration < 2)
        {
            return false;
        }

        int done = WorkBefore(t, at);
        if (done <= 0 || done >= t.Duration)
        {
            return false;
        }

        using var undo = Undoable("Split " + t.Name);
        bool ok = t.Split(done, days);
        if (ok)
        {
            TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
        }

        return ok;
    }

    /// <summary>
    /// Joins a split task's parts back into one bar.
    /// </summary>
    public void JoinSplits(GanttTask t)
    {
        if (!t.IsSplit)
        {
            return;
        }

        using var undo = Undoable("Join " + t.Name);
        t.ClearSplits();
        TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
    }

    /// <summary>
    /// Working days of the task done before <paramref name="at"/> (pauses don't count).
    /// </summary>
    internal int WorkBefore(GanttTask t, DateTime at)
    {
        var cal = GanttEngine.CalendarOf(t, Calendar);
        int n = 0;
        foreach (var (s, e) in t.Segments)
        {
            for (var d = s; d < e && d < at.Date; d = d.AddDays(1))
            {
                if (cal.IsWorkDay(d))
                {
                    n++;
                }
            }
        }

        return n;
    }

    /// <summary>
    /// Finds a resource by name (case-insensitive), adding it when missing.
    /// </summary>
    public GanttResource GetResource(string name)
    {
        var r = Resources.FirstOrDefault(x => string.Equals(x.Name, name.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (r != null)
        {
            return r;
        }

        r = new GanttResource(name.Trim());
        Resources.Add(r);
        return r;
    }

    private int ResourceSlot(GanttResource r) => r.ColorSlot >= 0
        ? r.ColorSlot
        : Math.Max(0, Resources.IndexOf(r)) % ChartPalette.SlotCount;

    #endregion

    #region Rows

    private readonly List<GanttTask> _rows = [];

    private readonly Dictionary<GanttTask, int> _rowOf = [];

    /// <summary>
    /// The visible rows (tasks whose ancestors are all expanded).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<GanttTask> VisibleTasks => _rows;

    private void RebuildRows()
    {
        _rows.Clear();
        _rowOf.Clear();
        void Walk(IEnumerable<GanttTask> ts)
        {
            foreach (var t in ts)
            {
                _rowOf[t] = _rows.Count;
                _rows.Add(t);
                if (t.Expanded)
                {
                    Walk(t.Children);
                }
            }
        }

        Walk(Tasks);
    }

    /// <summary>
    /// Expands the task's ancestors and scrolls its row (and with <paramref name="chart"/> its bar) into view.
    /// </summary>
    public void ScrollToTask(GanttTask t, bool chart = true)
    {
        bool changed = false;
        for (var p = t.Parent; p != null; p = p.Parent)
        {
            if (!p.Expanded)
            {
                p.SetExpandedSilently();
                changed = true;
            }
        }

        if (changed)
        {
            RebuildRows();
            Relayout();
        }

        EnsureLayout();
        if (!_rowOf.TryGetValue(t, out var row))
        {
            return;
        }

        int top = row * RowH;
        int bottom = top + RowH;
        int view = BodyHeight;
        if (top < _scrollY)
        {
            SetScrollY(top);
        }
        else if (bottom > _scrollY + view)
        {
            SetScrollY(bottom - view);
        }

        if (chart)
        {
            var cr = ChartRect;
            float x1 = X(t.Start);
            float x2 = X(t.IsMilestone ? t.Start.AddDays(1) : t.End);
            if (x1 < cr.Left + S(20) || x2 > cr.Right - S(40))
            {
                ViewStart = t.Start.AddDays(-Math.Max(1, S(40) / DayPx));
            }
        }
    }

    /// <summary>
    /// Scrolls the chart so today is near its left edge.
    /// </summary>
    public void ScrollToToday() => ViewStart = DateTime.Today.AddDays(-Math.Max(1, ChartRect.Width * 0.15f / DayPx));

    /// <summary>
    /// Picks a day width that fits the whole project in the chart and scrolls to its start.
    /// </summary>
    public void ZoomToFit()
    {
        EnsureLayout();
        double days = Math.Max(1, (ProjectEnd - ProjectStart).TotalDays + 4);
        float px = Math.Max(S(40), ChartRect.Width - S(90));
        _dayWidth = Math.Clamp((float)(px / days) * 96f / DeviceDpi, 0.4f, 120f);
        _viewStart = ProjectStart.AddDays(-2);
        _viewInit = true;
        Relayout();
    }

    /// <summary>
    /// Sets the day width keeping the date under <paramref name="anchorX"/> (or the chart center) in place.
    /// </summary>
    private void ZoomAround(float dayWidth, int? anchorX)
    {
        dayWidth = Math.Clamp(dayWidth, 0.4f, 120f);
        var cr = ChartRect;
        int ax = anchorX ?? cr.Left + cr.Width / 2;
        if (cr.Width <= 0)
        {
            _dayWidth = dayWidth;
            Relayout();
            return;
        }

        var anchor = DateAt(ax);
        _dayWidth = dayWidth;
        _viewStart = anchor.AddDays(-(ax - cr.Left) / DayPx);
        _viewInit = true;
        Relayout();
    }

    #endregion

    #region Layout

    private bool _dirty = true;

    private void Relayout()
    {
        _dirty = true;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Relayout();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _bold?.Dispose();
        _bold = null;
        Relayout();
    }

    private Font? _bold;

    private Font BoldFont => _bold ??= new Font(UiFont, FontStyle.Bold);

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Relayout();
    }

    protected override void OnThemeChanged() => Relayout();

    // ---- render overrides: export paints the whole project at a chosen size, DPI and theme with the same code ----
    private Size? _renderSize;

    private int? _renderDpi;
    private XTheme? _renderTheme;
    private Font? _renderFont;

    private bool Rendering => _renderSize != null;
    private int Dpi => _renderDpi ?? DeviceDpi;

    private new int S(int logical) => (int)Math.Round(logical * Dpi / 96f);
    private new float S(float logical) => logical * Dpi / 96f;

    private XTheme Th => _renderTheme ?? Theme;
    private Font UiFont => _renderFont ?? Font;
    private int VW => _renderSize?.Width ?? Width;
    private int VH => _renderSize?.Height ?? Height;

    private int RowH => S(_rowHeight);
    private int HeaderH => S(48);
    private int BarW => Rendering ? 0 : S(12);
    private int SplitW => _showGrid ? S(5) : 0;
    private int GridW => _showGrid ? Math.Min(S(_gridWidth), Math.Max(S(60), VW - S(120))) : 0;
    private float DayPx => S(_dayWidth);

    private Rectangle GridRect => new(0, 0, GridW, VH - BarW);
    private Rectangle SplitterRect => new(GridW, 0, SplitW, VH);
    private Rectangle ChartRect => Rectangle.FromLTRB(
        GridW + SplitW,
        0,
        Math.Max(GridW + SplitW, VW - (_vbar.Visible && !Rendering ? BarW : 0)),
        VH - BarW);
    private int BodyHeight => Math.Max(0, VH - BarW - HeaderH - UsageH);
    private int BodyBottom => VH - BarW - UsageH;

    private DateTime _rangeStart;
    private DateTime _rangeEnd;

    private void EnsureLayout()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        if (_all.Count == 0 && Tasks.Count > 0)
        {
            _all = GanttEngine.Flatten(Tasks);
            RebuildRows();
        }

        if (!_viewInit && _all.Count > 0)
        {
            _viewStart = WeekStart(ProjectStart.AddDays(-3));
            _viewInit = true;
        }

        if (Rendering)
        {
            _scrollY = 0;
            return;
        }

        // vertical
        int content = _rows.Count * RowH;
        bool needV = content > BodyHeight;
        _vbar.Visible = needV;
        if (needV)
        {
            _vbar.SetBounds(Width - BarW, HeaderH, BarW, BodyHeight);
            _vbar.Maximum = content;
            _vbar.LargeChange = Math.Max(1, BodyHeight);
            _vbar.SmallChange = RowH;
            _scrollY = Math.Clamp(_scrollY, 0, content - BodyHeight);
            _vbar.Value = _scrollY;
        }
        else
        {
            _scrollY = 0;
        }

        // horizontal: the scrollable range covers the project with margins and always the current view
        var cr = ChartRect;
        double viewDays = cr.Width / Math.Max(0.01, DayPx);
        var ps = _all.Count > 0 ? ProjectStart : DateTime.Today;
        var pe = _all.Count > 0 ? ProjectEnd : DateTime.Today.AddDays(30);
        _rangeStart = Min(ps.AddDays(-Math.Max(14, viewDays * 0.5)), _viewStart);
        _rangeEnd = Max(pe.AddDays(Math.Max(30, viewDays * 0.5)), _viewStart.AddDays(viewDays));
        _hbar.SetBounds(cr.Left, Height - BarW, Math.Max(0, cr.Width), BarW);
        _hbar.Maximum = Math.Max(1, (int)((_rangeEnd - _rangeStart).TotalDays * DayPx));
        _hbar.LargeChange = Math.Max(1, cr.Width);
        _hbar.SmallChange = Math.Max(1, (int)(DayPx * 7));
        _hbar.Value = Math.Clamp((int)((_viewStart - _rangeStart).TotalDays * DayPx), 0, Math.Max(0, _hbar.Maximum - _hbar.LargeChange));
        _hbar.Visible = cr.Width > 0;

        // task list: its own horizontal scroll bar when the columns are wider than it
        int total = s_columns.Where(c => _columns.HasFlag(c.Col)).Sum(c => S(GetColumnWidth(c.Col)));
        bool needG = _showGrid && total > GridW;
        _gbar.Visible = needG;
        if (needG)
        {
            _gbar.SetBounds(0, Height - BarW, GridW, BarW);
            _gbar.Maximum = total;
            _gbar.LargeChange = Math.Max(1, GridW);
            _gbar.SmallChange = S(40);
            _gridScrollX = Math.Clamp(_gridScrollX, 0, total - GridW);
            _gbar.Value = _gridScrollX;
        }
        else
        {
            _gridScrollX = 0;
        }

        PositionEditor();
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    private void SetScrollY(int y)
    {
        int max = Math.Max(0, _rows.Count * RowH - BodyHeight);
        y = Math.Clamp(y, 0, max);
        if (y == _scrollY)
        {
            return;
        }

        _scrollY = y;
        if (_vbar.Visible && _vbar.Value != y)
        {
            _vbar.Value = y;
        }

        Relayout();
    }

    private void SetGridScroll(int x)
    {
        _gridScrollX = Math.Max(0, x);
        Relayout();
    }

    private void SetScrollX(int x)
    {
        _viewStart = _rangeStart.AddDays(x / Math.Max(0.01, DayPx));
        _viewInit = true;
        Relayout();
    }

    private float X(DateTime d) => ChartRect.Left + (float)((d - _viewStart).TotalDays * DayPx);
    private DateTime DateAt(int x) => _viewStart.AddDays((x - ChartRect.Left) / Math.Max(0.01, DayPx));
    private int RowTop(int row) => HeaderH + row * RowH - _scrollY;
    private int RowAt(int y) => y < HeaderH || y >= BodyBottom ? -1 : (y - HeaderH + _scrollY) / RowH is var r && r < _rows.Count ? r : -1;

    private DayOfWeek WeekStartDay => CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;

    private DateTime WeekStart(DateTime d) => d.Date.AddDays(-(((int)d.DayOfWeek - (int)WeekStartDay + 7) % 7));

    /// <summary>
    /// Geometry of a task's bar in its row (milestones: the diamond's square).
    /// </summary>
    private RectangleF BarBounds(GanttTask t, int row)
    {
        int top = RowTop(row);
        float h = (float)Math.Round(RowH * (_showBaseline ? 0.46f : 0.56f));
        float y = top + (_showBaseline ? RowH * 0.16f : (RowH - h) / 2f);
        if (t.IsMilestone)
        {
            float cx = X(t.Start) + Math.Min(DayPx / 2f, S(8f));
            float d = h + S(2f);
            return new RectangleF(cx - d / 2, y + h / 2 - d / 2, d, d);
        }

        float x1 = X(t.Start);
        float x2 = Math.Max(x1 + S(3f), X(t.End));
        if (t.IsSummary)
        {
            float sh = Math.Max(S(6f), h * 0.42f);
            return new RectangleF(x1, y + S(1f), x2 - x1, sh);
        }

        return new RectangleF(x1, y, x2 - x1, h);
    }

    #endregion
    #region Time scale

    private (Unit Top, Unit Bottom) Tiers => _dayWidth switch
    {
        >= 22 => (Unit.Week, Unit.Day),
        >= 7 => (Unit.Month, Unit.Week),
        >= 2.2f => (Unit.Quarter, Unit.Month),
        _ => (Unit.Year, Unit.Quarter),
    };

    private DateTime UnitStart(Unit u, DateTime d) => u switch
    {
        Unit.Day => d.Date,
        Unit.Week => WeekStart(d),
        Unit.Month => new DateTime(d.Year, d.Month, 1),
        Unit.Quarter => new DateTime(d.Year, (d.Month - 1) / 3 * 3 + 1, 1),
        _ => new DateTime(d.Year, 1, 1),
    };

    private static DateTime UnitNext(Unit u, DateTime d) => u switch
    {
        Unit.Day => d.AddDays(1),
        Unit.Week => d.AddDays(7),
        Unit.Month => d.AddMonths(1),
        Unit.Quarter => d.AddMonths(3),
        _ => d.AddYears(1),
    };

    private string UnitText(Unit u, DateTime d, float width, bool top)
    {
        var ci = CultureInfo.CurrentCulture;
        switch (u)
        {
            case Unit.Day:
                return width >= S(44) ? d.ToString("ddd d", ci) : width >= S(16) ? d.Day.ToString(ci) : "";
            case Unit.Week:
                if (top)
                {
                    return d.ToString(width >= S(150) ? "D" : "d MMM yyyy", ci);
                }

                return width >= S(64) ? d.ToString("d MMM", ci) : width >= S(18) ? d.Day.ToString(ci) : "";
            case Unit.Month:
                if (top)
                {
                    return d.ToString("MMMM yyyy", ci);
                }

                return width >= S(70)
                    ? d.ToString("MMMM", ci)
                    : width >= S(30) ? d.ToString("MMM", ci) : width >= S(12) ? d.ToString("MMM", ci)[..1] : "";
            case Unit.Quarter:
                int q = (d.Month - 1) / 3 + 1;
                return top ? $"Q{q} {d.Year}" : width >= S(22) ? $"Q{q}" : "";
            default:
                return d.Year.ToString(ci);
        }
    }

    #endregion

    #region Colors

    private Color Surface => BackColor.A == 255 && BackColor != SystemColors.Control ? BackColor : ChartPalette.Surface(Th);

    private Color GridLine => ColorUtil.Blend(Surface, Th.Text, Th.IsDark ? 0.14f : 0.12f);
    private Color GridLineSoft => ColorUtil.Blend(Surface, Th.Text, Th.IsDark ? 0.07f : 0.06f);
    private Color HeaderBack => ColorUtil.Blend(Surface, Th.Text, Th.IsDark ? 0.05f : 0.035f);
    private Color NonWorkBack => ColorUtil.Blend(Surface, Th.Text, Th.IsDark ? 0.045f : 0.04f);
    private Color SelectedRowBack => ColorUtil.Blend(Surface, Th.Accent, Th.IsDark ? 0.22f : 0.13f);
    private Color HotRowBack => ColorUtil.Blend(Surface, Th.Text, 0.035f);
    private Color LinkColor => ColorUtil.Blend(Surface, Th.Text, Th.IsDark ? 0.62f : 0.55f);
    private Color CriticalColor => Th.Danger;

    /// <summary>
    /// The bar color of a task (critical path, slot, formatting event) and its label text.
    /// </summary>
    private (Color Color, string Label) Style(GanttTask t)
    {
        Color c = t.IsSummary ? ColorUtil.Blend(Surface, Th.Text, 0.72f)
            : _showCritical && t.IsCritical ? CriticalColor
            : ChartPalette.Series(Math.Max(0, t.ColorSlot), Th.IsDark);
        string label = _barLabel switch
        {
            GanttBarLabel.Name => t.Name,
            GanttBarLabel.Resources => t.IsSummary ? "" : string.Join(", ", t.Resources.Select(r => r.Name)),
            GanttBarLabel.NameAndResources => t.Resources.Count == 0 || t.IsSummary
                ? t.Name
                : $"{t.Name}  ·  {string.Join(", ", t.Resources.Select(r => r.Name))}",
            GanttBarLabel.Progress => t.IsMilestone ? t.Start.ToString("d MMM", CultureInfo.CurrentCulture) : $"{t.Progress}%",
            _ => "",
        };
        if (_barLabel == GanttBarLabel.Resources && t.IsMilestone)
        {
            label = t.Start.ToString("d MMM", CultureInfo.CurrentCulture);
        }

        if (TaskFormatting == null)
        {
            return (c, label);
        }

        var e = new GanttTaskFormattingEventArgs(t, c, label);
        TaskFormatting(this, e);
        return (e.Color, e.Label);
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        EnsureLayout();
        var g = e.Graphics;
        var t = Th;
        using (var b = new SolidBrush(Surface))
        {
            g.FillRectangle(b, 0, 0, VW, VH);
        }

        if (_showGrid)
        {
            PaintGrid(g, t);
        }

        PaintChart(g, t);
        if (UsageH > 0)
        {
            PaintUsage(g, t);
        }

        if (_showGrid)
        {
            var sp = SplitterRect;
            using var b = new SolidBrush(_splitHot || _drag == DragKind.Splitter ? ColorUtil.Blend(Surface, t.Accent, 0.5f) : HeaderBack);
            g.FillRectangle(b, sp);
            using var p = new Pen(GridLine);
            g.DrawLine(p, sp.Left, 0, sp.Left, VH);
            g.DrawLine(p, sp.Right - 1, 0, sp.Right - 1, VH);
        }

        // bottom-left corner under the grid (when it has no scroll bar of its own)
        if (!_gbar.Visible && !Rendering)
        {
            using (var b = new SolidBrush(HeaderBack))
            {
                g.FillRectangle(b, 0, VH - BarW, GridW, BarW);
            }
        }
    }

    private static void DrawText(
        Graphics g,
        string? text,
        Font font,
        Rectangle r,
        Color color,
        TextFormatFlags flags = TextFormatFlags.Default) =>
        TextRenderer.DrawText(g, text, font, r, color, flags | TextFormatFlags.PreserveGraphicsClipping | TextFormatFlags.NoPrefix);

    private (int First, int Last) VisibleRowRange()
    {
        int first = Math.Max(0, _scrollY / RowH);
        int last = Math.Min(_rows.Count - 1, (_scrollY + BodyHeight) / RowH);
        return (first, last);
    }

    #region Grid

    private static readonly (GanttColumns Col, string Title, int Width, bool Right)[] s_columns =
    [
        (GanttColumns.Id, "ID", 40, true), (GanttColumns.Wbs, "WBS", 50, false), (GanttColumns.Name, "Task name", 200, false),
        (GanttColumns.Duration, "Duration", 70, true), (GanttColumns.Start, "Start", 96, false), (GanttColumns.Finish, "Finish", 96, false),
        (GanttColumns.Progress, "% Done", 76, true), (GanttColumns.Predecessors, "Predecessors", 100, false), (GanttColumns.Resources, "Resources", 130, false),
        (GanttColumns.Work, "Work", 80, true), (GanttColumns.Calendar, "Calendar", 100, false),
        (GanttColumns.BaselineStart, "Baseline start", 104, false), (GanttColumns.BaselineFinish, "Baseline finish", 104, false),
        (GanttColumns.StartVariance, "Start var.", 80, true), (GanttColumns.FinishVariance, "Finish var.", 80, true),
    ];

    /// <summary>
    /// Logical width of a column (resized by dragging its header edge).
    /// </summary>
    public int GetColumnWidth(GanttColumns column) => _colWidths.TryGetValue(column, out var w)
        ? w
        : s_columns.FirstOrDefault(c => c.Col == column).Width;

    public void SetColumnWidth(GanttColumns column, int width)
    {
        _colWidths[column] = Math.Clamp(width, 24, 800);
        Relayout();
    }

    private List<(GanttColumns Col, string Title, Rectangle Bounds, bool Right)> GridColumns()
    {
        var list = new List<(GanttColumns, string, Rectangle, bool)>();
        int x = -_gridScrollX;
        foreach (var (col, title, _, right) in s_columns)
        {
            if (!_columns.HasFlag(col))
            {
                continue;
            }

            int w = S(GetColumnWidth(col));
            list.Add((col, title, new Rectangle(x, 0, w, HeaderH), right));
            x += w;
        }

        return list;
    }

    private static string DateText(DateTime d, bool weekday = true)
    {
        var ci = CultureInfo.CurrentCulture;
        string pattern = ci.DateTimeFormat.ShortDatePattern.Replace("yyyy", "yy");
        return (weekday ? d.ToString("ddd ", ci) : "") + d.ToString(pattern, ci);
    }

    internal static string DurationText(int days) => days == 1 ? "1 day" : $"{days} days";

    /// <summary>
    /// The text of a task-list cell (what the editor starts with).
    /// </summary>
    public string GetCellText(GanttTask t, GanttColumns column) => column switch
    {
        GanttColumns.Id => t.Id.ToString(CultureInfo.CurrentCulture),
        GanttColumns.Wbs => t.Wbs,
        GanttColumns.Name => t.Name,
        GanttColumns.Duration => DurationText(t.Duration),
        GanttColumns.Start => DateText(t.Start),
        GanttColumns.Finish => DateText(t.Finish),
        GanttColumns.Progress => $"{t.Progress}%",
        GanttColumns.Predecessors => GanttEngine.FormatPredecessors(t, _deps),
        GanttColumns.Resources => t.ResourceText,
        GanttColumns.Work => WorkText(t.Work),
        GanttColumns.Calendar => t.Calendar?.ToString() ?? "Standard",
        GanttColumns.BaselineStart => t.GetBaselineStart(_shownBaseline) is DateTime bs ? DateText(bs) : "",
        GanttColumns.BaselineFinish => t.GetBaselineStart(_shownBaseline) is DateTime bs2 ? DateText(BaselineFinish(t, bs2)) : "",
        GanttColumns.StartVariance => GetStartVariance(t) is int sv ? VarianceText(sv) : "",
        GanttColumns.FinishVariance => GetFinishVariance(t) is int fv ? VarianceText(fv) : "",
        _ => "",
    };

    internal static string WorkText(double personDays) => personDays == Math.Round(personDays)
        ? $"{personDays:0} pd"
        : $"{personDays:0.#} pd";
    private static string VarianceText(int days) => days == 0
        ? "0 days"
        : days.ToString("+0;-0", CultureInfo.CurrentCulture) + (Math.Abs(days) == 1 ? " day" : " days");

    private DateTime BaselineFinish(GanttTask t, DateTime bs)
    {
        var be = t.GetBaselineEnd(_shownBaseline) ?? bs;
        return be > bs ? be.AddDays(-1) : bs;
    }

    /// <summary>
    /// Working days the task starts later (positive) or earlier than the shown baseline; null without one.
    /// </summary>
    public int? GetStartVariance(GanttTask t) => t.GetBaselineStart(_shownBaseline) is DateTime bs
        ? Calendar.WorkDaysBetween(bs, t.Start)
        : null;

    /// <summary>
    /// Working days the task finishes later (positive) or earlier than the shown baseline; null without one.
    /// </summary>
    public int? GetFinishVariance(GanttTask t) => t.GetBaselineStart(_shownBaseline) is DateTime bs
        ? Calendar.WorkDaysBetween(t.GetBaselineEnd(_shownBaseline) ?? bs, t.IsMilestone ? t.Start : t.End)
        : null;

    private void PaintGrid(Graphics g, XTheme t)
    {
        var gr = GridRect;
        var state = g.Save();
        g.SetClip(gr);
        var cols = GridColumns();
        using var bold = new Font(UiFont, FontStyle.Bold);
        using var gridPen = new Pen(GridLineSoft);
        using var linePen = new Pen(GridLine);

        // rows
        var body = Rectangle.FromLTRB(0, HeaderH, gr.Right, BodyBottom);
        g.SetClip(body, CombineMode.Intersect);
        var (first, last) = VisibleRowRange();
        for (int i = first; i <= last; i++)
        {
            var task = _rows[i];
            int y = RowTop(i);
            var row = new Rectangle(0, y, gr.Width, RowH);
            bool sel = _selection.Contains(task);
            if (sel)
            {
                using (var b = new SolidBrush(SelectedRowBack))
                {
                    g.FillRectangle(b, row);
                }
            }
            else if (_hotRow == i)
            {
                using (var b = new SolidBrush(HotRowBack))
                {
                    g.FillRectangle(b, row);
                }
            }

            if (sel && task == _focused && Focused)
            {
                using (var b = new SolidBrush(t.Accent))
                {
                    g.FillRectangle(b, 0, y + S(4), S(3), RowH - S(8));
                }
            }

            g.DrawLine(gridPen, 0, row.Bottom - 1, gr.Width, row.Bottom - 1);
            foreach (var (col, _, cb, right) in cols)
            {
                var cell = new Rectangle(cb.Left, y, cb.Width, RowH);
                var text = Rectangle.FromLTRB(cell.Left + S(8), cell.Top, cell.Right - S(8), cell.Bottom);
                var flags = (right ? TextFormatFlags.Right : TextFormatFlags.Left)
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.SingleLine
                    | TextFormatFlags.EndEllipsis;
                var font = task.IsSummary ? bold : UiFont;
                var color = col is GanttColumns.Id or GanttColumns.Wbs ? t.TextMuted : t.Text;
                if (col == GanttColumns.Name)
                {
                    int x = text.Left + task.Level * S(16);
                    if (task.IsSummary)
                    {
                        var chev = new Rectangle(x - S(2), y, S(16), RowH);
                        Painter.Chevron(g, t.TextMuted, chev, S(7f), task.Expanded ? ArrowDirection.Down : ArrowDirection.Right, S(1.4f));
                    }

                    x += S(16);
                    if (task.IsMilestone)
                    {
                        float d = S(8f);
                        float cx = x + d / 2;
                        float cy = y + RowH / 2f;
                        using var path = Diamond(new RectangleF(cx - d / 2, cy - d / 2, d, d));
                        using var b = new SolidBrush(Style(task).Color);
                        g.FillPath(b, path);
                        x += S(14);
                    }

                    if (task.Manual)
                    {
                        var pin = Navigation.GlyphPainter.GetFont(UiFont.Height * 0.75f);
                        DrawText(
                            g,
                            "",
                            pin,
                            new Rectangle(x, y, S(16), RowH),
                            t.TextMuted,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                        x += S(16);
                    }

                    if (task.IsOverallocated && _showOverallocation)
                    {
                        var warn = Navigation.GlyphPainter.GetFont(UiFont.Height * 0.8f);
                        DrawText(
                            g,
                            "\uE7BA",
                            warn,
                            new Rectangle(x, y, S(18), RowH),
                            t.Danger,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                        x += S(18);
                    }

                    text = Rectangle.FromLTRB(Math.Min(x, text.Right), text.Top, text.Right, text.Bottom);
                }

                if (col == GanttColumns.Resources && task.Resources.Count > 0)
                {
                    int x = text.Left;
                    foreach (var r in task.Resources)
                    {
                        if (x >= text.Right)
                        {
                            break;
                        }

                        int dot = S(8);
                        using (var b = new SolidBrush(ChartPalette.Series(ResourceSlot(r), t.IsDark)))
                        {
                            g.FillEllipse(b, x, y + (RowH - dot) / 2, dot, dot);
                        }

                        x += dot + S(4);
                        int w = TextRenderer.MeasureText(g, r.Name, font, Size.Empty, TextFormatFlags.NoPadding).Width;
                        DrawText(
                            g,
                            r.Name,
                            font,
                            Rectangle.FromLTRB(x, y, text.Right, y + RowH),
                            color,
                            TextFormatFlags.Left
                                | TextFormatFlags.VerticalCenter
                                | TextFormatFlags.SingleLine
                                | TextFormatFlags.EndEllipsis
                                | TextFormatFlags.NoPadding);
                        x += w + S(10);
                    }

                    continue;
                }

                if (col == GanttColumns.Progress && !task.IsMilestone)
                {
                    // a slim meter under the number
                    var m = new Rectangle(text.Left, y + RowH - S(8), text.Width, S(3));
                    Painter.FillShape(g, GridLineSoft, m, S(1.5f), CornerShape);
                    if (task.Progress > 0)
                    {
                        Painter.FillShape(
                            g,
                            task.Progress >= 100 ? t.Success : t.Accent,
                            new RectangleF(m.Left, m.Top, m.Width * task.Progress / 100f, m.Height),
                            S(1.5f),
                            CornerShape);
                    }
                }

                string s = col is GanttColumns.Start or GanttColumns.Finish
                    ? DateText(
                        col == GanttColumns.Start ? task.Start : task.Finish,
                        TextRenderer.MeasureText(g, DateText(new DateTime(2026, 12, 28)), bold).Width <= text.Width)
                    : GetCellText(task, col);
                DrawText(g, s, font, text, color, flags);
            }
        }

        g.Restore(state);

        // header
        state = g.Save();
        g.SetClip(new Rectangle(0, 0, gr.Width, HeaderH));
        using (var b = new SolidBrush(HeaderBack))
        {
            g.FillRectangle(b, 0, 0, gr.Width, HeaderH);
        }

        g.DrawLine(linePen, 0, HeaderH - 1, gr.Width, HeaderH - 1);
        foreach (var (col, title, cb, right) in cols)
        {
            var text = Rectangle.FromLTRB(cb.Left + S(8), cb.Top, cb.Right - S(8), cb.Bottom);
            DrawText(
                g,
                title,
                UiFont,
                text,
                t.TextMuted,
                (right ? TextFormatFlags.Right : TextFormatFlags.Left)
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.SingleLine
                    | TextFormatFlags.EndEllipsis);
            g.DrawLine(gridPen, cb.Right - 1, S(10), cb.Right - 1, HeaderH - S(10));
        }

        g.Restore(state);
        PaintRowDrop(g, t, gr);
        // column separators through the body
        state = g.Save();
        g.SetClip(body);
        foreach (var c in cols)
        {
            g.DrawLine(gridPen, c.Bounds.Right - 1, HeaderH, c.Bounds.Right - 1, Math.Min(gr.Bottom, RowTop(_rows.Count)));
        }

        g.Restore(state);
    }

    #endregion

    /// <summary>
    /// The insertion line (or the target outline) while dragging rows.
    /// </summary>
    private void PaintRowDrop(Graphics g, XTheme t, Rectangle gr)
    {
        if (_drag != DragKind.Row || !_dragStarted || _dropTarget == null || !_rowOf.TryGetValue(_dropTarget, out var row))
        {
            return;
        }

        int top = RowTop(row);
        var state = g.Save();
        g.SetClip(Rectangle.FromLTRB(0, HeaderH, gr.Right, BodyBottom));
        if (_dropPos == GanttDropPosition.Inside)
        {
            Painter.DrawShape(g, t.Accent, S(2f), new Rectangle(S(2), top + S(2), gr.Width - S(4), RowH - S(4)), S(4f), CornerShape);
        }
        else
        {
            int y = _dropPos == GanttDropPosition.Before ? top : top + RowH;
            var name = GridColumns().FirstOrDefault(c => c.Col == GanttColumns.Name).Bounds;
            int x = Math.Max(0, name.Left + S(8) + _dropTarget.Level * S(16));
            using var p = new Pen(t.Accent, S(2f));
            g.DrawLine(p, x, y, gr.Right, y);
            using var b = new SolidBrush(t.Accent);
            g.FillEllipse(b, x - S(4), y - S(4), S(8), S(8));
        }

        g.Restore(state);
    }

    #region Chart

    private void PaintChart(Graphics g, XTheme t)
    {
        var cr = ChartRect;
        if (cr.Width <= 0)
        {
            return;
        }

        var state = g.Save();
        g.SetClip(cr);
        var body = Rectangle.FromLTRB(cr.Left, HeaderH, cr.Right, BodyBottom);
        var (top, bottom) = Tiers;
        DateTime from = DateAt(cr.Left).AddDays(-1);
        DateTime to = DateAt(cr.Right).AddDays(1);

        // body background: non-working days, row bands, unit lines
        g.SetClip(body, CombineMode.Intersect);
        if (_showWeekends && DayPx >= S(3f))
        {
            using var nb = new SolidBrush(NonWorkBack);
            for (var d = from.Date; d < to; d = d.AddDays(1))
            {
                if (!Calendar.IsWorkDay(d))
                {
                    g.FillRectangle(nb, X(d), body.Top, DayPx, body.Height);
                }
            }
        }

        var (first, last) = VisibleRowRange();
        for (int i = first; i <= last; i++)
        {
            var task = _rows[i];
            if (_selection.Contains(task))
            {
                using (var b = new SolidBrush(SelectedRowBack))
                {
                    g.FillRectangle(b, cr.Left, RowTop(i), cr.Width, RowH);
                }
            }
            else if (_hotRow == i)
            {
                using (var b = new SolidBrush(HotRowBack))
                {
                    g.FillRectangle(b, cr.Left, RowTop(i), cr.Width, RowH);
                }
            }
        }

        using (var p = new Pen(GridLineSoft))
        {
            for (var d = UnitStart(bottom, from); d < to; d = UnitNext(bottom, d))
            {
                float x = X(d);
                g.DrawLine(p, x, body.Top, x, body.Bottom);
            }
        }

        using (var p = new Pen(GridLine))
        {
            for (var d = UnitStart(top, from); d < to; d = UnitNext(top, d))
            {
                float x = X(d);
                g.DrawLine(p, x, body.Top, x, body.Bottom);
            }
        }

        if (_showToday)
        {
            float x = X(DateTime.Now);
            using var p = new Pen(t.Accent, S(2f));
            g.DrawLine(p, x, body.Top, x, body.Bottom);
        }

        // baselines, links, bars
        if (_showBaseline)
        {
            for (int i = first; i <= last; i++)
            {
                PaintBaseline(g, t, _rows[i], i);
            }
        }

        PaintLinks(g, t);
        for (int i = first; i <= last; i++)
        {
            PaintBar(g, t, _rows[i], i);
        }

        PaintLinkDrag(g, t);
        g.Restore(state);

        PaintTimeHeader(g, t, cr, from, to, top, bottom);
    }

    private void PaintTimeHeader(Graphics g, XTheme t, Rectangle cr, DateTime from, DateTime to, Unit top, Unit bottom)
    {
        var state = g.Save();
        var head = new Rectangle(cr.Left, 0, cr.Width, HeaderH);
        g.SetClip(head);
        using (var b = new SolidBrush(HeaderBack))
        {
            g.FillRectangle(b, head);
        }

        int half = HeaderH / 2;
        using var line = new Pen(GridLine);
        using var soft = new Pen(GridLineSoft);
        g.DrawLine(line, head.Left, HeaderH - 1, head.Right, HeaderH - 1);
        g.DrawLine(soft, head.Left, half, head.Right, half);
        using var bold = new Font(UiFont, FontStyle.Bold);
        // top tier: labels stick to the left edge while their unit is visible
        for (var d = UnitStart(top, from); d < to; d = UnitNext(top, d))
        {
            float x1 = X(d);
            float x2 = X(UnitNext(top, d));
            g.DrawLine(line, x1, 0, x1, HeaderH);
            float lx = Math.Max(x1, cr.Left);
            string s = UnitText(top, d, x2 - x1, true);
            int w = TextRenderer.MeasureText(g, s, bold, Size.Empty, TextFormatFlags.NoPadding).Width + S(16);
            if (x2 - lx < w)
            {
                lx = Math.Max(x1, x2 - w);
            }

            DrawText(
                g,
                s,
                bold,
                Rectangle.FromLTRB((int)lx + S(8), 0, (int)x2 - S(2), half),
                t.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        for (var d = UnitStart(bottom, from); d < to; d = UnitNext(bottom, d))
        {
            float x1 = X(d);
            float x2 = X(UnitNext(bottom, d));
            g.DrawLine(soft, x1, half, x1, HeaderH);
            bool off = bottom == Unit.Day && !Calendar.IsWorkDay(d);
            bool today = bottom == Unit.Day && d == DateTime.Today;
            var r = Rectangle.FromLTRB((int)x1, half, (int)x2, HeaderH);
            if (x1 < cr.Left || x2 > cr.Right)
            {
                // a unit cut by the edge centers its label in the visible part (or drops it when it doesn't fit)
                var vis = Rectangle.FromLTRB(Math.Max(r.Left, cr.Left), r.Top, Math.Min(r.Right, cr.Right), r.Bottom);
                string label = UnitText(bottom, d, x2 - x1, false);
                if (TextRenderer.MeasureText(g, label, UiFont).Width > vis.Width)
                {
                    continue;
                }

                r = vis;
            }

            if (today)
            {
                Painter.FillShape(g, t.Accent, Rectangle.Inflate(r, -S(2), -S(3)), S(4f), CornerShape);
            }

            DrawText(
                g,
                UnitText(bottom, d, x2 - x1, false),
                UiFont,
                r,
                today ? t.AccentText : off ? t.TextMuted : t.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        if (_showToday && bottom != Unit.Day)
        {
            float x = X(DateTime.Today);
            if (x >= cr.Left && x <= cr.Right)
            {
                using var b = new SolidBrush(t.Accent);
                float s = S(5f);
                g.FillPolygon(
                    b,
                    new[] { new PointF(x - s, HeaderH - s - 1), new PointF(x + s, HeaderH - s - 1), new PointF(x, HeaderH - 1) });
            }
        }

        g.Restore(state);
    }

    private static GraphicsPath Diamond(RectangleF r)
    {
        var p = new GraphicsPath();
        p.AddPolygon(new[] {
            new PointF(r.Left + r.Width / 2, r.Top),
            new PointF(r.Right, r.Top + r.Height / 2),
            new PointF(r.Left + r.Width / 2, r.Bottom),
            new PointF(r.Left, r.Top + r.Height / 2) });
        return p;
    }

    private void PaintBaseline(Graphics g, XTheme t, GanttTask task, int row)
    {
        if (task.GetBaselineStart(_shownBaseline) is not DateTime bs)
        {
            return;
        }

        var be = task.GetBaselineEnd(_shownBaseline) ?? bs;
        int top = RowTop(row);
        float y = top + RowH * 0.68f;
        float h = Math.Max(S(4f), RowH * 0.14f);
        var c = ColorUtil.Blend(Surface, t.Text, 0.38f);
        if (be <= bs)
        {
            float cx = X(bs) + Math.Min(DayPx / 2f, S(8f));
            using var path = Diamond(new RectangleF(cx - h, y - h / 2, h * 2, h * 2));
            using var b = new SolidBrush(c);
            g.FillPath(b, path);
            return;
        }

        Painter.FillShape(g, c, new RectangleF(X(bs), y, Math.Max(S(2f), X(be) - X(bs)), h), h / 2, CornerShape);
    }

    private void PaintBar(Graphics g, XTheme t, GanttTask task, int row)
    {
        var r = BarBounds(task, row);
        var (color, label) = Style(task);
        bool sel = _selection.Contains(task);
        bool hot = _hotTask == task;
        float labelX = r.Right + S(6f);

        if (task.IsMilestone)
        {
            using (var path = Diamond(r))
            {
                using var b = new SolidBrush(color);
                g.FillPath(b, path);
                if (sel)
                {
                    using var p = new Pen(t.Text, S(1.5f));
                    g.DrawPath(p, path);
                }
            }
        }
        else if (task.IsSummary)
        {
            float cap = Math.Min(S(6f), r.Width / 2);
            using (var b = new SolidBrush(color))
            {
                g.FillRectangle(b, r.Left, r.Top, r.Width, r.Height);
                // pointed end caps hang below the bracket
                g.FillPolygon(
                    b,
                    new[] {
                        new PointF(r.Left, r.Bottom),
                        new PointF(r.Left + cap * 1.4f, r.Bottom),
                        new PointF(r.Left, r.Bottom + cap * 1.2f) });
                g.FillPolygon(
                    b,
                    new[] {
                        new PointF(r.Right, r.Bottom),
                        new PointF(r.Right - cap * 1.4f, r.Bottom),
                        new PointF(r.Right, r.Bottom + cap * 1.2f) });
            }

            if (task.Progress > 0)
            {
                using var pb = new SolidBrush(ColorUtil.WithAlpha(t.Accent, 200));
                g.FillRectangle(pb, r.Left, r.Top + r.Height * 0.3f, r.Width * task.Progress / 100f, r.Height * 0.4f);
            }

            if (sel)
            {
                using var p = new Pen(t.Text, S(1.5f));
                g.DrawRectangle(p, r.Left - S(1f), r.Top - S(1f), r.Width + S(2f), r.Height + S(2f));
            }
        }
        else if (task.IsSplit)
        {
            PaintSplitBar(g, t, task, row, color, sel);
        }
        else
        {
            float rad = Math.Min(S(4f), r.Height / 2);
            var rest = ColorUtil.Blend(Surface, color, t.IsDark ? 0.42f : 0.30f);
            Painter.FillShape(g, rest, r, rad, CornerShape);
            if (task.Progress > 0)
            {
                var st = g.Save();
                g.SetClip(new RectangleF(r.Left, r.Top, r.Width * task.Progress / 100f, r.Height), CombineMode.Intersect);
                Painter.FillShape(g, color, r, rad, CornerShape);
                g.Restore(st);
            }

            if (task.Manual)
            {
                using var p = new Pen(color, S(1.2f)) { DashStyle = DashStyle.Dash };
                using var path = Painter.RoundRect(RectangleF.Inflate(r, -S(0.5f), -S(0.5f)), rad);
                g.DrawPath(p, path);
            }

            if (sel)
            {
                Painter.DrawShape(g, t.Text, S(1.5f), RectangleF.Inflate(r, S(1f), S(1f)), rad + S(1f), CornerShape);
            }

            // progress grip on hover
            if ((hot || _drag == DragKind.Progress && _dragTask == task) && _allowEdit && r.Width > S(14f))
            {
                float px = r.Left + r.Width * task.Progress / 100f;
                float s = S(5f);
                using var b = new SolidBrush(t.Text);
                g.FillPolygon(
                    b,
                    new[] { new PointF(px, r.Bottom - S(1f)), new PointF(px + s, r.Bottom + s), new PointF(px - s, r.Bottom + s) });
            }

            // percent inside a wide bar
            if (r.Width > S(60f) && _barLabel != GanttBarLabel.Progress)
            {
                string pct = $"{task.Progress}%";
                var tr = Rectangle.Round(RectangleF.Inflate(r, -S(6f), 0));
                bool onFill = task.Progress >= 50;
                DrawText(
                    g,
                    pct,
                    UiFont,
                    tr,
                    onFill ? BestText(color) : t.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }

        // link handles on hover
        if (hot && _allowEdit && !task.IsSummary && _drag == DragKind.None)
        {
            foreach (var hp in LinkHandles(task, r))
            {
                float s = S(4.5f);
                using var b = new SolidBrush(Surface);
                using var p = new Pen(t.Accent, S(1.5f));
                g.FillEllipse(b, hp.X - s, hp.Y - s, s * 2, s * 2);
                g.DrawEllipse(p, hp.X - s, hp.Y - s, s * 2, s * 2);
            }

            labelX += S(10f);
        }

        if (label.Length > 0)
        {
            var font = task.IsSummary ? BoldFont : UiFont;
            var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            var sz = TextRenderer.MeasureText(g, label, font, Size.Empty, flags);
            int ly = RowTop(row) + (RowH - sz.Height) / 2;
            // a patch of row background keeps link lines from striking through the text
            var back = sel ? SelectedRowBack : _hotRow == row ? HotRowBack : Surface;
            using (var b = new SolidBrush(back))
            {
                g.FillRectangle(b, labelX - S(2f), ly, sz.Width + S(4f), sz.Height);
            }

            DrawText(g, label, font, new Rectangle((int)labelX, ly, sz.Width + S(2), sz.Height), t.TextMuted, flags);
        }
    }

    /// <summary>
    /// The bar of each working part of a split task (same height as an ordinary bar).
    /// </summary>
    internal List<RectangleF> SegmentBounds(GanttTask t, int row)
    {
        var r = BarBounds(t, row);
        var list = new List<RectangleF>();
        foreach (var (s, e) in t.Segments)
        {
            float x1 = X(s);
            float x2 = Math.Max(x1 + S(3f), X(e));
            list.Add(new RectangleF(x1, r.Top, x2 - x1, r.Height));
        }

        return list;
    }

    private void PaintSplitBar(Graphics g, XTheme t, GanttTask task, int row, Color color, bool sel)
    {
        var segs = SegmentBounds(task, row);
        var cal = GanttEngine.CalendarOf(task, Calendar);
        var rest = ColorUtil.Blend(Surface, color, t.IsDark ? 0.42f : 0.30f);
        double doneDays = task.Duration * task.Progress / 100.0;
        // the pauses: a dotted line at mid height
        using (var dot = new Pen(ColorUtil.Blend(Surface, color, 0.8f), S(1.6f)) { DashStyle = DashStyle.Dot })
        {
            for (int i = 1; i < segs.Count; i++)
            {
                g.DrawLine(dot, segs[i - 1].Right, segs[i].Top + segs[i].Height / 2, segs[i].Left, segs[i].Top + segs[i].Height / 2);
            }
        }

        var parts = task.Segments;
        for (int i = 0; i < segs.Count; i++)
        {
            var r = segs[i];
            float rad = Math.Min(S(4f), r.Height / 2);
            Painter.FillShape(g, rest, r, rad, CornerShape);
            int days = Math.Max(1, cal.WorkDaysBetween(parts[i].Start, parts[i].End));
            double fill = Math.Clamp(doneDays / days, 0, 1);
            doneDays -= days;
            if (fill > 0)
            {
                var st = g.Save();
                g.SetClip(new RectangleF(r.Left, r.Top, (float)(r.Width * fill), r.Height), CombineMode.Intersect);
                Painter.FillShape(g, color, r, rad, CornerShape);
                g.Restore(st);
            }

            if (task.Manual)
            {
                using var p = new Pen(color, S(1.2f)) { DashStyle = DashStyle.Dash };
                using var path = Painter.RoundRect(RectangleF.Inflate(r, -S(0.5f), -S(0.5f)), rad);
                g.DrawPath(p, path);
            }

            if (sel)
            {
                Painter.DrawShape(g, t.Text, S(1.5f), RectangleF.Inflate(r, S(1f), S(1f)), rad + S(1f), CornerShape);
            }
        }
    }

    private static Color BestText(Color fill) => ThemeContrast.Ratio(Color.White, fill) >= ThemeContrast.Ratio(Color.Black, fill)
        ? Color.White
        : Color.Black;

    /// <summary>
    /// The start and finish link handles just outside a bar.
    /// </summary>
    private PointF[] LinkHandles(GanttTask t, RectangleF r) =>
        [new PointF(r.Left - S(7f), r.Top + r.Height / 2), new PointF(r.Right + S(7f), r.Top + r.Height / 2)];

    private void PaintLinks(Graphics g, XTheme t)
    {
        foreach (var d in _deps)
        {
            var pts = LinkPath(d);
            if (pts == null)
            {
                continue;
            }

            bool sel = d == _selLink;
            bool crit = _showCritical && d.Predecessor.IsCritical && d.Successor.IsCritical;
            var c = sel ? t.Accent : crit ? CriticalColor : LinkColor;
            using var p = new Pen(c, sel ? S(2f) : S(1.2f)) { LineJoin = LineJoin.Round };
            g.DrawLines(p, pts);
            // arrowhead into the successor
            var a = pts[^1];
            var b0 = pts[^2];
            float dir = Math.Sign(a.X - b0.X);
            float s = S(4.5f);
            using var br = new SolidBrush(c);
            if (dir != 0)
            {
                g.FillPolygon(
                    br,
                    new[] { new PointF(a.X, a.Y), new PointF(a.X - dir * s * 1.3f, a.Y - s), new PointF(a.X - dir * s * 1.3f, a.Y + s) });
            }
            else
            {
                float dy = Math.Sign(a.Y - b0.Y);
                g.FillPolygon(
                    br,
                    new[] { new PointF(a.X, a.Y), new PointF(a.X - s, a.Y - dy * s * 1.3f), new PointF(a.X + s, a.Y - dy * s * 1.3f) });
            }
        }
    }

    /// <summary>
    /// Orthogonal route of a link, ending at the successor's start (FS, SS) or finish (FF, SF); null when either end is hidden.
    /// </summary>
    private PointF[]? LinkPath(GanttDependency d)
    {
        if (!_rowOf.TryGetValue(d.Predecessor, out var pr) || !_rowOf.TryGetValue(d.Successor, out var sr))
        {
            return null;
        }

        var a = BarBounds(d.Predecessor, pr);
        var b = BarBounds(d.Successor, sr);
        float ay = a.Top + a.Height / 2;
        float by = b.Top + b.Height / 2;
        bool fromEnd = d.Type is GanttLinkType.FinishToStart or GanttLinkType.FinishToFinish;
        bool toStart = d.Type is GanttLinkType.FinishToStart or GanttLinkType.StartToStart;
        float ax = fromEnd ? a.Right : a.Left;
        float bx = toStart ? b.Left : b.Right;
        float gap = S(8f);
        float between = (sr > pr ? RowTop(sr) : RowTop(pr)) + 0f; // the row boundary between them
        if (fromEnd && toStart)
        {
            if (bx >= ax + gap * 2)
            {
                // drop down at the successor's start, entering it from above
                float x = Math.Max(ax + gap, bx + Math.Min(S(10f), b.Width / 2));
                if (x > b.Right)
                {
                    x = bx + gap;
                }

                float ty = sr > pr ? b.Top : b.Bottom;
                return [new(ax, ay), new(x, ay), new(x, ty)];
            }

            return [new(ax, ay), new(ax + gap, ay), new(ax + gap, between), new(bx - gap, between), new(bx - gap, by), new(bx, by)];
        }

        if (!fromEnd && toStart)
        {
            float x = Math.Min(ax, bx) - gap;
            return [new(ax, ay), new(x, ay), new(x, by), new(bx, by)];
        }

        if (fromEnd && !toStart)
        {
            float x = Math.Max(ax, bx) + gap;
            return [new(ax, ay), new(x, ay), new(x, by), new(bx, by)];
        }

        // start to finish
        if (bx <= ax - gap * 2)
        {
            return [new(ax, ay), new(ax - gap, ay), new(ax - gap, by), new(bx, by)];
        }

        return [new(ax, ay), new(ax - gap, ay), new(ax - gap, between), new(bx + gap, between), new(bx + gap, by), new(bx, by)];
    }

    #endregion

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tip?.Dispose();
            CancelEdit();
        }

        base.Dispose(disposing);
    }
}
