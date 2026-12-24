using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.PE;

namespace XUI.Controls;

/// <summary>
/// Shannon entropy graph over a byte span (0..8 scale): filled area chart with
/// optional highlighted offset range (e.g. the selected section) and
/// click-to-seek via <see cref="OffsetClicked"/>.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(ShowGrid), nameof(GraphMode), nameof(HighlightStart), nameof(HighlightLength))]
[Description("Entropy-over-offset graph with highlight range and click-to-seek.")]
public class XEntropyGraph : XControl
{
    private List<EntropyPoint> _points = [];
    private long _highlightStart = -1;
    private long _highlightLength;
    private bool _showGrid = true;
    private EntropyGraphMode _graphMode = EntropyGraphMode.Curve;

    public XEntropyGraph()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = false;
        Cursor = Cursors.Cross;
    }

    protected override Size DefaultSize => new(600, 220);

    public void SetPoints(IEnumerable<EntropyPoint> points)
    {
        _points = points.OrderBy(p => p.Offset).ToList();
        Invalidate();
    }

    public IReadOnlyList<EntropyPoint> Points => _points;

    [Category("Appearance"), DefaultValue(true)]
    [Description("Draw horizontal grid lines at entropy 2/4/6/8.")]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(EntropyGraphMode.Curve)]
    [Description("Curve (filled area) or Histogram (per-sample bars).")]
    public EntropyGraphMode GraphMode
    {
        get => _graphMode;
        set
        {
            _graphMode = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(-1)]
    [Description("Start offset of the highlighted range (-1 = none).")]
    public long HighlightStart
    {
        get => _highlightStart;
        set
        {
            _highlightStart = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(0)]
    [Description("Length of the highlighted range in bytes.")]
    public long HighlightLength
    {
        get => _highlightLength;
        set
        {
            _highlightLength = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>
    /// Raised with the file offset nearest the click position.
    /// </summary>
    public event Action<long>? OffsetClicked;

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
        if (_points.Count == 0)
        {
            TextRenderer.DrawText(g, "No entropy data", Font, Rectangle.Round(plot), Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        long min = _points[0].Offset;
        long max = _points[^1].Offset;
        if (max <= min)
        {
            max = min + 1;
        }

        float X(long offset) => plot.Left + (float)(offset - min) / (max - min) * plot.Width;
        float Y(double entropy) => plot.Bottom - (float)Math.Clamp(entropy, 0, 8) / 8f * plot.Height;

        if (_showGrid)
        {
            using var gridPen = new Pen(Theme.SurfaceAlt);
            foreach (double level in new[] { 2.0, 4.0, 6.0, 8.0 })
            {
                float y = Y(level);
                g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                var labelRect = new RectangleF(S(2), y - S(7), S(22), S(14));
                TextRenderer.DrawText(g, ((int)level).ToString(), Font, Rectangle.Round(labelRect), Theme.TextMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }

        // Highlight range under the curve.
        if (_highlightStart >= 0 && _highlightLength > 0)
        {
            float x1 = X(Math.Max(_highlightStart, min));
            float x2 = X(Math.Min(_highlightStart + _highlightLength, max));
            if (x2 > x1)
            {
                using var brush = new SolidBrush(Color.FromArgb(46, Theme.Accent));
                g.FillRectangle(brush, x1, plot.Top, x2 - x1, plot.Height);
                using var pen = new Pen(Theme.Accent);
                g.DrawLine(pen, x1, plot.Top, x1, plot.Bottom);
                g.DrawLine(pen, x2, plot.Top, x2, plot.Bottom);
            }
        }

        if (_graphMode == EntropyGraphMode.Histogram)
        {
            float barW = Math.Max(1f, plot.Width / Math.Max(1, _points.Count));
            using var brush = new SolidBrush(Color.FromArgb(170, Theme.Accent));
            foreach (var p in _points)
            {
                float x = X(p.Offset);
                float y = Y(p.Entropy);
                g.FillRectangle(brush, x, y, barW, plot.Bottom - y);
            }

            DrawAxisLabels(g, plot, min, max);
            return;
        }

        // Filled curve.
        using var path = new GraphicsPath();
        path.StartFigure();
        bool first = true;
        foreach (var p in _points)
        {
            float x = X(p.Offset);
            float y = Y(p.Entropy);
            if (first)
            {
                path.AddLine(x, plot.Bottom, x, y);
                first = false;
            }
            else
            {
                path.AddLine(prevX, prevY, x, y);
            }

            prevX = x;
            prevY = y;
        }

        path.AddLine(prevX, prevY, X(_points[^1].Offset), plot.Bottom);
        path.CloseFigure();
        using (var brush = new SolidBrush(Color.FromArgb(110, Theme.Accent)))
        {
            g.FillPath(brush, path);
        }

        using (var pen = new Pen(Theme.Accent, 1.2f))
        {
            g.DrawPath(pen, path);
        }

        DrawAxisLabels(g, plot, min, max);
    }

    private void DrawAxisLabels(Graphics g, RectangleF plot, long min, long max)
    {
        var leftRect = new RectangleF(plot.Left, plot.Bottom + S(2), S(120), S(16));
        TextRenderer.DrawText(g, $"0x{min:X}", Font, Rectangle.Round(leftRect), Theme.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine);
        var rightRect = new RectangleF(plot.Right - S(120), plot.Bottom + S(2), S(120), S(16));
        TextRenderer.DrawText(g, $"0x{max:X}", Font, Rectangle.Round(rightRect), Theme.TextMuted,
            TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.SingleLine);
    }

    private float prevX;
    private float prevY;

    private RectangleF PlotRect()
    {
        int left = S(28);
        int right = S(10);
        int top = S(8);
        int bottom = S(22);
        return new RectangleF(left, top,
            Math.Max(10, Width - left - right), Math.Max(10, Height - top - bottom));
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left || _points.Count == 0)
        {
            return;
        }

        var plot = PlotRect();
        if (!plot.Contains(e.Location))
        {
            return;
        }

        long min = _points[0].Offset;
        long max = _points[^1].Offset;
        if (max <= min)
        {
            return;
        }

        long offset = min + (long)((e.Location.X - plot.Left) / plot.Width * (max - min));
        OffsetClicked?.Invoke(offset);
        Focus();
    }
}
