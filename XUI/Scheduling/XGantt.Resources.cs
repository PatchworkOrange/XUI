using System.ComponentModel;
using System.Globalization;
using XUI.Charts;
using XUI.Theming;

namespace XUI.Scheduling;

public partial class XGantt
{
    #region Resource load

    private readonly Dictionary<GanttResource, Dictionary<DateTime, int>> _load = [];

    private bool _showUsage;
    private bool _showOverallocation = true;

    [Category("Appearance"), DefaultValue(false), Description("Shows a pane under the tasks with each resource's daily load (over-allocated days in red).")]
    public bool ShowResourceUsage
    {
        get => _showUsage;
        set
        {
            _showUsage = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Marks tasks whose resources are over-allocated with a warning sign.")]
    public bool ShowOverallocation
    {
        get => _showOverallocation;
        set
        {
            _showOverallocation = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Work on a day for a resource, in percent: the sum of its units on the tasks it works on that day.
    /// </summary>
    public int GetResourceLoad(GanttResource r, DateTime day) => _load.TryGetValue(r, out var m) && m.TryGetValue(day.Date, out var n)
        ? n
        : 0;

    /// <summary>
    /// Every (resource, day) where the load is above the resource's <see cref="GanttResource.MaxUnits"/>.
    /// </summary>
    public IEnumerable<(GanttResource Resource, DateTime Day, int Load)> GetOverallocations() =>
        _load.SelectMany(kv => kv.Value.Where(d => d.Value > kv.Key.MaxUnits).OrderBy(d => d.Key).Select(d => (kv.Key, d.Key, d.Value)));

    /// <summary>
    /// Tasks a resource works on that day.
    /// </summary>
    public IEnumerable<GanttTask> TasksOn(GanttResource r, DateTime day) =>
        _all.Where(t => !t.IsSummary && t.Duration > 0 && t.Resources.Contains(r) && WorksOn(t, day));

    /// <summary>
    /// The days a task really works: inside one of its parts (not a split pause) and a working day of its calendar.
    /// </summary>
    public IEnumerable<DateTime> WorkingDays(GanttTask t)
    {
        if (t.IsSummary || t.Duration == 0)
        {
            yield break;
        }

        var cal = GanttEngine.CalendarOf(t, Calendar);
        foreach (var (s, e) in t.Segments)
        {
            for (var d = s; d < e; d = d.AddDays(1))
            {
                if (cal.IsWorkDay(d))
                {
                    yield return d;
                }
            }
        }
    }

    private bool WorksOn(GanttTask t, DateTime day)
    {
        day = day.Date;
        return GanttEngine.CalendarOf(t, Calendar).IsWorkDay(day) && t.Segments.Any(s => day >= s.Start && day < s.End);
    }

    private void ComputeLoads()
    {
        _load.Clear();
        foreach (var t in _all)
        {
            t.IsOverallocated = false;
            if (t.IsSummary || t.Duration == 0 || t.Resources.Count == 0)
            {
                continue;
            }

            foreach (var d in WorkingDays(t))
            {
                foreach (var r in t.Resources)
                {
                    if (!_load.TryGetValue(r, out var m))
                    {
                        _load[r] = m = [];
                    }

                    int u = t.GetUnits(r);
                    m[d] = m.TryGetValue(d, out var n) ? n + u : u;
                }
            }
        }

        foreach (var t in _all)
        {
            if (t.IsSummary || t.Duration == 0)
            {
                continue;
            }

            foreach (var r in t.Resources)
            {
                if (!_load.TryGetValue(r, out var m))
                {
                    continue;
                }

                foreach (var d in WorkingDays(t))
                {
                    if (m.TryGetValue(d, out var n) && n > r.MaxUnits)
                    {
                        t.IsOverallocated = true;
                        break;
                    }
                }
            }
        }

        foreach (var t in _all.AsEnumerable().Reverse())
        {
            if (t.IsSummary)
            {
                t.IsOverallocated = t.Children.Any(c => c.IsOverallocated);
            }
        }
    }

    /// <summary>
    /// Delays tasks (by "start no earlier than") until no resource is over-allocated, keeping links: tasks are placed
    /// in order of start, least slack first, each at the first date its resources are free. Manual tasks stay put.
    /// One undo step; returns how many tasks moved.
    /// </summary>
    public int LevelResources()
    {
        if (!_allowEdit)
        {
            return 0;
        }

        using var u = Undoable("Level resources");
        int moved = 0;
        var placed = new HashSet<GanttTask>();
        var used = new Dictionary<(GanttResource, DateTime), int>();
        void Allocate(GanttTask t)
        {
            foreach (var d in WorkingDays(t))
            {
                foreach (var r in t.Resources)
                {
                    used[(r, d)] = (used.TryGetValue((r, d), out var n) ? n : 0) + t.GetUnits(r);
                }
            }

            placed.Add(t);
        }

        bool Fits(GanttTask t, DateTime start)
        {
            var cal = GanttEngine.CalendarOf(t, Calendar);
            foreach (var (s, e) in GanttEngine.Segments(t, start, cal))
            {
                for (var d = s; d < e; d = d.AddDays(1))
                {
                    if (cal.IsWorkDay(d))
                    {
                        foreach (var r in t.Resources)
                        {
                            if ((used.TryGetValue((r, d), out var n) ? n : 0) + t.GetUnits(r) > r.MaxUnits)
                            {
                                return false;
                            }
                        }
                    }
                }
            }

            return true;
        }

        BeginUpdate();
        try
        {
            GanttEngine.Schedule(Tasks, _deps, Calendar);
            _all = GanttEngine.Flatten(Tasks);
            foreach (var t in _all.Where(t => !t.IsSummary && (t.Manual || t.Duration == 0 || t.Resources.Count == 0)))
            {
                Allocate(t);
            }

            for (int guard = 0; guard < 10000; guard++)
            {
                var next = _all
                    .Where(t => !t.IsSummary && !placed.Contains(t))
                    .OrderBy(t => t.Start)
                    .ThenBy(t => t.TotalSlack)
                    .ThenBy(t => t.Id)
                    .FirstOrDefault();
                if (next == null)
                {
                    break;
                }

                var s = next.Start;
                var ncal = GanttEngine.CalendarOf(next, Calendar);
                for (int g = 0; g < 2000 && !Fits(next, s); g++)
                {
                    s = ncal.NextWorkDay(s.AddDays(1));
                }

                if (s != next.Start)
                {
                    next.SetComputed(s, next.End);
                    if (_deps.Any(d => d.Successor == next && GanttEngine.IsActive(d)))
                    {
                        next.SetConstraintSilently(s);
                    }

                    moved++;
                    GanttEngine.Schedule(Tasks, _deps, Calendar);
                }

                Allocate(next);
            }
        }
        finally
        {
            EndUpdate();
        }

        return moved;
    }

    #endregion

    #region Usage pane

    private int UsageRowH => S(26);

    private int _usageScroll;

    /// <summary>
    /// Wheel over the usage pane scrolls its resources; returns false when the pointer isn't over it.
    /// </summary>
    private bool UsageWheel(Point p, int delta)
    {
        if (UsageH == 0 || !UsageRect.Contains(p))
        {
            return false;
        }

        int max = Math.Max(0, S(30) + Resources.Count * UsageRowH - UsageH);
        _usageScroll = Math.Clamp(_usageScroll - Math.Sign(delta) * UsageRowH, 0, max);
        Invalidate();
        return true;
    }

    /// <summary>
    /// Height of the resource usage pane (0 when hidden or there are no resources).
    /// </summary>
    private int UsageH => !(_showUsage && Resources.Count > 0)
        ? 0
        : Rendering
            ? S(30) + Resources.Count * UsageRowH
            : Math.Min(S(30) + Resources.Count * UsageRowH, Math.Max(0, (VH - BarW - HeaderH) * 45 / 100));

    private Rectangle UsageRect => new(0, BodyBottom, VW - (_vbar.Visible && !Rendering ? BarW : 0), UsageH);

    private void PaintUsage(Graphics g, XTheme t)
    {
        var ur = UsageRect;
        var cr = ChartRect;
        var state = g.Save();
        g.SetClip(new Rectangle(0, ur.Top, VW, ur.Height));
        using (var b = new SolidBrush(Surface))
        {
            g.FillRectangle(b, ur);
        }

        using (var b = new SolidBrush(HeaderBack))
        {
            g.FillRectangle(b, 0, ur.Top, VW, S(30));
        }

        using (var p = new Pen(GridLine, S(2f)))
        {
            g.DrawLine(p, 0, ur.Top, VW, ur.Top);
        }

        DrawText(
            g,
            "Resource usage",
            BoldFont,
            new Rectangle(S(10), ur.Top, Math.Max(S(60), GridW - S(12)), S(30)),
            t.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        DrawText(
            g,
            "Over-allocated days are red",
            UiFont,
            Rectangle.FromLTRB(cr.Left + S(10), ur.Top, cr.Right - S(8), ur.Top + S(30)),
            t.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        DateTime from = DateAt(cr.Left).Date.AddDays(-1);
        DateTime to = DateAt(cr.Right).AddDays(1);
        using var soft = new Pen(GridLineSoft);
        g.SetClip(Rectangle.FromLTRB(0, ur.Top + S(30), VW, ur.Bottom));
        for (int i = 0; i < Resources.Count; i++)
        {
            var r = Resources[i];
            int top = ur.Top + S(30) + i * UsageRowH - (Rendering ? 0 : _usageScroll);
            if (top > ur.Bottom)
            {
                break;
            }

            if (top + UsageRowH <= ur.Top + S(30))
            {
                continue;
            }

            g.DrawLine(soft, 0, top + UsageRowH - 1, VW, top + UsageRowH - 1);
            var color = ChartPalette.Series(ResourceSlot(r), t.IsDark);
            int dot = S(8);
            using (var b = new SolidBrush(color))
            {
                g.FillEllipse(b, S(12), top + (UsageRowH - dot) / 2, dot, dot);
            }

            var map = _load.TryGetValue(r, out var m) ? m : null;
            int peak = map == null || map.Count == 0 ? 0 : map.Values.Max();
            bool over = peak > r.MaxUnits;
            if (_showGrid)
            {
                var nameR = new Rectangle(S(28), top, Math.Max(0, GridW - S(110)), UsageRowH);
                DrawText(
                    g,
                    r.Name,
                    UiFont,
                    nameR,
                    t.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                DrawText(
                    g,
                    $"peak {peak}%",
                    UiFont,
                    new Rectangle(GridW - S(84), top, S(76), UsageRowH),
                    over ? t.Danger : t.TextMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            if (map == null)
            {
                continue;
            }

            var cs = g.Save();
            g.SetClip(Rectangle.FromLTRB(cr.Left, top, cr.Right, top + UsageRowH), System.Drawing.Drawing2D.CombineMode.Intersect);
            float maxH = UsageRowH - S(6f);
            foreach (var (day, n) in map)
            {
                if (day < from || day > to)
                {
                    continue;
                }

                int load = n;
                bool o = load > r.MaxUnits;
                float h = maxH * Math.Min(1f, load / (2f * Math.Max(1, r.MaxUnits)));
                h = Math.Max(h, maxH * 0.5f * Math.Min(1f, load / (float)Math.Max(1, r.MaxUnits)));
                float x = X(day);
                float w = Math.Max(1f, DayPx - (DayPx > S(6f) ? S(2f) : 0));
                var c = o ? t.Danger : ColorUtil.Blend(Surface, color, t.IsDark ? 0.75f : 0.65f);
                using var b = new SolidBrush(c);
                g.FillRectangle(b, x + (DayPx - w) / 2, top + UsageRowH - S(3f) - h, w, h);
                if (DayPx >= S(30f))
                {
                    DrawText(
                        g,
                        $"{load}%",
                        UiFont,
                        new Rectangle((int)x, top, (int)DayPx, UsageRowH - S(4)),
                        o ? t.Danger : t.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                }
            }

            // the capacity line at 100% of the resource
            using (var p = new Pen(ColorUtil.WithAlpha(t.Text, 60)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
            {
                g.DrawLine(p, cr.Left, top + UsageRowH - S(3f) - maxH * 0.5f, cr.Right, top + UsageRowH - S(3f) - maxH * 0.5f);
            }

            g.Restore(cs);
        }

        using (var p = new Pen(GridLine))
        {
            g.DrawLine(p, GridW + SplitW - 1, ur.Top, GridW + SplitW - 1, ur.Bottom);
        }

        g.Restore(state);
    }

    /// <summary>
    /// The resource and day under a point of the usage pane.
    /// </summary>
    private (GanttResource Resource, DateTime Day)? UsageAt(Point p)
    {
        if (UsageH == 0 || !UsageRect.Contains(p) || p.X < ChartRect.Left)
        {
            return null;
        }

        int i = (p.Y - UsageRect.Top - S(30) + _usageScroll) / UsageRowH;
        if (p.Y < UsageRect.Top + S(30) || i < 0 || i >= Resources.Count)
        {
            return null;
        }

        return (Resources[i], DateAt(p.X).Date);
    }

    private string UsageTip(GanttResource r, DateTime day)
    {
        int load = GetResourceLoad(r, day);
        var tasks = TasksOn(r, day).Select(t => t.Name).ToList();
        string head = $"{r.Name} · {day.ToString("ddd d MMM", CultureInfo.CurrentCulture)}: {load}% of {r.MaxUnits}%";
        return tasks.Count == 0 ? head + "\nFree" : head + (load > r.MaxUnits ? " (over-allocated)" : "") + "\n" + string.Join("\n", tasks);
    }

    #endregion
}
