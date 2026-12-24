using System.ComponentModel;

namespace XUI.Controls;

/// <summary>
/// Proportional layout bar (raw file map / virtual mapping): colored segments
/// scaled to a total span, with ruler ticks, hover tooltips and click selection.
/// Ideal for binary formats — PE sections, volume extents, archive members.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(BarHeight), nameof(ShowLabels), nameof(SelectedIndex))]
[Description("Proportional file-layout segment bar with click selection.")]
public class XFileMap : XControl
{
    private static readonly Color[] Palette =
    [
        Color.FromArgb(70, 130, 200), Color.FromArgb(80, 180, 120), Color.FromArgb(150, 110, 200),
        Color.FromArgb(220, 160, 60), Color.FromArgb(90, 180, 190), Color.FromArgb(200, 100, 100),
        Color.FromArgb(110, 160, 90), Color.FromArgb(120, 120, 210), Color.FromArgb(180, 140, 80),
        Color.FromArgb(160, 90, 170),
    ];

    private List<FileMapSegment> _segments = [];
    private long _total;
    private int _selectedIndex = -1;
    private int _hoverIndex = -1;
    private int _barHeight = 44;
    private bool _showLabels = true;

    public XFileMap()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = false;
        Cursor = Cursors.Hand;
    }

    protected override Size DefaultSize => new(600, 90);

    /// <summary>
    /// Replaces the segments and rescales the bar. Span = max segment end.
    /// </summary>
    public void SetSegments(IEnumerable<FileMapSegment> segments)
    {
        _segments = segments.Where(s => s.Length > 0).OrderBy(s => s.Start).ToList();
        _total = _segments.Count == 0 ? 0 : _segments.Max(s => s.Start + s.Length);
        _selectedIndex = -1;
        _hoverIndex = -1;
        Invalidate();
    }

    public IReadOnlyList<FileMapSegment> Segments => _segments;

    /// <summary>
    /// Total span covered by the bar (max segment end).
    /// </summary>
    [Browsable(false)]
    public long TotalLength => _total;

    [Category("Appearance"), DefaultValue(44)]
    [Description("Height of the segment bar in pixels (logical).")]
    public int BarHeight
    {
        get => _barHeight;
        set
        {
            _barHeight = Math.Max(8, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    [Description("Draw segment labels inside wide-enough segments.")]
    public bool ShowLabels
    {
        get => _showLabels;
        set
        {
            _showLabels = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(-1)]
    [Description("Index (in start order) of the selected segment, or -1 for none.")]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value)
            {
                return;
            }

            _selectedIndex = value;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? SegmentClicked;
    public event EventHandler? SelectionChanged;

    // ---------------------------------------------------------------- painting

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var rect = ClientRectangle;
        using (var bg = new SolidBrush(Theme.Surface))
        {
            g.FillRectangle(bg, rect);
        }

        using (var pen = new Pen(Theme.Border))
        {
            g.DrawRectangle(pen, 0, 0, rect.Width - 1, rect.Height - 1);
        }

        var plot = PlotRect();
        if (_segments.Count == 0 || _total <= 0)
        {
            TextRenderer.DrawText(
                g,
                "No segments",
                Font,
                Rectangle.Round(plot),
                Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        float scale = plot.Width / (float)_total;
        for (int i = 0; i < _segments.Count; i++)
        {
            var seg = _segments[i];
            float x = plot.Left + seg.Start * scale;
            float w = Math.Max(2f, seg.Length * scale);
            var segRect = new RectangleF(x, plot.Top, w, plot.Height);
            Color fill = seg.Color ?? Palette[i % Palette.Length];
            if (i == _hoverIndex && i != _selectedIndex)
            {
                fill = ControlPaint.Light(fill, 0.12f);
            }

            using (var brush = new SolidBrush(fill))
            {
                g.FillRectangle(brush, segRect);
            }

            using (var pen = new Pen(Theme.Surface))
            {
                g.DrawRectangle(pen, segRect.X, segRect.Y, segRect.Width, segRect.Height);
            }

            if (_showLabels && segRect.Width > 64)
            {
                Color textColor = Luminance(fill) > 0.6 ? Color.FromArgb(30, 30, 30) : Color.White;
                TextRenderer.DrawText(g, seg.Label, Font, Rectangle.Round(segRect), textColor,
                    TextFormatFlags.HorizontalCenter
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.SingleLine);
            }
        }

        if (_selectedIndex >= 0 && _selectedIndex < _segments.Count)
        {
            var seg = _segments[_selectedIndex];
            float x = plot.Left + seg.Start * scale;
            float w = Math.Max(2f, seg.Length * scale);
            using var pen = new Pen(Theme.Accent, 2f);
            g.DrawRectangle(pen, x - 1, plot.Top - 1, w + 2, plot.Height + 2);
        }

        DrawRuler(g, plot);
    }

    private RectangleF PlotRect()
    {
        int padX = S(10);
        int rulerH = S(16);
        int barH = Math.Min(S(_barHeight), Math.Max(S(10), Height - rulerH - padX * 2));
        int top = (Height - barH - rulerH) / 2;
        if (top < S(4))
        {
            top = S(4);
        }

        return new RectangleF(padX, top, Math.Max(10, Width - padX * 2), barH);
    }

    private void DrawRuler(Graphics g, RectangleF plot)
    {
        using var pen = new Pen(Theme.Border);
        float y = plot.Bottom + S(2);
        g.DrawLine(pen, plot.Left, y, plot.Right, y);
        for (int i = 0; i <= 4; i++)
        {
            float x = plot.Left + plot.Width * i / 4f;
            long value = (long)(_total * i / 4.0);
            g.DrawLine(pen, x, y, x, y + S(4));
            var textRect = new RectangleF(x - S(30), y + S(4), S(60), S(14));
            TextRenderer.DrawText(g, FormatSize(value), Font, Rectangle.Round(textRect), Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.SingleLine);
        }
    }

    // ---------------------------------------------------------------- interaction

    private int SegmentAt(Point point)
    {
        if (_segments.Count == 0 || _total <= 0)
        {
            return -1;
        }

        var plot = PlotRect();
        if (!plot.Contains(point))
        {
            return -1;
        }

        double offset = (point.X - plot.Left) / plot.Width * _total;
        for (int i = 0; i < _segments.Count; i++)
        {
            var seg = _segments[i];
            if (offset >= seg.Start && offset < seg.Start + seg.Length)
            {
                return i;
            }
        }

        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = SegmentAt(e.Location);
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            Invalidate();
        }

        ToolTipText = index >= 0
            ? $"{_segments[index].Label} — 0x{_segments[index].Start:X} + {FormatSize(_segments[index].Length)}"
            : "";
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        ToolTipText = "";
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        int index = SegmentAt(e.Location);
        if (index < 0)
        {
            return;
        }

        SelectedIndex = index;
        SegmentClicked?.Invoke(this, EventArgs.Empty);
        Focus();
    }

    private static double Luminance(Color c) =>
        (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;

    internal static string FormatSize(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (1024.0 * 1024 * 1024):0.00} GB",
        >= 1L << 20 => $"{bytes / (1024.0 * 1024):0.00} MB",
        >= 1L << 10 => $"{bytes / 1024.0:0.0} KB",
        _ => $"{bytes} B",
    };
}
