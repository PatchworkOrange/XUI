using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Scheduling;

/// <summary>
/// The network (PERT) diagram of an <see cref="XGantt"/>: one box per task with its ID, dates, duration, resources and
/// progress, placed in columns by dependency depth with orthogonal arrows for the links, and the critical path
/// highlighted. Shares the Gantt's tasks and selection: click a box to select the task there, double-click to edit it.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Gantt), nameof(Zoom), nameof(ShowCriticalPath), nameof(ShowResources), nameof(ShowSummaryTasks))]
[DefaultProperty(nameof(Gantt)), DefaultEvent(nameof(TaskClick))]
[Description("Network (PERT) diagram of an XGantt's tasks and links, with the critical path.")]
public class XGanttNetwork : XControl
{
    private readonly XScrollBar _vbar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private readonly XScrollBar _hbar = new()
    {
        Orientation = Orientation.Horizontal,
        Visible = false
    };

    private XGantt? _gantt;
    private float _zoom = 1f;
    private bool _critical = true;
    private bool _resources = true;
    private bool _summaries;
    private bool _dirty = true;
    private bool _barsShown;
    private int _sx;
    private int _sy;
    private int _contentW;
    private int _contentH;
    private readonly Dictionary<GanttTask, Rectangle> _boxes = [];
    private readonly List<(GanttDependency Dep, Point[] Path)> _edges = [];
    private GanttTask? _hot;
    private Point _panStart;
    private Point _panOrigin;
    private bool _panning;
    private Font? _font;
    private Font? _bold;
    private float _fontZoom;

    public XGanttNetwork()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        AnimationDuration = 0;
        _vbar.Scroll += (_, _) =>
        {
            _sy = _vbar.Value;
            Invalidate();
        };
        _hbar.Scroll += (_, _) =>
        {
            _sx = _hbar.Value;
            Invalidate();
        };
        Controls.Add(_vbar);
        Controls.Add(_hbar);
    }

    protected override Size DefaultSize => new(640, 360);

    public event EventHandler<GanttTaskEventArgs>? TaskClick;

    /// <summary>
    /// The Gantt chart whose tasks and links are drawn.
    /// </summary>
    [Category("Data"), DefaultValue(null), Description("The Gantt chart whose tasks and links are drawn.")]
    public XGantt? Gantt
    {
        get => _gantt;
        set
        {
            if (_gantt == value)
            {
                return;
            }

            if (_gantt != null)
            {
                _gantt.Rescheduled -= OnGanttChanged;
                _gantt.SelectionChanged -= OnGanttSelection;
            }

            _gantt = value;
            if (_gantt != null)
            {
                _gantt.Rescheduled += OnGanttChanged;
                _gantt.SelectionChanged += OnGanttSelection;
            }

            MarkDirty();
        }
    }

    [Category("Appearance"), DefaultValue(1f), Description("Box and text size (0.4 – 2). Ctrl+wheel zooms.")]
    public float Zoom
    {
        get => _zoom;
        set
        {
            _zoom = Math.Clamp(value, 0.4f, 2f);
            MarkDirty();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowCriticalPath
    {
        get => _critical;
        set
        {
            _critical = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Write the assigned resources in each box.")]
    public bool ShowResources
    {
        get => _resources;
        set
        {
            _resources = value;
            MarkDirty();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Draw summary tasks too (their links are never drawn: summaries can't be linked).")]
    public bool ShowSummaryTasks
    {
        get => _summaries;
        set
        {
            _summaries = value;
            MarkDirty();
        }
    }

    /// <summary>
    /// The box of a task in content coordinates (before scrolling); empty when it isn't drawn.
    /// </summary>
    public Rectangle GetTaskBounds(GanttTask t)
    {
        EnsureLayout();
        return _boxes.TryGetValue(t, out var r) ? r : Rectangle.Empty;
    }

    /// <summary>
    /// The task under a client point.
    /// </summary>
    public GanttTask? TaskAt(Point p)
    {
        EnsureLayout();
        var c = new Point(p.X + _sx, p.Y + _sy);
        foreach (var (t, r) in _boxes)
        {
            if (r.Contains(c))
            {
                return t;
            }
        }

        return null;
    }

    /// <summary>
    /// Column (dependency depth) of each drawn task, for tests and custom layouts.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyDictionary<GanttTask, int> Columns
    {
        get
        {
            EnsureLayout();
            return _columns;
        }
    }

    private readonly Dictionary<GanttTask, int> _columns = [];

    private void OnGanttChanged(object? sender, EventArgs e) => MarkDirty();
    private void OnGanttSelection(object? sender, EventArgs e) => Invalidate();

    private void MarkDirty()
    {
        _dirty = true;
        Invalidate();
    }

    // ---- layout ----

    private int BoxW => (int)(S(196) * _zoom);

    private int BoxH => (int)(S(_resources ? 86 : 70) * _zoom);
    private int GapX => (int)(S(64) * _zoom);
    private int GapY => (int)(S(22) * _zoom);
    private int EdgeGap => (int)(S(20) * _zoom);

    private void EnsureFonts()
    {
        if (_font != null && _fontZoom == _zoom && _font.FontFamily.Name == Font.FontFamily.Name)
        {
            return;
        }

        _font?.Dispose();
        _bold?.Dispose();
        _font = new Font(Font.FontFamily, Math.Max(5f, Font.Size * _zoom), FontStyle.Regular);
        _bold = new Font(Font.FontFamily, Math.Max(5f, Font.Size * _zoom), FontStyle.Bold);
        _fontZoom = _zoom;
    }

    private void EnsureLayout()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        _boxes.Clear();
        _edges.Clear();
        _columns.Clear();
        _contentW = _contentH = 0;
        if (_gantt == null)
        {
            UpdateBars();
            return;
        }

        var tasks = _gantt.AllTasks.Where(t => _summaries || !t.IsSummary).ToList();
        var deps = _gantt.Dependencies
            .Where(d => tasks.Contains(d.Predecessor) && tasks.Contains(d.Successor) && d.Predecessor != d.Successor)
            .ToList();
        var preds = deps.ToLookup(d => d.Successor, d => d.Predecessor);
        // column = longest chain of predecessors (cycles are impossible: the Gantt refuses them)
        var col = new Dictionary<GanttTask, int>();
        int Depth(GanttTask t, int guard)
        {
            if (col.TryGetValue(t, out var c))
            {
                return c;
            }

            int d = guard > tasks.Count ? 0 : preds[t].Select(p => Depth(p, guard + 1) + 1).DefaultIfEmpty(0).Max();
            col[t] = d;
            return d;
        }

        foreach (var t in tasks)
        {
            Depth(t, 0);
        }

        // rows: order each column by the average row of its predecessors (fewer crossings), then outline order
        var rowOf = new Dictionary<GanttTask, double>();
        int maxRows = 0;
        foreach (var group in tasks.GroupBy(t => col[t]).OrderBy(g => g.Key))
        {
            var ordered = group
                .OrderBy(t => preds[t].Any() ? preds[t].Average(p => rowOf.GetValueOrDefault(p)) : double.MaxValue / 2 + t.Id)
                .ThenBy(t => t.Id)
                .ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                rowOf[ordered[i]] = i;
            }

            maxRows = Math.Max(maxRows, ordered.Count);
        }

        foreach (var t in tasks)
        {
            int c = col[t];
            int r = (int)rowOf[t];
            _columns[t] = c;
            _boxes[t] = new Rectangle(EdgeGap + c * (BoxW + GapX), EdgeGap + r * (BoxH + GapY), BoxW, BoxH);
            _contentW = Math.Max(_contentW, _boxes[t].Right + EdgeGap);
            _contentH = Math.Max(_contentH, _boxes[t].Bottom + EdgeGap);
        }

        foreach (var d in deps)
        {
            var a = _boxes[d.Predecessor];
            var b = _boxes[d.Successor];
            bool fromStart = d.Type is GanttLinkType.StartToStart or GanttLinkType.StartToFinish;
            bool toFinish = d.Type is GanttLinkType.FinishToFinish or GanttLinkType.StartToFinish;
            var p1 = new Point(fromStart ? a.Left : a.Right, a.Top + a.Height / 2);
            var p2 = new Point(toFinish ? b.Right : b.Left, b.Top + b.Height / 2);
            int mx = toFinish || fromStart ? Math.Max(p1.X, p2.X) + GapX / 3 : (a.Right + b.Left) / 2;
            if (!toFinish && !fromStart && b.Left <= a.Right)
            {
                mx = a.Right + GapX / 2;
            }

            _edges.Add((d, [p1, new Point(mx, p1.Y), new Point(mx, p2.Y), p2]));
        }

        UpdateBars();
    }

    private void UpdateBars()
    {
        int bar = S(12);
        bool needV = _contentH > Height;
        bool needH = _contentW > Width - (needV ? bar : 0);
        needV = _contentH > Height - (needH ? bar : 0);
        _barsShown = needV || needH;
        _vbar.Visible = needV;
        _hbar.Visible = needH;
        int vw = Width - (needV ? bar : 0);
        int vh = Height - (needH ? bar : 0);
        if (needV)
        {
            _vbar.SetBounds(Width - bar, 0, bar, vh);
            _vbar.Maximum = _contentH;
            _vbar.LargeChange = Math.Max(1, vh);
            _vbar.SmallChange = S(40);
        }

        if (needH)
        {
            _hbar.SetBounds(0, Height - bar, vw, bar);
            _hbar.Maximum = _contentW;
            _hbar.LargeChange = Math.Max(1, vw);
            _hbar.SmallChange = S(40);
        }

        _sx = Math.Clamp(_sx, 0, Math.Max(0, _contentW - vw));
        _sy = Math.Clamp(_sy, 0, Math.Max(0, _contentH - vh));
        if (needV)
        {
            _vbar.Value = _sy;
        }

        if (needH)
        {
            _hbar.Value = _sx;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!_dirty)
        {
            UpdateBars();
        }

        Invalidate();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        MarkDirty();
    }

    /// <summary>
    /// Scrolls so the task's box is in view.
    /// </summary>
    public void ScrollToTask(GanttTask t)
    {
        EnsureLayout();
        if (!_boxes.TryGetValue(t, out var r))
        {
            return;
        }

        int vw = Width - (_vbar.Visible ? S(12) : 0);
        int vh = Height - (_hbar.Visible ? S(12) : 0);
        if (r.Left < _sx)
        {
            _sx = r.Left - EdgeGap;
        }
        else if (r.Right > _sx + vw)
        {
            _sx = r.Right + EdgeGap - vw;
        }

        if (r.Top < _sy)
        {
            _sy = r.Top - EdgeGap;
        }
        else if (r.Bottom > _sy + vh)
        {
            _sy = r.Bottom + EdgeGap - vh;
        }

        UpdateBars();
        Invalidate();
    }

    // ---- paint ----

    protected override void PaintControl(PaintEventArgs e)
    {
        EnsureLayout();
        EnsureFonts();
        var g = e.Graphics;
        var t = Theme;
        var back = t.Surface;
        using (var b = new SolidBrush(back))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        if (_gantt == null || _boxes.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                _gantt == null ? "Set Gantt to an XGantt to see its network diagram" : "No tasks",
                Font,
                ClientRectangle,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        var state = g.Save();
        g.TranslateTransform(-_sx, -_sy);
        PaintContent(g, t, back, new Rectangle(_sx, _sy, Width, Height));
        g.Restore(state);
    }

    private void PaintContent(Graphics g, XTheme t, Color back, Rectangle visible)
    {
        var selected = new HashSet<GanttTask>(_gantt!.SelectedTasks);
        // links first, so boxes sit on top
        foreach (var (d, path) in _edges)
        {
            bool crit = _critical && d.Predecessor.IsCritical && d.Successor.IsCritical && GanttEngine.IsActive(d);
            var color = crit ? t.Danger : ColorUtil.Blend(back, t.Text, 0.55f);
            using var pen = new Pen(color, (crit ? 2f : 1.4f) * _zoom * DeviceDpi / 96f)
            {
                LineJoin = LineJoin.Round,
                CustomEndCap = new AdjustableArrowCap(4, 4, true)
            };
            g.DrawLines(pen, path);
            if (d.Type != GanttLinkType.FinishToStart || d.Lag != 0)
            {
                string label = GanttDependency.Code(d.Type) + (d.Lag != 0
                    ? d.Lag.ToString("+0;-0", CultureInfo.InvariantCulture) + "d"
                    : "");
                var mid = path[1];
                var sz = TextRenderer.MeasureText(label, _font);
                var lr = new Rectangle(
                    mid.X - sz.Width / 2,
                    Math.Min(path[1].Y, path[2].Y) + Math.Abs(path[2].Y - path[1].Y) / 2 - sz.Height / 2,
                    sz.Width,
                    sz.Height);
                using (var b = new SolidBrush(back))
                {
                    g.FillRectangle(b, lr);
                }

                TextRenderer.DrawText(g, label, _font, lr, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            }
        }

        foreach (var (task, r) in _boxes)
        {
            if (!r.IntersectsWith(visible))
            {
                continue;
            }

            PaintBox(g, t, back, task, r, selected.Contains(task));
        }
    }

    private void PaintBox(Graphics g, XTheme t, Color back, GanttTask task, Rectangle r, bool selected)
    {
        float k = _zoom * DeviceDpi / 96f;
        bool crit = _critical && task.IsCritical;
        var accent = task.IsSummary
            ? ColorUtil.Blend(back, t.Text, 0.6f)
            : crit ? t.Danger : ChartPalette.Series(Math.Max(0, task.ColorSlot), t.IsDark);
        float radius = 6 * k;
        Painter.FillShape(g, task == _hot ? t.SurfaceHover : t.SurfaceAlt, r, radius, CornerShape);
        // header band in the task's color
        int band = (int)(5 * k);
        var st = g.Save();
        g.SetClip(new Rectangle(r.Left, r.Top, r.Width, band));
        Painter.FillShape(g, accent, r, radius, CornerShape);
        g.Restore(st);
        Painter.DrawShape(
            g,
            selected ? t.Text : crit ? t.Danger : t.Border,
            selected ? 2f * k : (crit ? 1.5f : 1f) * k,
            r,
            radius,
            CornerShape);

        int pad = (int)(8 * k);
        int lh = _font!.Height;
        var inner = Rectangle.FromLTRB(r.Left + pad, r.Top + band + (int)(4 * k), r.Right - pad, r.Bottom - (int)(6 * k));
        var flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        string title = task.IsMilestone ? "◆ " + task.Name : task.Name;
        TextRenderer.DrawText(g, title, _bold, new Rectangle(inner.Left, inner.Top, inner.Width - (int)(34 * k), lh), t.Text, flags);
        TextRenderer.DrawText(
            g,
            task.Id.ToString(CultureInfo.CurrentCulture),
            _font,
            new Rectangle(inner.Right - (int)(34 * k), inner.Top, (int)(34 * k), lh),
            t.TextMuted,
            flags | TextFormatFlags.Right);
        int y = inner.Top + lh + (int)(4 * k);
        int half = inner.Width / 2;
        var ci = CultureInfo.CurrentCulture;
        void Pair(string label, string value, int x, int w)
        {
            TextRenderer.DrawText(g, label, _font, new Rectangle(x, y, w, lh), t.TextMuted, flags);
            int lw = TextRenderer.MeasureText(g, label + " ", _font, Size.Empty, TextFormatFlags.NoPadding).Width;
            TextRenderer.DrawText(g, value, _font, new Rectangle(x + lw, y, w - lw, lh), t.Text, flags);
        }

        Pair("Start", task.Start.ToString("d MMM", ci), inner.Left, half);
        Pair("Finish", task.Finish.ToString("d MMM", ci), inner.Left + half, half);
        y += lh + (int)(2 * k);
        Pair(
            "Dur",
            task.IsMilestone ? "milestone" : XGantt.DurationText(task.Duration) + (task.IsSplit ? " (split)" : ""),
            inner.Left,
            half);
        Pair("Slack", task.TotalSlack == 0 ? "0" : task.TotalSlack.ToString(ci) + "d", inner.Left + half, half);
        if (_resources && task.Resources.Count > 0)
        {
            y += lh + (int)(2 * k);
            TextRenderer.DrawText(g, task.ResourceText, _font, new Rectangle(inner.Left, y, inner.Width, lh), t.TextMuted, flags);
        }

        // progress along the bottom edge
        if (!task.IsMilestone && task.Progress > 0)
        {
            float h = Math.Max(2f, 3 * k);
            var pr = new RectangleF(r.Left + radius, r.Bottom - h - 2 * k, (r.Width - 2 * radius) * task.Progress / 100f, h);
            using var b = new SolidBrush(ColorUtil.WithAlpha(accent, 220));
            g.FillRectangle(b, pr);
        }
    }

    /// <summary>
    /// The whole diagram as an image (light theme colors follow the current theme).
    /// </summary>
    public Bitmap RenderImage()
    {
        EnsureLayout();
        EnsureFonts();
        var bmp = new Bitmap(Math.Max(1, _contentW), Math.Max(1, _contentH), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var t = Theme;
        g.Clear(t.Surface);
        if (_gantt != null)
        {
            PaintContent(g, t, t.Surface, new Rectangle(0, 0, bmp.Width, bmp.Height));
        }

        return bmp;
    }

    public void ExportImage(string path)
    {
        using var bmp = RenderImage();
        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    // ---- input ----

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_panning)
        {
            _sx = _panOrigin.X - (e.X - _panStart.X);
            _sy = _panOrigin.Y - (e.Y - _panStart.Y);
            UpdateBars();
            Invalidate();
            return;
        }

        var h = TaskAt(e.Location);
        if (h != _hot)
        {
            _hot = h;
            Cursor = h != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hot != null)
        {
            _hot = null;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        var task = TaskAt(e.Location);
        if (task != null && e.Button == MouseButtons.Left)
        {
            _gantt?.SelectTask(task, ModifierKeys.HasFlag(Keys.Control));
            _gantt?.ScrollToTask(task);
            TaskClick?.Invoke(this, new GanttTaskEventArgs(task));
            if (e.Clicks >= 2)
            {
                _gantt?.ShowTaskEditor(task);
            }

            return;
        }

        if (e.Button is MouseButtons.Left or MouseButtons.Middle)
        {
            _panning = true;
            _panStart = e.Location;
            _panOrigin = new Point(_sx, _sy);
            Cursor = Cursors.SizeAll;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_panning)
        {
            _panning = false;
            Cursor = Cursors.Default;
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (ModifierKeys.HasFlag(Keys.Control))
        {
            // zoom at the mouse
            float old = _zoom;
            Zoom = _zoom * (e.Delta > 0 ? 1.15f : 1 / 1.15f);
            float f = _zoom / old;
            EnsureLayout();
            _sx = (int)((_sx + e.X) * f - e.X);
            _sy = (int)((_sy + e.Y) * f - e.Y);
            UpdateBars();
            Invalidate();
            return;
        }

        int step = S(60) * Math.Sign(e.Delta);
        if (ModifierKeys.HasFlag(Keys.Shift))
        {
            _sx -= step;
        }
        else
        {
            _sy -= step;
        }

        UpdateBars();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Gantt = null;
            _font?.Dispose();
            _bold?.Dispose();
        }

        base.Dispose(disposing);
    }
}
