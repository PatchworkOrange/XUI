using System.ComponentModel;
using XUI.Forensics;

namespace XUI.Controls;

/// <summary>
/// Multi-lane forensic timeline: events plotted by source lane over a zoomable
/// time axis. Wheel zooms around the cursor, drag pans, click selects an event.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[XUI.Design.SmartTag(nameof(VisibleStart), nameof(VisibleEnd))]
[Description("Zoomable multi-lane event timeline canvas.")]
public class XTimelineCanvas : XControl
{
    private static readonly Color[] LanePalette =
    [
        Color.FromArgb(70, 130, 200), Color.FromArgb(220, 130, 40), Color.FromArgb(90, 170, 100),
        Color.FromArgb(180, 90, 170), Color.FromArgb(210, 90, 80), Color.FromArgb(80, 170, 180),
        Color.FromArgb(150, 140, 60), Color.FromArgb(120, 120, 200),
    ];

    private readonly List<TimelineEvent> _events = [];
    private TimelineEvent? _selected;
    private bool _dragging;
    private int _dragLastX;
    private DateTimeOffset _dragStartRange;
    private DateTimeOffset _dragEndRange;

    public XTimelineCanvas()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = false;
        Cursor = Cursors.Hand;
    }

    protected override Size DefaultSize => new(900, 400);

    public new IReadOnlyList<TimelineEvent> Events => _events;

    [Category("Behavior"), DefaultValue(typeof(DateTimeOffset), "0001-01-01T00:00:00.0000000")]
    [Description("Visible range start (MinValue = auto-fit all events).")]
    public DateTimeOffset VisibleStart { get; set; } = DateTimeOffset.MinValue;

    [Category("Behavior"), DefaultValue(typeof(DateTimeOffset), "0001-01-01T00:00:00.0000000")]
    [Description("Visible range end (MinValue = auto-fit all events).")]
    public DateTimeOffset VisibleEnd { get; set; } = DateTimeOffset.MinValue;

    [Browsable(false)]
    public TimelineEvent? SelectedEvent => _selected;

    public event Action<TimelineEvent>? EventSelected;

    public void SetEvents(IEnumerable<TimelineEvent> events)
    {
        _events.Clear();
        _events.AddRange(events.OrderBy(e => e.Time));
        _selected = null;
        Invalidate();
    }

    public void FitToEvents()
    {
        VisibleStart = DateTimeOffset.MinValue;
        VisibleEnd = DateTimeOffset.MinValue;
        Invalidate();
    }

    private (DateTimeOffset Start, DateTimeOffset End) EffectiveRange()
    {
        if (VisibleStart != DateTimeOffset.MinValue && VisibleEnd != DateTimeOffset.MinValue
            && VisibleEnd > VisibleStart)
        {
            return (VisibleStart, VisibleEnd);
        }

        if (_events.Count == 0)
        {
            return (DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow);
        }

        var start = _events[0].Time;
        var end = _events[^1].Time;
        if (end <= start)
        {
            end = start.AddHours(1);
        }

        var pad = TimeSpan.FromTicks((end - start).Ticks / 20);
        return (start - pad, end + pad);
    }

    private float LaneLabelWidth => S(120);
    private float PlotLeft => LaneLabelWidth + S(8);
    private float PlotRight => Width - S(12);
    private float PlotTop => S(10);
    private float PlotBottom => Height - S(28);

    private float TimeToX(DateTimeOffset time, DateTimeOffset start, DateTimeOffset end)
    {
        double span = Math.Max(1, (end - start).Ticks);
        double fraction = (time - start).Ticks / span;
        return PlotLeft + (float)(fraction * (PlotRight - PlotLeft));
    }

    private DateTimeOffset XToTime(float x, DateTimeOffset start, DateTimeOffset end)
    {
        double fraction = Math.Clamp((x - PlotLeft) / Math.Max(1, PlotRight - PlotLeft), 0, 1);
        return start.AddTicks((long)(fraction * (end - start).Ticks));
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        using (var bg = new SolidBrush(Theme.Window))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var (start, end) = EffectiveRange();
        var lanes = _events.Select(ev => ev.Source).Distinct().ToList();
        if (lanes.Count == 0)
        {
            TextRenderer.DrawText(g, "No events — collect a timeline first.", Font, ClientRectangle,
                Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        DrawAxis(g, start, end);
        float laneHeight = (PlotBottom - PlotTop) / Math.Max(1, lanes.Count);
        for (int li = 0; li < lanes.Count; li++)
        {
            string lane = lanes[li];
            float cy = PlotTop + laneHeight * li + laneHeight / 2;
            TextRenderer.DrawText(g, lane, Font,
                new Rectangle(0, (int)(cy - S(9)), (int)LaneLabelWidth - S(4), S(18)),
                Theme.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            using var lanePen = new Pen(Color.FromArgb(50, Theme.Border)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
            g.DrawLine(lanePen, PlotLeft, cy, PlotRight, cy);

            using var brush = new SolidBrush(LanePalette[li % LanePalette.Length]);
            using var outline = new Pen(Theme.Window, 1);
            float radius = Math.Max(2.5f, S(4));
            foreach (var ev in _events.Where(ev => ev.Source == lane
                         && ev.Time >= start && ev.Time <= end))
            {
                float x = TimeToX(ev.Time, start, end);
                bool isSelected = ReferenceEquals(ev, _selected);
                if (isSelected)
                {
                    using var ring = new Pen(Theme.Accent, 2);
                    g.DrawEllipse(ring, x - radius - 3, cy - radius - 3, (radius + 3) * 2, (radius + 3) * 2);
                }

                g.FillEllipse(brush, x - radius, cy - radius, radius * 2, radius * 2);
                g.DrawEllipse(outline, x - radius, cy - radius, radius * 2, radius * 2);
            }
        }
    }

    private void DrawAxis(Graphics g, DateTimeOffset start, DateTimeOffset end)
    {
        using var pen = new Pen(Theme.Border);
        g.DrawLine(pen, PlotLeft, PlotBottom, PlotRight, PlotBottom);
        var span = end - start;
        string format = span.TotalDays > 60 ? "MMM yyyy"
            : span.TotalHours > 48 ? "MM-dd"
            : span.TotalMinutes > 120 ? "MM-dd HH:mm"
            : "HH:mm:ss";
        using var brush = new SolidBrush(Theme.TextMuted);
        for (int i = 0; i <= 8; i++)
        {
            double fraction = i / 8.0;
            float x = PlotLeft + (float)(fraction * (PlotRight - PlotLeft));
            var time = start.AddTicks((long)(fraction * span.Ticks));
            g.DrawLine(pen, x, PlotBottom, x, PlotBottom + S(4));
            var rect = new RectangleF(x - S(50), PlotBottom + S(4), S(100), S(16));
            TextRenderer.DrawText(g, time.ToString(format), Font, Rectangle.Round(rect), Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.SingleLine);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        var (start, end) = EffectiveRange();

        // Pick the nearest event dot within ~10px.
        var lanes = _events.Select(ev => ev.Source).Distinct().ToList();
        float laneHeight = (PlotBottom - PlotTop) / Math.Max(1, lanes.Count);
        TimelineEvent? best = null;
        double bestDist = 10;
        foreach (var ev in _events)
        {
            if (ev.Time < start || ev.Time > end)
            {
                continue;
            }

            int li = lanes.IndexOf(ev.Source);
            float cy = PlotTop + laneHeight * li + laneHeight / 2;
            float x = TimeToX(ev.Time, start, end);
            double dist = Math.Sqrt(Math.Pow(e.Location.X - x, 2) + Math.Pow(e.Location.Y - cy, 2));
            if (dist < bestDist)
            {
                bestDist = dist;
                best = ev;
            }
        }

        if (best != null)
        {
            _selected = best;
            _dragging = false;
            EventSelected?.Invoke(best);
            Invalidate();
            return;
        }

        _dragging = true;
        _dragLastX = e.Location.X;
        _dragStartRange = start;
        _dragEndRange = end;
        _selected = null;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging)
        {
            return;
        }

        double secondsPerPixel = (_dragEndRange - _dragStartRange).TotalSeconds
            / Math.Max(1, PlotRight - PlotLeft);
        double shiftSeconds = (e.Location.X - _dragLastX) * secondsPerPixel;
        if (shiftSeconds == 0)
        {
            return;
        }

        var shift = TimeSpan.FromSeconds(-shiftSeconds);
        VisibleStart = _dragStartRange + shift;
        VisibleEnd = _dragEndRange + shift;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragging = false;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        var (start, end) = EffectiveRange();
        double spanSeconds = (end - start).TotalSeconds;
        double factor = e.Delta > 0 ? 0.8 : 1.25;
        double newSpan = Math.Clamp(spanSeconds * factor, 1, TimeSpan.MaxValue.TotalSeconds);
        var center = XToTime(e.Location.X, start, end);
        var newStart = center.AddSeconds(-newSpan / 2);
        VisibleStart = newStart;
        VisibleEnd = newStart.AddSeconds(newSpan);
        Invalidate();
    }
}
