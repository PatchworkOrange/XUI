using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Scheduling;

public partial class XGantt
{
    #region Selection

    private readonly List<GanttTask> _selection = [];

    private GanttTask? _focused;
    private GanttTask? _anchor;
    private GanttDependency? _selLink;

    /// <summary>
    /// The task with the keyboard focus (the last one clicked).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public GanttTask? FocusedTask
    {
        get => _focused;
        set => SelectTask(value);
    }

    /// <summary>
    /// Selected tasks in outline order.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<GanttTask> SelectedTasks => _selection.OrderBy(t => t.Id).ToList();

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public GanttDependency? SelectedDependency
    {
        get => _selLink;
        set
        {
            if (_selLink == value)
            {
                return;
            }

            _selLink = value;
            if (value != null)
            {
                _selection.Clear();
            }

            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Selects a task (Ctrl-style <paramref name="toggle"/> or Shift-style <paramref name="extend"/>) and scrolls it into view.
    /// </summary>
    public void SelectTask(GanttTask? t, bool toggle = false, bool extend = false)
    {
        _selLink = null;
        if (t == null)
        {
            _selection.Clear();
            _focused = _anchor = null;
        }
        else if (extend && _anchor != null && _rowOf.TryGetValue(_anchor, out var a) && _rowOf.TryGetValue(t, out var b))
        {
            _selection.Clear();
            for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++)
            {
                _selection.Add(_rows[i]);
            }

            _focused = t;
        }
        else if (toggle)
        {
            if (!_selection.Remove(t))
            {
                _selection.Add(t);
            }

            _focused = t;
            _anchor = t;
        }
        else
        {
            _selection.Clear();
            _selection.Add(t);
            _focused = _anchor = t;
        }

        if (t != null && _rowOf.ContainsKey(t))
        {
            ScrollToTask(t, chart: false);
        }

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion
    #region Hit testing

    private bool _splitMode;

    /// <summary>
    /// The split tool: while on, clicking a task's bar splits it there (a one-day pause) and turns the tool off.
    /// Escape cancels. Bind it to a "Split task" button.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SplitMode
    {
        get => _splitMode;
        set
        {
            _splitMode = value && _allowEdit;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    private Hit HitTest(Point p)
    {
        EnsureLayout();
        if (_showGrid && SplitterRect.Contains(p))
        {
            return new(HitKind.Splitter);
        }

        if (_showGrid && GridRect.Contains(p))
        {
            var cols = GridColumns();
            if (p.Y < HeaderH)
            {
                foreach (var c in cols)
                {
                    if (Math.Abs(p.X - c.Bounds.Right) <= S(4))
                    {
                        return new(HitKind.ColumnEdge, Column: c.Col);
                    }
                }

                return new(HitKind.Header);
            }

            int row = RowAt(p.Y);
            if (row < 0)
            {
                return new(HitKind.None);
            }

            var task = _rows[row];
            foreach (var c in cols)
            {
                if (p.X < c.Bounds.Left || p.X >= c.Bounds.Right)
                {
                    continue;
                }

                if (c.Col == GanttColumns.Name && task.IsSummary)
                {
                    int cx = c.Bounds.Left + S(8) + task.Level * S(16);
                    if (p.X >= cx - S(4) && p.X < cx + S(16))
                    {
                        return new(HitKind.Chevron, row, task, c.Col);
                    }
                }

                return new(HitKind.Cell, row, task, c.Col);
            }

            return new(HitKind.Row, row, task);
        }

        var cr = ChartRect;
        if (!cr.Contains(p))
        {
            return new(HitKind.None);
        }

        if (p.Y < HeaderH)
        {
            return new(HitKind.ChartHeader);
        }

        // link handles of the hovered bar
        if (_hotTask != null && _allowEdit && !_hotTask.IsSummary && _rowOf.TryGetValue(_hotTask, out var hr))
        {
            var hs = LinkHandles(_hotTask, BarBounds(_hotTask, hr));
            for (int i = 0; i < 2; i++)
            {
                if (Math.Abs(p.X - hs[i].X) <= S(6) && Math.Abs(p.Y - hs[i].Y) <= S(6))
                {
                    return new(i == 0 ? HitKind.LinkStart : HitKind.LinkEnd, hr, _hotTask);
                }
            }
        }

        int r = RowAt(p.Y);
        if (r >= 0)
        {
            var task = _rows[r];
            var b = BarBounds(task, r);
            var zone = RectangleF.Inflate(b, S(1f), S(3f));
            if (task.IsSummary)
            {
                zone = RectangleF.FromLTRB(b.Left, b.Top - S(3f), b.Right, b.Bottom + S(8f));
            }

            if (_allowEdit && !task.IsSummary && !task.IsMilestone && !task.IsSplit)
            {
                float px = b.Left + b.Width * task.Progress / 100f;
                if (Math.Abs(p.X - px) <= S(6) && p.Y >= b.Bottom - S(2) && p.Y <= b.Bottom + S(8))
                {
                    return new(HitKind.Progress, r, task);
                }
            }

            if (zone.Contains(p))
            {
                if (_allowEdit && !task.IsSummary && !task.IsMilestone)
                {
                    float grip = Math.Min(S(6f), b.Width / 4);
                    if (grip >= 2 && p.X < b.Left + grip && !task.IsSplit)
                    {
                        return new(HitKind.ResizeStart, r, task);
                    }

                    if (grip >= 2 && p.X >= b.Right - grip)
                    {
                        return new(HitKind.ResizeEnd, r, task);
                    }

                    if (task.IsSplit && !_splitMode)
                    {
                        // a later part: dragging it changes the pause before it
                        var segs = SegmentBounds(task, r);
                        for (int i = 1; i < segs.Count; i++)
                        {
                            if (p.X >= segs[i].Left && p.X < segs[i].Right)
                            {
                                return new(HitKind.Segment, r, task, Part: i);
                            }
                        }
                    }
                }

                return new(HitKind.Bar, r, task);
            }
        }

        foreach (var d in _deps)
        {
            var pts = LinkPath(d);
            if (pts == null)
            {
                continue;
            }

            for (int i = 0; i < pts.Length - 1; i++)
            {
                if (DistanceToSegment(p, pts[i], pts[i + 1]) <= S(4f))
                {
                    return new(HitKind.Link, Link: d);
                }
            }
        }

        return r >= 0 ? new(HitKind.Row, r, _rows[r]) : new(HitKind.None);
    }

    private static float DistanceToSegment(PointF p, PointF a, PointF b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        float len = dx * dx + dy * dy;
        float t = len == 0 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / len, 0, 1);
        float x = a.X + t * dx - p.X;
        float y = a.Y + t * dy - p.Y;
        return MathF.Sqrt(x * x + y * y);
    }

    #endregion
    #region Mouse
    private int _dragPart;

    private GanttSplit[]? _dragSplits;
    private bool _dragJoin;
    private GanttTask? _dropTarget;
    private GanttDropPosition _dropPos;
    private DragKind _drag;
    private bool _dragStarted;
    private Point _downPoint;
    private GanttTask? _dragTask;
    private GanttColumns _dragColumn;
    private int _dragOrigin;
    private DateTime _panOrigin;
    private Dictionary<GanttTask, (DateTime Start, int Duration, int Progress, DateTime? Constraint)>? _snapshot;
    private bool _linkFromStart;
    private Point _linkPoint;
    private GanttTask? _linkTarget;
    private int _hotRow = -1;
    private GanttTask? _hotTask;
    private bool _splitHot;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        CommitEdit();
        _tip?.Hide(this);
        var hit = HitTest(e.Location);
        _downPoint = e.Location;
        _dragStarted = false;
        if (e.Button == MouseButtons.Right)
        {
            if (hit.Link != null)
            {
                SelectedDependency = hit.Link;
            }
            else if (hit.Task != null && !_selection.Contains(hit.Task))
            {
                SelectTask(hit.Task);
            }

            return;
        }

        if (e.Button == MouseButtons.Middle && ChartRect.Contains(e.Location))
        {
            _drag = DragKind.Pan;
            _panOrigin = _viewStart;
            _dragOrigin = _scrollY;
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_splitMode)
        {
            _splitMode = false;
            if (hit.Task is { } st
                && hit.Kind is HitKind.Bar or HitKind.Segment or HitKind.ResizeEnd or HitKind.ResizeStart or HitKind.Progress)
            {
                SelectTask(st);
                if (!SplitTask(st, DateAt(e.X).Date))
                {
                    (_tip ??= new XToolTip()).ShowAt(
                        "Split inside the task's work (not on its first or last day).",
                        this,
                        new Point(e.X + S(14), e.Y + S(18)),
                        2500);
                }
            }

            Cursor = Cursors.Default;
            Invalidate();
            return;
        }

        switch (hit.Kind)
        {
            case HitKind.Splitter:
                _drag = DragKind.Splitter;
                _dragOrigin = _gridWidth;
                return;
            case HitKind.ColumnEdge:
                _drag = DragKind.Column;
                _dragColumn = hit.Column;
                _dragOrigin = GetColumnWidth(hit.Column);
                return;
            case HitKind.Chevron:
                hit.Task!.Expanded = !hit.Task.Expanded;
                SelectTask(hit.Task);
                return;
            case HitKind.Link:
                SelectedDependency = hit.Link;
                if (e.Clicks >= 2)
                {
                    ShowContextMenu(e.Location);
                }

                return;
            case HitKind.LinkStart or HitKind.LinkEnd:
                _drag = DragKind.Link;
                _dragTask = hit.Task;
                _linkFromStart = hit.Kind == HitKind.LinkStart;
                _linkPoint = e.Location;
                _linkTarget = null;
                return;
        }

        if (hit.Task == null)
        {
            if (hit.Kind is HitKind.Row or HitKind.None && ChartRect.Contains(e.Location))
            {
                _drag = DragKind.Pan;
                _panOrigin = _viewStart;
                _dragOrigin = _scrollY;
            }

            return;
        }

        bool ctrl = ModifierKeys.HasFlag(Keys.Control);
        bool shift = ModifierKeys.HasFlag(Keys.Shift);
        if (!(_selection.Contains(hit.Task)
            && !ctrl
            && !shift
            && e.Clicks == 1
            && hit.Kind is HitKind.Bar or HitKind.ResizeStart or HitKind.ResizeEnd or HitKind.Progress or HitKind.Cell or HitKind.Segment))
        {
            SelectTask(hit.Task, ctrl, shift);
        }

        if (hit.Kind == HitKind.Cell)
        {
            _focusCol = hit.Column;
        }

        if (e.Clicks >= 2)
        {
            var args = new GanttTaskCancelEventArgs(hit.Task);
            TaskDoubleClick?.Invoke(this, args);
            if (args.Cancel)
            {
                return;
            }

            if (hit.Kind == HitKind.Cell && _showGrid)
            {
                BeginEdit(hit.Task, hit.Column);
            }
            else
            {
                ShowTaskEditor(hit.Task);
            }

            return;
        }

        TaskClick?.Invoke(this, new GanttTaskEventArgs(hit.Task));
        if (!_allowEdit || ctrl || shift)
        {
            if (hit.Kind is HitKind.Row && ChartRect.Contains(e.Location))
            {
                _drag = DragKind.Pan;
                _panOrigin = _viewStart;
                _dragOrigin = _scrollY;
            }

            return;
        }

        _drag = hit.Kind switch
        {
            HitKind.Bar => DragKind.Move,
            HitKind.ResizeStart => DragKind.ResizeStart,
            HitKind.ResizeEnd => DragKind.ResizeEnd,
            HitKind.Progress => DragKind.Progress,
            HitKind.Segment => DragKind.Segment,
            HitKind.Row when ChartRect.Contains(e.Location) => DragKind.Pan,
            HitKind.Cell => DragKind.Row,
            _ => DragKind.None,
        };
        if (_drag == DragKind.Pan)
        {
            _panOrigin = _viewStart;
            _dragOrigin = _scrollY;
        }

        if (_drag is DragKind.Move or DragKind.ResizeStart or DragKind.ResizeEnd or DragKind.Progress or DragKind.Row or DragKind.Segment)
        {
            _dragTask = hit.Task;
        }

        if (_drag == DragKind.Segment)
        {
            _dragPart = hit.Part;
            _dragSplits = [.. hit.Task.Splits];
            _dragJoin = false;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag == DragKind.None)
        {
            var hit = HitTest(e.Location);
            int row = hit.Row;
            var hotTask = hit.Kind is HitKind.Bar
                or HitKind.ResizeStart
                or HitKind.ResizeEnd
                or HitKind.Progress
                or HitKind.LinkStart
                or HitKind.LinkEnd
                or HitKind.Segment
                ? hit.Task
                : null;
            // keep the handles while the pointer travels from the bar to them
            if (hotTask == null && _hotTask != null && hit.Kind == HitKind.Row && hit.Task == _hotTask)
            {
                hotTask = _hotTask;
            }

            bool split = hit.Kind == HitKind.Splitter;
            if (row != _hotRow || hotTask != _hotTask || split != _splitHot)
            {
                _hotRow = row;
                _hotTask = hotTask;
                _splitHot = split;
                Invalidate();
            }

            Cursor = _splitMode
                && hit.Task != null
                && !hit.Task.IsSummary
                && hit.Kind is HitKind.Bar
                    or HitKind.Segment
                    or HitKind.ResizeEnd
                    or HitKind.ResizeStart
                    or HitKind.Progress ? Cursors.VSplit : hit.Kind switch
                    {
                        HitKind.Splitter
                            or HitKind.ColumnEdge
                            or HitKind.ResizeStart
                            or HitKind.ResizeEnd
                            or HitKind.Progress
                            or HitKind.Segment => Cursors.SizeWE,
                        HitKind.Bar when _allowEdit => Cursors.SizeAll,
                        HitKind.LinkStart or HitKind.LinkEnd => Cursors.Cross,
                        HitKind.Link or HitKind.Chevron => Cursors.Hand,
                        _ => Cursors.Default,
                    };
            if (UsageAt(e.Location) is { } use)
            {
                if (!Equals(_tipKey, use))
                {
                    _tipKey = use;
                    (_tip ??= new XToolTip()).ShowAt(UsageTip(use.Resource, use.Day), this, new Point(e.X + S(14), e.Y + S(18)), 6000);
                }

                return;
            }

            UpdateTip(hit, e.Location);
            return;
        }

        if (e.Button == MouseButtons.None)
        {
            EndDrag(false);
            return;
        }

        if (!_dragStarted)
        {
            var sz = SystemInformation.DragSize;
            if (Math.Abs(e.X - _downPoint.X) < sz.Width && Math.Abs(e.Y - _downPoint.Y) < sz.Height)
            {
                return;
            }

            _dragStarted = true;
            _tip?.Hide(this);
            _tipKey = null;
            if (_drag is DragKind.Move or DragKind.ResizeStart or DragKind.ResizeEnd or DragKind.Progress or DragKind.Segment)
            {
                TakeSnapshot();
            }
        }

        float dpi = DeviceDpi / 96f;
        switch (_drag)
        {
            case DragKind.Splitter:
                GridWidth = _dragOrigin + (int)Math.Round((e.X - _downPoint.X) / dpi);
                break;
            case DragKind.Column:
                SetColumnWidth(_dragColumn, _dragOrigin + (int)Math.Round((e.X - _downPoint.X) / dpi));
                break;
            case DragKind.Pan:
                _viewStart = _panOrigin.AddDays(-(e.X - _downPoint.X) / Math.Max(0.01, DayPx));
                _viewInit = true;
                SetScrollY(_dragOrigin - (e.Y - _downPoint.Y));
                Cursor = Cursors.SizeAll;
                Relayout();
                break;
            case DragKind.Row:
                UpdateRowDrop(e.Location);
                AutoScroll(e.Location);
                Invalidate();
                break;
            case DragKind.Link:
                _linkPoint = e.Location;
                var h = HitTest(e.Location);
                var target = h.Task is { IsSummary: false } tt
                    && tt != _dragTask
                    && h.Kind is HitKind.Bar or HitKind.ResizeStart or HitKind.ResizeEnd or HitKind.Progress or HitKind.Row
                    ? tt
                    : null;
                _linkTarget = target;
                AutoScroll(e.Location);
                Invalidate();
                break;
            default:
                DragTask(e.Location);
                AutoScroll(e.Location);
                break;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right)
        {
            ShowContextMenu(e.Location);
            return;
        }

        EndDrag(true);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_drag == DragKind.None)
        {
            _hotRow = -1;
            _hotTask = null;
            _splitHot = false;
        }

        _tip?.Hide(this);
        _tipKey = null;
        Invalidate();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture && _drag != DragKind.None && MouseButtons == MouseButtons.None)
        {
            EndDrag(true);
        }
    }

    private void AutoScroll(Point p)
    {
        var cr = ChartRect;
        if (p.Y < HeaderH + S(12))
        {
            SetScrollY(_scrollY - RowH / 2);
        }
        else if (p.Y > cr.Bottom - S(12))
        {
            SetScrollY(_scrollY + RowH / 2);
        }

        if (p.X < cr.Left + S(16) && p.X >= cr.Left - S(40))
        {
            _viewStart = _viewStart.AddDays(-Math.Max(0.25, S(10) / DayPx));
            Relayout();
        }
        else if (p.X > cr.Right - S(16))
        {
            _viewStart = _viewStart.AddDays(Math.Max(0.25, S(10) / DayPx));
            Relayout();
        }
    }

    private Memento? _dragMemento;

    private void TakeSnapshot()
    {
        _snapshot = _all.ToDictionary(t => t, t => (t.Start, t.Duration, t.Progress, t.StartConstraint));
        _dragMemento = CaptureState((_drag switch
        {
            DragKind.Move => "Move ",
            DragKind.Progress => "Progress of ",
            DragKind.Segment => "Change split of ",
            _ => "Resize "
        }) + _dragTask?.Name);
    }

    private void PushUndo(Memento? m)
    {
        if (m == null || _undoLimit == 0 || _restoring || _groupDepth > 0)
        {
            return;
        }

        _undo.Add(m);
        _redo.Clear();
        TrimUndo();
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RestoreSnapshot()
    {
        if (_snapshot == null)
        {
            return;
        }

        foreach (var (t, v) in _snapshot)
        {
            t.SetComputed(v.Start, t.End);
            t.SetDurationSilently(v.Duration);
            t.SetProgressSilently(v.Progress);
            t.SetConstraintSilently(v.Constraint);
        }

        Reschedule();
    }

    private bool HasPredecessors(GanttTask t) => _deps.Any(d => d.Successor == t && GanttEngine.IsActive(d));

    /// <summary>
    /// Puts a task's start where a drag or edit wants it: linked auto tasks get a "start no earlier than".
    /// </summary>
    private void PlaceStart(GanttTask t, DateTime start)
    {
        t.SetComputed(start.Date, t.End);
        if (!t.Manual && HasPredecessors(t))
        {
            t.SetConstraintSilently(start.Date);
        }
    }

    /// <summary>
    /// Live drag: changes the task silently and re-runs the engine so linked tasks follow.
    /// </summary>
    private void DragTask(Point p)
    {
        var t = _dragTask;
        if (t == null || _snapshot == null)
        {
            return;
        }

        var orig = _snapshot[t];
        int days = (int)Math.Round((p.X - _downPoint.X) / Math.Max(0.01, DayPx));
        // restore first so each step is computed from the original
        foreach (var (task, v) in _snapshot)
        {
            task.SetComputed(v.Start, task.End);
            task.SetDurationSilently(v.Duration);
            task.SetProgressSilently(v.Progress);
            task.SetConstraintSilently(v.Constraint);
        }

        switch (_drag)
        {
            case DragKind.Move:
                if (t.IsSummary)
                {
                    foreach (var c in t.Descendants().Where(c => !c.IsSummary))
                    {
                        PlaceStart(c, _snapshot[c].Start.AddDays(days));
                    }
                }
                else
                {
                    var ns = orig.Start.AddDays(days);
                    // auto tasks can't start on a non-working day; skip ahead in the drag direction
                    if (!t.Manual && t.Duration > 0)
                    {
                        for (int g = 0; g < 14 && !Calendar.IsWorkDay(ns); g++)
                        {
                            ns = ns.AddDays(days >= 0 ? 1 : -1);
                        }
                    }

                    PlaceStart(t, ns);
                }

                break;
            case DragKind.ResizeEnd:
                {
                    var cal = GanttEngine.CalendarOf(t, Calendar);
                    if (t.IsSplit)
                    {
                        // only the last part grows or shrinks
                        int before = t.Splits[^1].After;
                        var lastStart = t.Segments[^1].Start;
                        var origEnd = cal.EndOf(lastStart, orig.Duration - before);
                        t.SetDurationSilently(before + Math.Max(1, cal.WorkDaysBetween(lastStart, origEnd.AddDays(days))));
                    }
                    else
                    {
                        var origEnd = cal.EndOf(orig.Start, orig.Duration);
                        t.SetDurationSilently(Math.Max(1, cal.WorkDaysBetween(t.Start, origEnd.AddDays(days))));
                    }

                    break;
                }

            case DragKind.ResizeStart:
                {
                    var cal = GanttEngine.CalendarOf(t, Calendar);
                    var origEnd = cal.EndOf(orig.Start, orig.Duration);
                    var ns = cal.NextWorkDay(orig.Start.AddDays(days));
                    if (ns >= origEnd)
                    {
                        ns = cal.AddWorkDays(origEnd, -1);
                    }

                    PlaceStart(t, ns);
                    t.SetDurationSilently(Math.Max(1, cal.WorkDaysBetween(ns, origEnd)));
                    break;
                }

            case DragKind.Segment when _dragSplits != null && _dragPart > 0 && _dragPart <= _dragSplits.Length:
                {
                    // the pause before the dragged part takes the difference (dragging it all the way back joins the parts)
                    var cal = GanttEngine.CalendarOf(t, Calendar);
                    var splits = (GanttSplit[])_dragSplits.Clone();
                    var sp = splits[_dragPart - 1];
                    t.SetSplitsSilently(_dragSplits);
                    var segStart = GanttEngine.Segments(t, t.Start, cal)[_dragPart].Start;
                    int len = sp.Length + cal.WorkDaysBetween(segStart, segStart.AddDays(days));
                    _dragJoin = len <= 0;
                    splits[_dragPart - 1] = sp with
                    {
                        Length = Math.Max(1, len)
                    };
                    t.SetSplitsSilently(splits);
                    break;
                }

            case DragKind.Progress:
                if (_rowOf.TryGetValue(t, out var row))
                {
                    var b = BarBounds(t, row);
                    t.SetProgressSilently((int)Math.Round(Math.Clamp((p.X - b.Left) / Math.Max(1f, b.Width), 0, 1) * 100));
                }

                break;
        }

        Reschedule();
        ShowDragTip(t, p);
    }

    private void ShowDragTip(GanttTask t, Point p)
    {
        var ci = CultureInfo.CurrentCulture;
        string text = _drag == DragKind.Progress ? $"{t.Progress}% complete"
            : t.IsMilestone ? t.Start.ToString("D", ci)
            : $"{t.Start.ToString("ddd d MMM", ci)} – {t.Finish.ToString("ddd d MMM", ci)}\n{DurationText(t.Duration)}";
        (_tip ??= new XToolTip()).ShowAt(text, this, new Point(p.X + S(14), p.Y + S(18)), 4000);
        _tipKey = "drag";
    }

    private void EndDrag(bool commit)
    {
        var kind = _drag;
        _drag = DragKind.None;
        Cursor = Cursors.Default;
        if (_tipKey as string == "drag")
        {
            _tip?.Hide(this);
            _tipKey = null;
        }

        if (kind == DragKind.Row)
        {
            var target = _dropTarget;
            _dropTarget = null;
            Invalidate();
            if (commit && _dragStarted && target != null)
            {
                MoveTasks(SelectedTasks, target, _dropPos);
            }
            else if (!_dragStarted && _dragTask != null && _selection.Count > 1)
            {
                SelectTask(_dragTask);
            }

            _dragTask = null;
            return;
        }

        if (kind == DragKind.Link)
        {
            var from = _dragTask;
            var to = _linkTarget;
            _dragTask = null;
            _linkTarget = null;
            Invalidate();
            if (!commit || from == null || to == null)
            {
                return;
            }

            bool leftHalf = _rowOf.TryGetValue(to, out var tr) && _linkPoint.X < BarBounds(to, tr).Left + BarBounds(to, tr).Width / 2;
            var type = _linkFromStart
                ? (leftHalf ? GanttLinkType.StartToStart : GanttLinkType.StartToFinish)
                : (leftHalf ? GanttLinkType.FinishToStart : GanttLinkType.FinishToFinish);
            if (AddDependency(from, to, type) is { } dep)
            {
                SelectedDependency = dep;
            }
            else
            {
                (_tip ??= new XToolTip()).ShowAt(
                    "Those tasks can't be linked (the link would make a loop).",
                    this,
                    new Point(_linkPoint.X + S(14), _linkPoint.Y + S(18)),
                    2500);
            }

            return;
        }

        if (kind == DragKind.Segment)
        {
            var t = _dragTask;
            var orig = _dragSplits;
            _dragTask = null;
            _dragSplits = null;
            _snapshot = null;
            if (t == null || orig == null)
            {
                Invalidate();
                return;
            }

            if (!commit || !_dragStarted)
            {
                t.SetSplitsSilently(orig);
                Reschedule();
                return;
            }

            if (_dragJoin)
            {
                t.SetSplitsSilently(t.Splits.Where((_, i) => i != _dragPart - 1).ToList());
            }

            if (t.Splits.SequenceEqual(orig))
            {
                Reschedule();
                return;
            }

            Reschedule();
            PushUndo(_dragMemento);
            _dragMemento = null;
            TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
            return;
        }

        if (kind is DragKind.Move or DragKind.ResizeStart or DragKind.ResizeEnd or DragKind.Progress)
        {
            var t = _dragTask;
            _dragTask = null;
            var snap = _snapshot;
            _snapshot = null;
            if (snap == null || t == null)
            {
                Invalidate();
                return;
            }

            if (!commit)
            {
                _snapshot = snap;
                RestoreSnapshot();
                _snapshot = null;
                return;
            }

            var o = snap[t];
            if (t.Start == o.Start
                && t.Duration == o.Duration
                && t.Progress == o.Progress
                && (!t.IsSummary || t.Descendants().All(c => c.Start == snap[c].Start)))
            {
                return;
            }

            var changeKind = kind switch
            {
                DragKind.Move => GanttChangeKind.Move,
                DragKind.Progress => GanttChangeKind.Progress,
                _ => GanttChangeKind.Resize
            };
            var args = new GanttTaskChangingEventArgs(t, changeKind, t.Start, t.Duration, t.Progress);
            TaskChanging?.Invoke(this, args);
            if (args.Cancel)
            {
                _snapshot = snap;
                RestoreSnapshot();
                _snapshot = null;
                return;
            }

            if (args.NewStart != t.Start || args.NewDuration != t.Duration || args.NewProgress != t.Progress)
            {
                PlaceStart(t, args.NewStart);
                if (!t.IsSummary)
                {
                    t.SetDurationSilently(args.NewDuration);
                }

                t.SetProgressSilently(args.NewProgress);
                Reschedule();
            }

            PushUndo(_dragMemento);
            _dragMemento = null;
            TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
            return;
        }

        if (kind != DragKind.None)
        {
            Invalidate();
        }

        _dragTask = null;
    }

    private void PaintLinkDrag(Graphics g, XTheme t)
    {
        if (_drag != DragKind.Link || _dragTask == null || !_dragStarted || !_rowOf.TryGetValue(_dragTask, out var row))
        {
            return;
        }

        var hs = LinkHandles(_dragTask, BarBounds(_dragTask, row));
        var from = _linkFromStart ? hs[0] : hs[1];
        if (_linkTarget != null && _rowOf.TryGetValue(_linkTarget, out var tr))
        {
            var b = BarBounds(_linkTarget, tr);
            Painter.DrawShape(g, t.Accent, S(2f), RectangleF.Inflate(b, S(3f), S(3f)), S(5f), CornerShape);
        }

        using var p = new Pen(t.Accent, S(1.5f))
        {
            DashStyle = DashStyle.Dash,
            EndCap = LineCap.ArrowAnchor
        };
        g.DrawLine(p, from, _linkPoint);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        CommitEdit();
        if (!ModifierKeys.HasFlag(Keys.Control) && UsageWheel(e.Location, e.Delta))
        {
            return;
        }

        if (ModifierKeys.HasFlag(Keys.Control))
        {
            ZoomAround(_dayWidth * (e.Delta > 0 ? 1.25f : 0.8f), ChartRect.Contains(e.Location) ? e.X : null);
            return;
        }

        if (ModifierKeys.HasFlag(Keys.Shift) && _gbar.Visible && GridRect.Contains(e.Location))
        {
            SetGridScroll(_gridScrollX - Math.Sign(e.Delta) * S(60));
            return;
        }

        if (ModifierKeys.HasFlag(Keys.Shift) || !_vbar.Visible && ChartRect.Contains(e.Location))
        {
            _viewStart = _viewStart.AddDays(-Math.Sign(e.Delta) * S(60) / Math.Max(0.01, DayPx));
            _viewInit = true;
            Relayout();
            return;
        }

        SetScrollY(_scrollY - Math.Sign(e.Delta) * RowH * Math.Max(1, SystemInformation.MouseWheelScrollLines));
    }

    private void UpdateTip(Hit hit, Point p)
    {
        object? key = hit.Kind is HitKind.Bar or HitKind.ResizeStart or HitKind.ResizeEnd or HitKind.Progress
            ? hit.Task
            : hit.Kind == HitKind.Link ? hit.Link : null;
        if (Equals(key, _tipKey))
        {
            return;
        }

        _tipKey = key;
        if (key == null)
        {
            _tip?.Hide(this);
            return;
        }

        var ci = CultureInfo.CurrentCulture;
        var lines = new List<string>();
        if (hit.Link is { } d)
        {
            lines.Add(GanttDependency.Describe(d.Type) + (d.Lag != 0 ? $", lag {d.Lag:+0;-0} d" : ""));
            lines.Add($"From: {d.Predecessor.Name}");
            lines.Add($"To: {d.Successor.Name}");
        }
        else if (hit.Task is { } t)
        {
            lines.Add(t.Name.Length > 0 ? t.Name : "(unnamed task)");
            if (t.IsMilestone)
            {
                lines.Add($"Milestone: {t.Start.ToString("D", ci)}");
            }
            else
            {
                lines.Add($"{t.Start.ToString("ddd d MMM yyyy", ci)} – {t.Finish.ToString("ddd d MMM yyyy", ci)}");
                lines.Add($"{DurationText(t.Duration)}, {t.Progress}% complete");
            }

            lines.Add(t.IsCritical ? "Critical (no slack)" : $"Slack: {DurationText(t.TotalSlack)}");
            if (t.Resources.Count > 0)
            {
                lines.Add("Resources: " + string.Join(", ", t.Resources.Select(r => r.Name)));
            }

            if (t.IsOverallocated && !t.IsSummary)
            {
                var over = t.Resources
                    .Where(r => Enumerable
                        .Range(0, Math.Max(0, (t.End - t.Start).Days))
                        .Any(i => GetResourceLoad(r, t.Start.AddDays(i)) > r.MaxUnits))
                    .Select(r => r.Name);
                lines.Add("Over-allocated: " + string.Join(", ", over));
            }

            if (t.BaselineStart is DateTime bs && !t.IsSummary)
            {
                int slip = Calendar.WorkDaysBetween(t.BaselineEnd ?? bs, t.IsMilestone ? t.Start : t.End);
                lines.Add(slip == 0
                    ? "On baseline"
                    : slip > 0 ? $"{DurationText(slip)} behind baseline" : $"{DurationText(-slip)} ahead of baseline");
            }

            if (t.Manual)
            {
                lines.Add("Manually scheduled");
            }
            else if (t.StartConstraint is DateTime c && HasPredecessors(t))
            {
                lines.Add($"Start no earlier than {c.ToString("d MMM", ci)}");
            }

            if (t.Notes.Length > 0)
            {
                lines.Add(t.Notes);
            }
        }

        (_tip ??= new XToolTip()).ShowAt(string.Join("\n", lines), this, new Point(p.X + S(14), p.Y + S(18)), 8000);
    }

    #endregion

    #region Inline editing

    private TextBox? _editor;

    private GanttTask? _editTask;
    private GanttColumns _editCol;
    private GanttColumns _focusCol = GanttColumns.Name;

    private static bool IsEditable(GanttColumns c) => c is not (GanttColumns.Id
        or GanttColumns.Wbs
        or GanttColumns.None
        or GanttColumns.BaselineStart
        or GanttColumns.BaselineFinish
        or GanttColumns.StartVariance
        or GanttColumns.FinishVariance);

    /// <summary>
    /// "Jack", "Jack [50%]", "Jack 50%" → name and units (100 when not given).
    /// </summary>
    public static bool TryParseAssignment(string text, out string name, out int units)
    {
        units = 100;
        name = (text ?? "").Trim();
        var m = System.Text.RegularExpressions.Regex.Match(name, @"^(.*?)\s*\[?\s*(\d{1,4})\s*%\s*\]?$");
        if (m.Success && m.Groups[1].Value.Trim().Length > 0)
        {
            name = m.Groups[1].Value.Trim();
            units = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            if (units is < 1 or > 1000)
            {
                return false;
            }
        }

        return name.Length > 0;
    }

    /// <summary>
    /// "12", "12d", "12 pd", "96h" (8-hour days) → person-days.
    /// </summary>
    public static bool TryParseWork(string text, out double personDays)
    {
        personDays = 0;
        var s = (text ?? "").Trim().ToLowerInvariant();
        double mult = 1;
        foreach (var (suffix, k) in new[] {
            ("person-days", 1.0),
            ("pd", 1.0),
            ("days", 1.0),
            ("day", 1.0),
            ("d", 1.0),
            ("hours", 1 / 8.0),
            ("hrs", 1 / 8.0),
            ("h", 1 / 8.0) })
        {
            if (s.EndsWith(suffix, StringComparison.Ordinal))
            {
                mult = k;
                s = s[..^suffix.Length].Trim();
                break;
            }
        }

        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out var v)
            && !double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
        {
            return false;
        }

        if (v < 0 || v > 100000)
        {
            return false;
        }

        personDays = v * mult;
        return true;
    }

    /// <summary>
    /// Opens the cell editor (the Name column when that column is hidden or read-only).
    /// </summary>
    public void BeginEdit(GanttTask t, GanttColumns column = GanttColumns.Name, string? initialText = null)
    {
        if (!_allowEdit || !_showGrid)
        {
            return;
        }

        CommitEdit();
        if (!IsEditable(column) || !_columns.HasFlag(column))
        {
            column = GanttColumns.Name;
        }

        if (!_columns.HasFlag(column))
        {
            return;
        }

        if (t.IsSummary
            && column is GanttColumns.Duration
                or GanttColumns.Start
                or GanttColumns.Finish
                or GanttColumns.Progress
                or GanttColumns.Predecessors)
        {
            return;
        }

        ScrollToTask(t, chart: false);
        var cb = GridColumns().First(c => c.Col == column).Bounds;
        if (cb.Left < 0)
        {
            SetGridScroll(_gridScrollX + cb.Left);
        }
        else if (cb.Right > GridW)
        {
            SetGridScroll(_gridScrollX + Math.Min(cb.Left, cb.Right - GridW));
        }

        EnsureLayout();
        _editTask = t;
        _editCol = column;
        _focusCol = column;
        string text = column switch
        {
            GanttColumns.Duration => t.Duration.ToString(CultureInfo.CurrentCulture),
            GanttColumns.Start => t.Start.ToString("d", CultureInfo.CurrentCulture),
            GanttColumns.Finish => t.Finish.ToString("d", CultureInfo.CurrentCulture),
            GanttColumns.Progress => t.Progress.ToString(CultureInfo.CurrentCulture),
            GanttColumns.Work => t.Work.ToString("0.##", CultureInfo.CurrentCulture),
            _ => GetCellText(t, column),
        };
        var ed = _editor = new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            Font = UiFont,
            BackColor = Th.InputBack,
            ForeColor = Th.Text,
            Text = initialText ?? text,
            TextAlign = column is GanttColumns.Duration or GanttColumns.Progress ? HorizontalAlignment.Right : HorizontalAlignment.Left,
        };
        ed.KeyDown += EditorKeyDown;
        ed.LostFocus += (_, _) =>
        {
            if (_editor == ed)
            {
                BeginInvoke(CommitEdit);
            }
        };
        Controls.Add(ed);
        PositionEditor();
        ed.Focus();
        if (initialText != null)
        {
            ed.SelectionStart = ed.Text.Length;
        }
        else
        {
            ed.SelectAll();
        }
    }

    private void PositionEditor()
    {
        if (_editor == null || _editTask == null)
        {
            return;
        }

        var col = GridColumns().FirstOrDefault(c => c.Col == _editCol);
        if (!_rowOf.TryGetValue(_editTask, out var row) || col.Col == GanttColumns.None)
        {
            CancelEdit();
            return;
        }

        int left = Math.Max(0, col.Bounds.Left + S(2));
        if (_editCol == GanttColumns.Name)
        {
            left += S(8) + _editTask.Level * S(16) + S(12);
        }

        int w = Math.Max(S(40), Math.Min(col.Bounds.Right, GridW) - left - S(2));
        int h = _editor.PreferredHeight;
        int y = RowTop(row) + (RowH - h) / 2;
        _editor.SetBounds(left, y, w, h);
        _editor.Visible = y >= HeaderH - S(2) && y + h <= Height - BarW + S(2);
    }

    private void EditorKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Escape:
                e.SuppressKeyPress = true;
                CancelEdit();
                Focus();
                break;
            case Keys.Enter:
                e.SuppressKeyPress = true;
                CommitEdit();
                Focus();
                break;
            case Keys.Tab:
                {
                    e.SuppressKeyPress = true;
                    var t = _editTask;
                    var col = _editCol;
                    CommitEdit();
                    var cols = GridColumns().Select(c => c.Col).Where(IsEditable).ToList();
                    int i = cols.IndexOf(col) + (e.Shift ? -1 : 1);
                    if (t != null && i >= 0 && i < cols.Count)
                    {
                        BeginEdit(t, cols[i]);
                    }
                    else
                    {
                        Focus();
                    }

                    break;
                }

            case Keys.Up or Keys.Down:
                {
                    e.SuppressKeyPress = true;
                    var t = _editTask;
                    var col = _editCol;
                    CommitEdit();
                    if (t != null && _rowOf.TryGetValue(t, out var r))
                    {
                        int nr = Math.Clamp(r + (e.KeyCode == Keys.Up ? -1 : 1), 0, _rows.Count - 1);
                        SelectTask(_rows[nr]);
                        BeginEdit(_rows[nr], col);
                    }

                    break;
                }
        }
    }

    public void CancelEdit()
    {
        var ed = _editor;
        _editor = null;
        _editTask = null;
        if (ed != null)
        {
            Controls.Remove(ed);
            ed.Dispose();
        }
    }

    /// <summary>
    /// Applies the open cell editor (invalid text shows a tip and keeps the old value).
    /// </summary>
    public void CommitEdit()
    {
        if (_editor == null || _editTask == null)
        {
            return;
        }

        var t = _editTask;
        var col = _editCol;
        var text = _editor.Text.Trim();
        var at = _editor.Location;
        CancelEdit();
        string? error = SetCellText(t, col, text);
        if (error != null)
        {
            (_tip ??= new XToolTip()).ShowAt(error, this, new Point(at.X, at.Y + RowH), 3000);
        }
    }

    private static bool TryParseDate(string text, out DateTime d)
    {
        var ci = CultureInfo.CurrentCulture;
        if (DateTime.TryParse(text, ci, DateTimeStyles.AllowWhiteSpaces, out d))
        {
            return true;
        }

        // "Mon 11/16/26": drop a leading day name
        int sp = text.IndexOf(' ');
        return sp > 0 && text[..sp].All(char.IsLetter) && DateTime.TryParse(text[(sp + 1)..], ci, DateTimeStyles.AllowWhiteSpaces, out d);
    }

    /// <summary>
    /// Sets a cell from text as the editor does (dates, "5d" / "2w" durations, "40%", "3FS+2d, 5" predecessors,
    /// "Ann, Bob" resources). Returns null on success or a message saying what was wrong.
    /// </summary>
    public string? SetCellText(GanttTask t, GanttColumns column, string text)
    {
        using var undo = Undoable("Edit " + column);
        text = (text ?? "").Trim();
        switch (column)
        {
            case GanttColumns.Name:
                t.Name = text;
                return null;
            case GanttColumns.Duration:
                if (!GanttEngine.TryParseDuration(text, out int dur))
                {
                    return "Type a duration such as 5, 5d or 2w (0 makes a milestone).";
                }

                return ApplyEdit(t, t.Start, dur, t.Progress);
            case GanttColumns.Start:
                if (!TryParseDate(text, out var s))
                {
                    return "That isn't a date.";
                }

                return ApplyEdit(t, s, t.Duration, t.Progress);
            case GanttColumns.Finish:
                {
                    if (!TryParseDate(text, out var f))
                    {
                        return "That isn't a date.";
                    }

                    if (f.Date < t.Start)
                    {
                        return "The finish can't be before the start.";
                    }

                    int d = t.IsMilestone && f.Date == t.Start ? 0 : Math.Max(1, Calendar.WorkDaysBetween(t.Start, f.Date.AddDays(1)));
                    return ApplyEdit(t, t.Start, d, t.Progress);
                }

            case GanttColumns.Progress:
                if (!int.TryParse(text.TrimEnd('%', ' '), NumberStyles.Integer, CultureInfo.CurrentCulture, out int pct))
                {
                    return "Type a percentage from 0 to 100.";
                }

                return ApplyEdit(t, t.Start, t.Duration, Math.Clamp(pct, 0, 100));
            case GanttColumns.Predecessors:
                return SetPredecessors(t, text);
            case GanttColumns.Resources:
                {
                    if (t.IsSummary)
                    {
                        return "Assign resources to the subtasks.";
                    }

                    var wanted = new List<(GanttResource R, int Units)>();
                    foreach (var part in text.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        if (!TryParseAssignment(part, out var name, out int units))
                        {
                            return $"\"{part}\": type a name, optionally with units such as \"Jack [50%]\".";
                        }

                        var r = GetResource(name);
                        if (!wanted.Any(w => w.R == r))
                        {
                            wanted.Add((r, units));
                        }
                    }

                    BeginUpdate();
                    foreach (var r in t.Resources.ToList())
                    {
                        if (!wanted.Any(w => w.R == r))
                        {
                            t.Unassign(r);
                        }
                    }

                    foreach (var (r, u) in wanted)
                    {
                        if (t.GetUnits(r) != u)
                        {
                            t.Assign(r, u);
                        }
                    }

                    EndUpdate();
                    TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
                    return null;
                }

            case GanttColumns.Work:
                {
                    if (t.IsSummary)
                    {
                        return "A summary task's work is the sum of its subtasks.";
                    }

                    if (!TryParseWork(text, out double pd))
                    {
                        return "Type the work in person-days (12, 12d) or hours (96h).";
                    }

                    t.Work = pd;
                    TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
                    return null;
                }

            case GanttColumns.Calendar:
                {
                    if (t.IsSummary)
                    {
                        return "Summary tasks follow their subtasks.";
                    }

                    var cal = FindCalendar(text);
                    if (cal == null && text.Length > 0 && !text.Equals("Standard", StringComparison.CurrentCultureIgnoreCase))
                    {
                        return "No calendar called \"" + text + "\". Use " + string.Join(
                            ", ",
                            new[] { "Standard" }.Concat(Calendars.Select(c => c.Name))) + ".";
                    }

                    t.Calendar = cal;
                    TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
                    return null;
                }
        }

        return "That column is read-only.";
    }

    /// <summary>
    /// Changes a task's start, duration and progress through TaskChanging / TaskChanged.
    /// </summary>
    private string? ApplyEdit(GanttTask t, DateTime start, int duration, int progress)
    {
        if (t.IsSummary && (start != t.Start || duration != t.Duration))
        {
            return "A summary task's dates come from its subtasks.";
        }

        var args = new GanttTaskChangingEventArgs(t, GanttChangeKind.Edit, start.Date, duration, progress);
        TaskChanging?.Invoke(this, args);
        if (args.Cancel)
        {
            return null;
        }

        BeginUpdate();
        if (args.NewStart != t.Start)
        {
            PlaceStart(t, args.NewStart);
        }

        t.SetDurationSilently(args.NewDuration);
        t.SetProgressSilently(args.NewProgress);
        EndUpdate();
        TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
        return null;
    }

    private string? SetPredecessors(GanttTask t, string text)
    {
        if (!GanttEngine.TryParsePredecessors(text, out var items, out var bad))
        {
            return $"\"{bad}\" isn't a predecessor (try 3, 3SS or 3FS+2d).";
        }

        var byId = _all.ToDictionary(x => x.Id);
        foreach (var (id, _, _) in items)
        {
            if (!byId.TryGetValue(id, out var p))
            {
                return $"There's no task {id}.";
            }

            if (p.IsSummary)
            {
                return $"Task {id} is a summary task; link its subtasks instead.";
            }

            if (p == t)
            {
                return "A task can't depend on itself.";
            }
        }

        var keep = items.Select(i => byId[i.Id]).ToHashSet();
        foreach (var d in _deps.Where(d => d.Successor == t && !keep.Contains(d.Predecessor)).ToList())
        {
            RemoveDependency(d);
        }

        string? error = null;
        foreach (var (id, type, lag) in items)
        {
            if (AddDependency(byId[id], t, type, lag) == null)
            {
                error ??= $"Linking task {id} would make a loop.";
            }
        }

        TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
        return error;
    }

    #endregion

    #region Microsoft Project XML

    /// <summary>
    /// The project as Microsoft Project XML (MSPDI), which Project and most planning tools open.
    /// </summary>
    public string ToProjectXml(string projectName = "Project") => GanttProjectXml.Export(this, projectName);

    private string _projectData = "";

    /// <summary>
    /// Tasks, links and resources designed in Visual Studio (smart tag: Edit tasks…), as Microsoft Project XML. Setting it loads them.
    /// </summary>
    [Browsable(false), System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Advanced), Localizable(true), DefaultValue("")]
    public string ProjectData
    {
        get => _projectData;
        set
        {
            _projectData = value ?? "";
            if (_projectData.Length > 0)
            {
                LoadProjectXml(_projectData);
            }
            else
            {
                Tasks.Clear();
                Resources.Clear();
            }
        }
    }

    public void SaveProjectXml(string path) => File.WriteAllText(
        path,
        ToProjectXml(Path.GetFileNameWithoutExtension(path)),
        new System.Text.UTF8Encoding(false));

    /// <summary>
    /// Replaces everything with a Microsoft Project XML document (one undo step). Throws FormatException on bad input.
    /// </summary>
    public void LoadProjectXml(string xml)
    {
        GanttProjectXml.Import(this, xml);
        ClearSelectionQuiet();
    }

    public void OpenProjectXml(string path) => LoadProjectXml(File.ReadAllText(path));

    private void ClearSelectionQuiet()
    {
        _selection.Clear();
        _focused = _anchor = null;
        _selLink = null;
        _viewInit = false;
        Relayout();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion

    #region Task dialog

    /// <summary>
    /// Raised before the task dialog opens; cancel to show your own.
    /// </summary>
    public event EventHandler<GanttTaskCancelEventArgs>? EditorShowing;

    /// <summary>
    /// Opens <see cref="GanttTaskEditorForm"/> for a task (Shift+F2, double-click a bar). Returns true when OK was pressed.
    /// </summary>
    public bool ShowTaskEditor(GanttTask t)
    {
        if (!_allowEdit)
        {
            return false;
        }

        var args = new GanttTaskCancelEventArgs(t);
        EditorShowing?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        CommitEdit();
        using var f = new GanttTaskEditorForm(this, t);
        return f.ShowDialog(FindForm()) == DialogResult.OK;
    }

    internal void ApplyTaskEditor(GanttTask t, string name, string notes, DateTime start, int duration, int progress, bool manual, int color,
        List<(GanttTask Pred, GanttLinkType Type, int Lag)> links, IEnumerable<string> resources, GanttCalendar? calendar = null, bool effortDriven = false)
    {
        using var u = Undoable("Edit " + (name.Length > 0 ? name : "task"));
        BeginUpdate();
        try
        {
            t.Name = name;
            t.Notes = notes;
            t.ColorSlot = color;
            if (!t.IsSummary)
            {
                t.Manual = manual;
                t.Calendar = calendar;
                t.EffortDriven = effortDriven;
                var keep = links.Select(l => l.Pred).ToHashSet();
                foreach (var d in _deps.Where(d => d.Successor == t && !keep.Contains(d.Predecessor)).ToList())
                {
                    _deps.Remove(d);
                }

                foreach (var (p, type, lag) in links)
                {
                    var existing = _deps.FirstOrDefault(d => d.Predecessor == p && d.Successor == t);
                    if (existing != null)
                    {
                        existing.Type = type;
                        existing.Lag = lag;
                    }
                    else if (!GanttEngine.WouldCycle(_deps, p, t))
                    {
                        AddDependencyQuiet(p, t, type, lag);
                    }
                }
            }

            // the duration typed in the dialog wins over effort-driven recalculation
            var wanted = new List<(GanttResource R, int Units)>();
            foreach (var n in resources.Where(n => n.Trim().Length > 0))
            {
                if (TryParseAssignment(n, out var resName, out int units))
                {
                    var r = GetResource(resName);
                    if (!wanted.Any(w => w.R == r))
                    {
                        wanted.Add((r, units));
                    }
                }
            }

            bool ed = t.EffortDriven;
            t.SetEffortDrivenSilently(false);
            foreach (var r in t.Resources.ToList())
            {
                if (!wanted.Any(w => w.R == r))
                {
                    t.Unassign(r);
                }
            }

            foreach (var (r, pct) in wanted)
            {
                t.Assign(r, pct);
            }

            t.SetEffortDrivenSilently(ed);
        }
        finally
        {
            EndUpdate();
        }

        if (!t.IsSummary)
        {
            ApplyEdit(t, start, duration, progress);
        }
        else
        {
            TaskChanged?.Invoke(this, new GanttTaskEventArgs(t));
        }
    }

    #endregion

    #region Outline commands

    private bool _moving;

    /// <summary>
    /// Deletes the selected tasks (and their subtasks) as one undo step.
    /// </summary>
    public void DeleteSelection()
    {
        if (!_allowEdit || _selection.Count == 0)
        {
            return;
        }

        using var u = Undoable(_selection.Count > 1 ? $"Delete {_selection.Count} tasks" : "Delete " + _selection[0].Name);
        BeginUpdate();
        foreach (var t in SelectedTasks.Where(t => !_selection.Any(s => s.IsAncestorOf(t))))
        {
            DeleteTask(t);
        }

        EndUpdate();
    }

    /// <summary>
    /// Adds a task after <paramref name="after"/> (as its first subtask with <paramref name="asChild"/>), or at the end.
    /// </summary>
    public GanttTask? AddTask(string name = "New task", GanttTask? after = null, bool asChild = false, int duration = 1)
    {
        using var undo = Undoable(duration == 0 ? "Add milestone" : "Add task");
        var start = after?.Start ?? (_all.Count > 0 ? ProjectStart : DateTime.Today);
        var t = new GanttTask(name, Calendar.NextWorkDay(start), duration);
        var args = new GanttTaskCancelEventArgs(t);
        TaskAdding?.Invoke(this, args);
        if (args.Cancel)
        {
            return null;
        }

        if (after == null)
        {
            Tasks.Add(t);
        }
        else if (asChild)
        {
            after.SetExpandedSilently();
            after.Children.Insert(0, t);
            Unlink(after);
        }
        else
        {
            var list = after.Parent?.Children ?? Tasks;
            list.Insert(list.IndexOf(after) + 1, t);
        }

        SelectTask(t);
        TaskAdded?.Invoke(this, new GanttTaskEventArgs(t));
        return t;
    }

    /// <summary>
    /// Deletes a task and its subtasks (raising TaskDeleting); returns false when cancelled.
    /// </summary>
    public bool DeleteTask(GanttTask t)
    {
        using var undo = Undoable("Delete " + t.Name);
        var args = new GanttTaskCancelEventArgs(t);
        TaskDeleting?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        var list = t.Parent?.Children ?? Tasks;
        int row = _rowOf.TryGetValue(t, out var r) ? r : -1;
        list.Remove(t);
        if (_focused == null && _rows.Count > 0 && row >= 0)
        {
            SelectTask(_rows[Math.Min(row, _rows.Count - 1)]);
        }

        return true;
    }

    private void MoveTo(GanttTask t, GanttTaskCollection target, int index)
    {
        _moving = true;
        try
        {
            var from = t.Parent?.Children ?? Tasks;
            from.Remove(t);
            target.Insert(Math.Clamp(index, 0, target.Count), t);
        }
        finally
        {
            _moving = false;
        }
    }

    /// <summary>
    /// Makes the task a subtask of the task above it (Alt+Shift+Right). Links of the new summary are removed.
    /// </summary>
    public bool Indent(GanttTask t)
    {
        using var undo = Undoable("Indent");
        if (!_allowEdit)
        {
            return false;
        }

        var list = t.Parent?.Children ?? Tasks;
        int i = list.IndexOf(t);
        if (i <= 0)
        {
            return false;
        }

        var parent = list[i - 1];
        BeginUpdate();
        if (!parent.IsSummary)
        {
            Unlink(parent);
        }

        MoveTo(t, parent.Children, parent.Children.Count);
        parent.SetExpandedSilently();
        EndUpdate();
        SelectTask(t);
        return true;
    }

    /// <summary>
    /// Moves the task up a level (Alt+Shift+Left); the tasks below it in the same summary become its subtasks.
    /// </summary>
    public bool Outdent(GanttTask t)
    {
        using var undo = Undoable("Outdent");
        if (!_allowEdit || t.Parent == null)
        {
            return false;
        }

        var parent = t.Parent;
        var siblings = parent.Children;
        int i = siblings.IndexOf(t);
        var following = siblings.Skip(i + 1).ToList();
        var grand = parent.Parent?.Children ?? Tasks;
        BeginUpdate();
        if (following.Count > 0 && !t.IsSummary)
        {
            Unlink(t);
        }

        MoveTo(t, grand, grand.IndexOf(parent) + 1);
        foreach (var f in following)
        {
            MoveTo(f, t.Children, t.Children.Count);
        }

        EndUpdate();
        SelectTask(t);
        return true;
    }

    /// <summary>
    /// Moves the task up (-1) or down (+1) among its siblings (Ctrl+Up / Ctrl+Down).
    /// </summary>
    public bool MoveTask(GanttTask t, int direction)
    {
        using var undo = Undoable("Move");
        if (!_allowEdit)
        {
            return false;
        }

        var list = t.Parent?.Children ?? Tasks;
        int i = list.IndexOf(t);
        int j = i + Math.Sign(direction);
        if (j < 0 || j >= list.Count)
        {
            return false;
        }

        BeginUpdate();
        MoveTo(t, list, j);
        EndUpdate();
        SelectTask(t);
        return true;
    }

    /// <summary>
    /// Where a row drag would drop: before / after the row under the pointer, or into it (its middle).
    /// </summary>
    private void UpdateRowDrop(Point p)
    {
        _dropTarget = null;
        if (_rows.Count == 0)
        {
            return;
        }

        int y = Math.Clamp(p.Y, HeaderH, RowTop(_rows.Count) - 1);
        int row = RowAt(y);
        if (row < 0)
        {
            return;
        }

        var t = _rows[row];
        float f = (y - RowTop(row)) / (float)RowH;
        var pos = f < 0.28f ? GanttDropPosition.Before : f > 0.72f ? GanttDropPosition.After : GanttDropPosition.Inside;
        if (pos == GanttDropPosition.After && t.IsSummary && t.Expanded && t.Children.Count > 0)
        {
            t = t.Children[0];
            pos = GanttDropPosition.Before;
        }

        if (!CanMoveTo(SelectedTasks, t, pos))
        {
            return;
        }

        _dropTarget = t;
        _dropPos = pos;
    }

    private bool CanMoveTo(IReadOnlyList<GanttTask> tasks, GanttTask target, GanttDropPosition pos) =>
        tasks.Count > 0 && !tasks.Contains(target) && !tasks.Any(m => m.IsAncestorOf(target));

    /// <summary>
    /// Moves tasks (with their subtasks) before or after <paramref name="target"/>, or makes them its last subtasks
    /// (<see cref="GanttDropPosition.Inside"/>; a plain target becomes a summary and loses its links). One undo step.
    /// </summary>
    public bool MoveTasks(IReadOnlyList<GanttTask> tasks, GanttTask target, GanttDropPosition position)
    {
        var moving = tasks.Where(t => !tasks.Any(o => o.IsAncestorOf(t))).OrderBy(t => t.Id).ToList();
        if (!_allowEdit || !CanMoveTo(moving, target, position))
        {
            return false;
        }

        using var u = Undoable(moving.Count == 1 ? "Move " + moving[0].Name : $"Move {moving.Count} tasks");
        BeginUpdate();
        try
        {
            if (position == GanttDropPosition.Inside)
            {
                if (!target.IsSummary)
                {
                    Unlink(target);
                }

                foreach (var t in moving)
                {
                    MoveTo(t, target.Children, target.Children.Count);
                }

                target.SetExpandedSilently();
            }
            else
            {
                var list = target.Parent?.Children ?? Tasks;
                _moving = true;
                try
                {
                    foreach (var t in moving)
                    {
                        (t.Parent?.Children ?? Tasks).Remove(t);
                    }
                }
                finally
                {
                    _moving = false;
                }

                int at = list.IndexOf(target) + (position == GanttDropPosition.After ? 1 : 0);
                foreach (var t in moving)
                {
                    _moving = true;
                    try
                    {
                        list.Insert(at++, t);
                    }
                    finally
                    {
                        _moving = false;
                    }
                }
            }
        }
        finally
        {
            EndUpdate();
        }

        _selection.Clear();
        _selection.AddRange(moving);
        _focused = moving[^1];
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Links the given tasks one after another, Finish-to-Start (Ctrl+F2).
    /// </summary>
    public int LinkTasks(IReadOnlyList<GanttTask> tasks)
    {
        using var undo = Undoable("Link tasks");
        int n = 0;
        var plain = tasks.Where(t => !t.IsSummary).ToList();
        BeginUpdate();
        for (int i = 1; i < plain.Count; i++)
        {
            if (AddDependencyQuiet(plain[i - 1], plain[i]))
            {
                n++;
            }
        }

        EndUpdate();
        return n;
    }

    private bool AddDependencyQuiet(GanttTask p, GanttTask s, GanttLinkType type = GanttLinkType.FinishToStart, int lag = 0)
    {
        if (_deps.Any(d => d.Predecessor == p && d.Successor == s) || GanttEngine.WouldCycle(_deps, p, s))
        {
            return false;
        }

        var dep = new GanttDependency(p, s, type, lag);
        var args = new GanttDependencyEventArgs(dep);
        DependencyAdding?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        _deps.Add(dep);
        DependencyAdded?.Invoke(this, new GanttDependencyEventArgs(dep));
        return true;
    }

    /// <summary>
    /// Adds a link without the UI checks (for loading data); returns it.
    /// </summary>
    public GanttDependency Link(GanttTask predecessor, GanttTask successor, GanttLinkType type = GanttLinkType.FinishToStart, int lag = 0)
    {
        var dep = new GanttDependency(predecessor, successor, type, lag);
        _deps.Add(dep);
        if (_updating == 0)
        {
            Reschedule();
        }

        return dep;
    }

    #endregion

    #region Keyboard

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up
            or Keys.Down
            or Keys.Left
            or Keys.Right
            or Keys.Home
            or Keys.End
            or Keys.PageUp
            or Keys.PageDown
            or Keys.Enter
            or Keys.Delete
            or Keys.Escape
            or Keys.Insert
            or Keys.Space
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var f = _focused;
        int row = f != null && _rowOf.TryGetValue(f, out var r) ? r : -1;
        int page = Math.Max(1, BodyHeight / RowH - 1);
        void Go(int to)
        {
            if (_rows.Count > 0)
            {
                SelectTask(_rows[Math.Clamp(to, 0, _rows.Count - 1)], false, e.Shift);
            }
        }

        if (e.Alt && e.Shift && f != null)
        {
            if (e.KeyCode == Keys.Right)
            {
                Indent(f);
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.Left)
            {
                Outdent(f);
                e.Handled = true;
                return;
            }
        }

        if (e.Control)
        {
            switch (e.KeyCode)
            {
                case Keys.Z when e.Shift:
                    Redo();
                    break;
                case Keys.Z:
                    Undo();
                    break;
                case Keys.Y:
                    Redo();
                    break;
                case Keys.Up when f != null:
                    MoveTask(f, -1);
                    break;
                case Keys.Down when f != null:
                    MoveTask(f, 1);
                    break;
                case Keys.F2 when e.Shift:
                    {
                        using var u = Undoable("Unlink");
                        foreach (var t in SelectedTasks)
                        {
                            Unlink(t);
                        }
                    }

                    break;
                case Keys.F2:
                    LinkTasks(SelectedTasks);
                    break;
                case Keys.Oemplus or Keys.Add:
                    ZoomAround(_dayWidth * 1.5f, null);
                    break;
                case Keys.OemMinus or Keys.Subtract:
                    ZoomAround(_dayWidth / 1.5f, null);
                    break;
                case Keys.D0 or Keys.NumPad0:
                    ZoomToFit();
                    break;
                case Keys.Home:
                    ScrollToToday();
                    break;
                case Keys.A:
                    _selection.Clear();
                    _selection.AddRange(_rows);
                    Invalidate();
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                    break;
                default:
                    return;
            }

            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Escape when _drag != DragKind.None:
                EndDrag(false);
                break;
            case Keys.Escape when _splitMode:
                SplitMode = false;
                break;
            case Keys.Escape:
                SelectedDependency = null;
                break;
            case Keys.Up:
                Go(row < 0 ? 0 : row - 1);
                break;
            case Keys.Down:
                Go(row + 1);
                break;
            case Keys.PageUp:
                Go(row - page);
                break;
            case Keys.PageDown:
                Go(row + page);
                break;
            case Keys.Home:
                Go(0);
                break;
            case Keys.End:
                Go(_rows.Count - 1);
                break;
            case Keys.Left when f != null:
                if (f.IsSummary && f.Expanded)
                {
                    f.Expanded = false;
                }
                else if (f.Parent != null)
                {
                    SelectTask(f.Parent);
                }

                break;
            case Keys.Right when f is { IsSummary: true }:
                if (!f.Expanded)
                {
                    f.Expanded = true;
                }
                else
                {
                    Go(row + 1);
                }

                break;
            case Keys.Space when f is { IsSummary: true }:
                f.Expanded = !f.Expanded;
                break;
            case Keys.F2 when e.Shift && f != null:
                ShowTaskEditor(f);
                break;
            case Keys.F2 or Keys.Enter when f != null:
                BeginEdit(f, _focusCol);
                break;
            case Keys.Insert when _allowEdit:
                {
                    var t = AddTask("New task", f);
                    if (t != null)
                    {
                        BeginEdit(t, GanttColumns.Name);
                    }

                    break;
                }

            case Keys.Delete when _allowEdit && _selLink != null:
                RemoveDependency(_selLink);
                break;
            case Keys.Delete when _allowEdit && _selection.Count > 0:
                DeleteSelection();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    /// <summary>
    /// Typing over a selected row starts editing its name (or the focused column).
    /// </summary>
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (e.Handled || !_allowEdit || char.IsControl(e.KeyChar) || e.KeyChar == ' ' || _focused == null)
        {
            return;
        }

        BeginEdit(_focused, _focusCol, e.KeyChar.ToString());
        e.Handled = true;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    #endregion

    #region Context menu

    private void ShowContextMenu(Point p)
    {
        var menu = new XContextMenuStrip();
        var hit = HitTest(p);
        var undoItem = new ToolStripMenuItem(CanUndo ? $"Undo {UndoText}" : "Undo", null, (_, _) => Undo())
        {
            Enabled = CanUndo && _allowEdit,
            ShortcutKeyDisplayString = "Ctrl+Z"
        };
        var redoItem = new ToolStripMenuItem(CanRedo ? $"Redo {RedoText}" : "Redo", null, (_, _) => Redo())
        {
            Enabled = CanRedo && _allowEdit,
            ShortcutKeyDisplayString = "Ctrl+Y"
        };
        if (hit.Kind == HitKind.Link && hit.Link is { } d)
        {
            foreach (var type in Enum.GetValues<GanttLinkType>())
            {
                menu.Items.Add(new ToolStripMenuItem(GanttDependency.Describe(type), null, (_, _) => SetDependency(d, type, d.Lag))
                {
                    Checked = d.Type == type,
                    Enabled = _allowEdit
                });
            }

            menu.Items.Add(new ToolStripSeparator());
            var lag = new ToolStripMenuItem("Lag") { Enabled = _allowEdit };
            foreach (int l in new[] { -2, -1, 0, 1, 2, 5, 10 })
            {
                lag.DropDownItems.Add(new ToolStripMenuItem(
                    l == 0 ? "None" : $"{l:+0;-0} days",
                    null,
                    (_, _) => SetDependency(d, d.Type, l))
                { Checked = d.Lag == l });
            }

            menu.Items.Add(lag);
            menu.Items.Add(new ToolStripMenuItem("Delete link", null, (_, _) => RemoveDependency(d))
            {
                Enabled = _allowEdit,
                ShortcutKeyDisplayString = "Del"
            });
        }
        else if (hit.Task is { } t && _selection.Contains(t))
        {
            menu.Items.Add(new ToolStripMenuItem("Task information…", null, (_, _) => ShowTaskEditor(t))
            {
                Enabled = _allowEdit,
                ShortcutKeyDisplayString = "Shift+F2"
            });
            menu.Items.Add(new ToolStripMenuItem("Rename", null, (_, _) => BeginEdit(t, GanttColumns.Name))
            {
                Enabled = _allowEdit && _showGrid,
                ShortcutKeyDisplayString = "F2"
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Insert task", null, (_, _) =>
            {
                var n = AddTask("New task", t);
                if (n != null)
                {
                    BeginEdit(n);
                }
            })
            {
                Enabled = _allowEdit,
                ShortcutKeyDisplayString = "Ins"
            });
            menu.Items.Add(new ToolStripMenuItem("Insert subtask", null, (_, _) =>
            {
                var n = AddTask("New subtask", t, asChild: true);
                if (n != null)
                {
                    BeginEdit(n);
                }
            })
            {
                Enabled = _allowEdit
            });
            menu.Items.Add(new ToolStripMenuItem("Insert milestone", null, (_, _) =>
            {
                var n = AddTask("Milestone", t, duration: 0);
                if (n != null)
                {
                    BeginEdit(n);
                }
            })
            {
                Enabled = _allowEdit
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Indent", null, (_, _) => Indent(t))
            {
                Enabled = _allowEdit,
                ShortcutKeyDisplayString = "Alt+Shift+→"
            });
            menu.Items.Add(new ToolStripMenuItem("Outdent", null, (_, _) => Outdent(t))
            {
                Enabled = _allowEdit && t.Parent != null,
                ShortcutKeyDisplayString = "Alt+Shift+←"
            });
            if (_selection.Count > 1)
            {
                menu.Items.Add(new ToolStripMenuItem("Link selected tasks", null, (_, _) => LinkTasks(SelectedTasks))
                {
                    Enabled = _allowEdit,
                    ShortcutKeyDisplayString = "Ctrl+F2"
                });
            }

            menu.Items.Add(new ToolStripMenuItem("Unlink", null, (_, _) =>
            {
                foreach (var s in SelectedTasks)
                {
                    Unlink(s);
                }
            })
            {
                Enabled = _allowEdit && _deps.Any(x => _selection.Contains(x.Predecessor) || _selection.Contains(x.Successor)),
                ShortcutKeyDisplayString = "Ctrl+Shift+F2"
            });
            if (!t.IsSummary && !t.IsMilestone)
            {
                var at = DateAt(p.X).Date;
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(new ToolStripMenuItem("Split task here", null, (_, _) => SplitTask(t, at))
                {
                    Enabled = _allowEdit
                    && ChartRect.Contains(p)
                    && WorkBefore(t, at) is > 0 and var wb
                    && wb < t.Duration
                });
                menu.Items.Add(new ToolStripMenuItem("Split tool", null, (_, _) => SplitMode = true)
                {
                    Enabled = _allowEdit,
                    ToolTipText = "Click a bar where it should pause"
                });
                if (t.IsSplit)
                {
                    menu.Items.Add(new ToolStripMenuItem("Join split parts", null, (_, _) => JoinSplits(t)) { Enabled = _allowEdit });
                }
            }

            if (!t.IsSummary)
            {
                menu.Items.Add(new ToolStripSeparator());
                var done = new ToolStripMenuItem("Progress") { Enabled = _allowEdit };
                foreach (int v in new[] { 0, 25, 50, 75, 100 })
                {
                    done.DropDownItems.Add(new ToolStripMenuItem($"{v}%", null, (_, _) =>
                    {
                        using var u = Undoable($"Progress {v}%");
                        foreach (var s in SelectedTasks.Where(x => !x.IsSummary))
                        {
                            ApplyEdit(s, s.Start, s.Duration, v);
                        }
                    })
                    {
                        Checked = t.Progress == v
                    });
                }

                menu.Items.Add(done);
                var color = new ToolStripMenuItem("Bar color") { Enabled = _allowEdit };
                for (int i = -1; i < ChartPalette.SlotCount; i++)
                {
                    int slot = i;
                    var sw = new Bitmap(S(12), S(12));
                    using (var g = Graphics.FromImage(sw))
                    {
                        g.Clear(Color.Transparent);
                        using var b = new SolidBrush(ChartPalette.Series(Math.Max(0, slot), Th.IsDark));
                        g.FillRectangle(b, 0, 0, sw.Width - 1, sw.Height - 1);
                    }

                    color.DropDownItems.Add(new ToolStripMenuItem(slot < 0
                        ? "Default"
                        : $"Color {slot + 1}", slot < 0 ? null : sw, (_, _) =>
                    {
                        using var u = Undoable("Bar color");
                        foreach (var s in SelectedTasks)
                        {
                            s.ColorSlot = slot;
                        }
                    })
                    {
                        Checked = t.ColorSlot == slot
                    });
                }

                menu.Items.Add(color);
                menu.Items.Add(new ToolStripMenuItem("Manually scheduled", null, (_, _) =>
                {
                    using var u = Undoable("Manual scheduling");
                    bool v = !t.Manual;
                    foreach (var s in SelectedTasks.Where(x => !x.IsSummary))
                    {
                        s.Manual = v;
                    }
                })
                {
                    Enabled = _allowEdit,
                    Checked = t.Manual
                });
                if (t.StartConstraint != null && HasPredecessors(t))
                {
                    menu.Items.Add(new ToolStripMenuItem("Start as soon as possible", null, (_, _) =>
                    {
                        using var u = Undoable("Start as soon as possible");
                        t.StartConstraint = null;
                    })
                    {
                        Enabled = _allowEdit
                    });
                }
            }

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Scroll to task", null, (_, _) => ScrollToTask(t)));
            menu.Items.Add(new ToolStripMenuItem(
                _selection.Count > 1 ? $"Delete {_selection.Count} tasks" : "Delete task",
                null,
                (_, _) => DeleteSelection())
            {
                Enabled = _allowEdit,
                ShortcutKeyDisplayString = "Del"
            });
        }
        else
        {
            menu.Items.Add(new ToolStripMenuItem("Add task", null, (_, _) =>
            {
                var n = AddTask();
                if (n != null)
                {
                    BeginEdit(n);
                }
            })
            {
                Enabled = _allowEdit,
                ShortcutKeyDisplayString = "Ins"
            });
            menu.Items.Add(new ToolStripSeparator());
            var zoom = new ToolStripMenuItem("Zoom");
            foreach (var z in Enum.GetValues<GanttZoom>())
            {
                zoom.DropDownItems.Add(new ToolStripMenuItem(z.ToString(), null, (_, _) => Zoom = z) { Checked = Zoom == z });
            }

            zoom.DropDownItems.Add(new ToolStripSeparator());
            zoom.DropDownItems.Add(new ToolStripMenuItem(
                "Whole project",
                null,
                (_, _) => ZoomToFit())
            { ShortcutKeyDisplayString = "Ctrl+0" });
            menu.Items.Add(zoom);
            menu.Items.Add(new ToolStripMenuItem(
                "Go to today",
                null,
                (_, _) => ScrollToToday())
            { ShortcutKeyDisplayString = "Ctrl+Home" });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(
                "Critical path",
                null,
                (_, _) => ShowCriticalPath = !ShowCriticalPath)
            { Checked = _showCritical });
            menu.Items.Add(new ToolStripMenuItem("Baseline", null, (_, _) => ShowBaseline = !ShowBaseline) { Checked = _showBaseline });
            menu.Items.Add(new ToolStripMenuItem("Set baseline", null, (_, _) =>
            {
                SetBaseline();
                ShowBaseline = true;
            })
            {
                Enabled = _all.Count > 0
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Resource usage", null, (_, _) => ShowResourceUsage = !ShowResourceUsage)
            {
                Checked = _showUsage,
                Enabled = Resources.Count > 0
            });
            menu.Items.Add(new ToolStripMenuItem(
                "Level resources",
                null,
                (_, _) => LevelResources())
            { Enabled = _allowEdit && _all.Any(x => x.IsOverallocated) });
        }

        if (CanUndo || CanRedo)
        {
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(undoItem);
            menu.Items.Add(redoItem);
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, p);
    }

    #endregion
}
