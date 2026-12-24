using System.ComponentModel;
using System.Data;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// Small multiples: one small panel per series on a shared scale, in a grid. The answer when there are too many series
/// for one chart (more than 8 colors), or when series should be compared without overlapping. The other series show
/// as faint gray context lines, and the crosshair moves through every panel at once.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmallMultiplesDesigner, XUI")]
[Design.SmartTag(nameof(Title), nameof(Series), nameof(Columns), nameof(SharedScale), nameof(ShowContext), nameof(ShowDataTable))]
[Description("Small multiples: one panel per series on a shared scale, with a synchronized crosshair.")]
public class XSmallMultiples : XChartBase
{
    private readonly XChart _owner = new(); // holds the series collection (never shown)
    private int _columns;
    private bool _shared = true;
    private bool _context = true;
    private string _format = "";
    private readonly List<(XChartSeries Series, Rectangle Panel, Rectangle Plot, double YMin, double YMax)> _panels = [];
    private List<object> _args = [];
    private bool _continuous;
    private double _dMin;
    private double _dMax;
    private int _hoverArg = -1;
    private Point _mouse;

    public XSmallMultiples()
    {
        _owner.SeriesChangedInternal += () =>
        {
            _hoverArg = -1;
            DataChanged();
        };
    }

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public XChartSeriesCollection Series => _owner.Series;

    [Category("Layout"), DefaultValue(0), Description("Panels per row. 0 = as many as fit (about 200 px each).")]
    public int Columns
    {
        get => _columns;
        set
        {
            _columns = Math.Clamp(value, 0, 12);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("One value scale for every panel, so heights compare across panels.")]
    public bool SharedScale
    {
        get => _shared;
        set
        {
            _shared = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("The other series as faint gray lines behind each panel's own.")]
    public bool ShowContext
    {
        get => _context;
        set
        {
            _context = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Value format (e.g. N1, C0). Empty = compact numbers.")]
    public string ValueFormat
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Invalidate();
        }
    }

    private string FormatValue(double v) => ChartMath.Format(v, _format, compact: true);
    private static bool IsNumeric(object a) => a is byte
        or sbyte
        or short
        or ushort
        or int
        or uint
        or long
        or ulong
        or float
        or double
        or decimal;
    private static double ToNumber(object a) => a is DateTime d ? d.ToOADate() : Convert.ToDouble(a, CultureInfo.InvariantCulture);
    private static string ArgText(object a) => a is DateTime d
        ? d.ToString(d.TimeOfDay == TimeSpan.Zero ? "d" : "g", CultureInfo.CurrentCulture)
        : Convert.ToString(a, CultureInfo.CurrentCulture) ?? "";

    private List<XChartSeries> Shown => Series.Where(s => s.Visible && s.Points.Count > 0).ToList();

    private float X(Rectangle plot, object arg)
    {
        if (_continuous)
        {
            return plot.Left + (float)((ToNumber(arg) - _dMin) / Math.Max(1e-12, _dMax - _dMin)) * plot.Width;
        }

        int i = _args.IndexOf(arg);
        return plot.Left + (i + 0.5f) / Math.Max(1, _args.Count) * plot.Width;
    }

    private static float Y(
        Rectangle plot,
        double v,
        double lo,
        double hi) => plot.Bottom - (float)((v - lo) / Math.Max(1e-12, hi - lo)) * plot.Height;

    private protected override void RenderChart(ChartCanvas g, XTheme t, Rectangle area, bool exporting)
    {
        _panels.Clear();
        var shown = Shown;
        if (shown.Count == 0)
        {
            g.DrawText(
                DesignMode ? "XSmallMultiples: add series in the smart tag" : EmptyText,
                Font,
                area,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var all = shown.SelectMany(s => s.Points.Select(p => p.Argument)).ToList();
        _continuous = all.All(a => a is DateTime) || all.All(IsNumeric);
        _args = _continuous ? all.Distinct().OrderBy(ToNumber).ToList() : all.Distinct().ToList();
        if (_continuous)
        {
            _dMin = _args.Min(ToNumber);
            _dMax = _args.Max(ToNumber);
            if (_dMax == _dMin)
            {
                _dMin -= 1;
                _dMax += 1;
            }
        }

        int n = shown.Count;
        // automatic: the column count that keeps panels close to a 1.6 : 1 shape
        int gapX = S(16);
        int gapY = S(12);
        int titleH = Font.Height + S(6);
        int xLabelH = Font.Height + S(4);
        int minPlotH = S(22);
        int minPanelW = S(64);
        (float W, float H) Size(int c)
        {
            int r = (n + c - 1) / c;
            return ((area.Width - gapX * (c - 1)) / (float)c, (area.Height - gapY * (r - 1)) / (float)r);
        }

        bool Fits(int c)
        {
            var (w, h) = Size(c);
            return w >= minPanelW && h - titleH - xLabelH >= minPlotH;
        }

        int cols;
        if (_columns > 0)
        {
            cols = Math.Min(_columns, n);
        }
        else
        {
            // start from the column count that keeps panels near 1.6 : 1, then widen until every panel has room for a plot
            cols = Math.Clamp((int)Math.Round(Math.Sqrt(n * (double)area.Width / (area.Height * 1.6))), 1, n);
            while (cols < n && !Fits(cols))
            {
                cols++;
            }
        }

        if (!Fits(cols))
        {
            g.DrawText(
                "Too small for the panels",
                Font,
                area,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int rows = (n + cols - 1) / cols;
        var (pw, ph) = Size(cols);
        int ticks = Math.Clamp((int)((ph - titleH - xLabelH) / (Font.Height * 1.5f)), 1, 4);

        (double, double, double) RangeOf(IEnumerable<XChartSeries> list, bool zero)
        {
            var vals = list.SelectMany(s => s.Points.Select(p => p.Value)).ToList();
            double lo = vals.Min();
            double hi = vals.Max();
            if (zero)
            {
                lo = Math.Min(lo, 0);
                hi = Math.Max(hi, 0);
            }

            return ChartMath.NiceRange(lo, hi, ticks);
        }

        bool anyColumns = shown.Any(s => s.Kind is ChartSeriesKind.Column or ChartSeriesKind.Area);
        var shared = RangeOf(shown, anyColumns);
        var gridColor = ChartPalette.Grid(t);
        var surface = ChartPalette.Surface(t);
        using var gridPen = new Pen(gridColor, 1f);
        using var basePen = new Pen(ChartPalette.Baseline(t), 1f);
        using var contextPen = new Pen(ColorUtil.WithAlpha(t.Text, t.IsDark ? 50 : 40), Math.Max(1f, S(1f))) { LineJoin = LineJoin.Round };
        int yLabelW = 0;
        {
            var (lo, hi, step) = shared;
            for (double v = lo; v <= hi + step * 0.01; v += step)
            {
                yLabelW = Math.Max(
                    yLabelW,
                    g.MeasureText(ChartMath.AxisLabel(v, Math.Max(Math.Abs(lo), Math.Abs(hi)), _format), Font).Width);
            }

            yLabelW += S(4);
        }

        for (int i = 0; i < n; i++)
        {
            var s = shown[i];
            int c = i % cols;
            int r = i / cols;
            var panel = Rectangle.Round(new RectangleF(area.Left + c * (pw + gapX), area.Top + r * (ph + gapY), pw, ph));
            bool lastInColumn = i + cols >= n;
            bool showY = !_shared || c == 0;
            var (lo, hi, step) = _shared ? shared : RangeOf([s], s.Kind is ChartSeriesKind.Column or ChartSeriesKind.Area);
            var plot = Rectangle.FromLTRB(
                panel.Left + (showY ? yLabelW : 0),
                panel.Top + titleH,
                panel.Right - S(4),
                panel.Bottom - (lastInColumn ? xLabelH : S(2)));
            if (plot.Height < S(16) || plot.Width < S(20))
            {
                continue;
            }

            _panels.Add((s, panel, plot, lo, hi));
            var color = ChartPalette.Series(s.ColorSlot >= 0 ? s.ColorSlot : Series.IndexOf(s), t.IsDark);

            // title: a short color key and the series name
            using (var key = new Pen(color, S(3f))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                g.DrawLine(key, panel.Left + S(1), panel.Top + titleH / 2f - S(1), panel.Left + S(11), panel.Top + titleH / 2f - S(1));
            }

            g.DrawText(
                s.Name,
                Font,
                new Rectangle(panel.Left + S(16), panel.Top, panel.Width - S(16), titleH - S(2)),
                t.Text,
                TextFormatFlags.Left
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding);

            // grid + value labels
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            for (double v = lo; v <= hi + step * 0.01; v += step)
            {
                float y = Y(plot, v, lo, hi);
                if (Math.Abs(v) > step * 1e-6)
                {
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                }

                if (showY)
                {
                    g.DrawText(
                        ChartMath.AxisLabel(Math.Abs(v) < step * 1e-6 ? 0 : v, Math.Max(Math.Abs(lo), Math.Abs(hi)), _format),
                        Font,
                        new Rectangle(panel.Left, (int)y - Font.Height / 2, yLabelW - S(4), Font.Height),
                        t.TextMuted,
                        TextFormatFlags.Right | TextFormatFlags.NoPadding);
                }
            }

            float baseY = Y(plot, lo <= 0 && hi >= 0 ? 0 : lo, lo, hi);
            g.DrawLine(basePen, plot.Left, baseY, plot.Right, baseY);
            g.SmoothingMode = old;

            if (lastInColumn && _args.Count > 0)
            {
                g.DrawText(
                    ArgText(_args[0]),
                    Font,
                    new Rectangle(plot.Left, plot.Bottom + S(3), plot.Width / 2, Font.Height),
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                if (_args.Count > 1)
                {
                    g.DrawText(
                        ArgText(_args[^1]),
                        Font,
                        new Rectangle(plot.Left + plot.Width / 2, plot.Bottom + S(3), plot.Width / 2, Font.Height),
                        t.TextMuted,
                        TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }
            }

            var state = g.Save();
            g.SetClip(Rectangle.Inflate(plot, S(3), S(3)));
            if (_context)
            {
                foreach (var other in shown)
                {
                    if (other == s)
                    {
                        continue;
                    }

                    var op = Points(other, plot, lo, hi);
                    if (op.Length >= 2)
                    {
                        g.DrawLines(contextPen, op);
                    }
                }
            }

            var pts = Points(s, plot, lo, hi);
            if (s.Kind == ChartSeriesKind.Column)
            {
                float bw = Math.Max(1f, plot.Width / Math.Max(1f, _args.Count) * 0.7f);
                using var b = new SolidBrush(color);
                foreach (var p in pts)
                {
                    g.FillRectangle(b, p.X - bw / 2, Math.Min(p.Y, baseY), bw, Math.Max(1f, Math.Abs(baseY - p.Y)));
                }
            }
            else
            {
                if (s.Kind is ChartSeriesKind.Area or ChartSeriesKind.StackedArea && pts.Length >= 2)
                {
                    using var path = new GraphicsPath();
                    path.AddLines(pts);
                    path.AddLine(pts[^1].X, pts[^1].Y, pts[^1].X, baseY);
                    path.AddLine(pts[^1].X, baseY, pts[0].X, baseY);
                    path.CloseFigure();
                    using var fill = new SolidBrush(ColorUtil.WithAlpha(color, 40));
                    g.FillPath(fill, path);
                }

                using var pen = new Pen(color, S(2f))
                {
                    LineJoin = LineJoin.Round,
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                if (pts.Length >= 2)
                {
                    g.DrawLines(pen, pts);
                }
                else if (pts.Length == 1)
                {
                    using var b = new SolidBrush(color);
                    g.FillEllipse(b, pts[0].X - S(3), pts[0].Y - S(3), S(6), S(6));
                }
            }

            g.Restore(state);

            // crosshair, the same argument in every panel
            if (!exporting && _hoverArg >= 0 && _hoverArg < _args.Count)
            {
                var arg = _args[_hoverArg];
                float x = X(plot, arg);
                g.DrawLine(basePen, x, plot.Top, x, plot.Bottom);
                var hit = s.Points.Where(p => Equals(p.Argument, arg)).Select(p => (ChartPoint?)p).FirstOrDefault();
                string label = hit is { } hp ? FormatValue(hp.Value) : "—";
                if (hit is { } h2)
                {
                    float y = Y(plot, h2.Value, lo, hi);
                    using var ring = new SolidBrush(surface);
                    using var dot = new SolidBrush(color);
                    g.FillEllipse(ring, x - S(5), y - S(5), S(10), S(10));
                    g.FillEllipse(dot, x - S(3.5f), y - S(3.5f), S(7), S(7));
                }

                using var bold = new Font(Font, FontStyle.Bold);
                g.DrawText(
                    label,
                    bold,
                    new Rectangle(panel.Left, panel.Top, panel.Width, titleH - S(2)),
                    t.Text,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        if (!exporting && _hoverArg >= 0 && _hoverArg < _args.Count)
        {
            var hp = _panels.FirstOrDefault(p => p.Panel.Contains(_mouse));
            if (hp.Series != null)
            {
                PaintTooltip(g, t, _mouse, ArgText(_args[_hoverArg]), shown.Select(s => (ChartPalette.Series(
                    s.ColorSlot >= 0 ? s.ColorSlot : Series.IndexOf(s),
                    t.IsDark),
                    s.Points
                        .Where(p => Equals(p.Argument, _args[_hoverArg]))
                        .Select(p => FormatValue(p.Value))
                        .FirstOrDefault() ?? "—", s.Name)).Take(8).ToList());
            }
        }
    }

    private PointF[] Points(XChartSeries s, Rectangle plot, double lo, double hi)
    {
        IEnumerable<ChartPoint> pts = _continuous
            ? s.Points.OrderBy(p => ToNumber(p.Argument))
            : s.Points.OrderBy(p => _args.IndexOf(p.Argument));
        return pts.Select(p => new PointF(X(plot, p.Argument), Y(plot, p.Value, lo, hi))).ToArray();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = e.Location;
        int h = -1;
        var panel = ShowDataTable ? default : _panels.FirstOrDefault(p => p.Panel.Contains(e.Location));
        if (panel.Series != null && _args.Count > 0)
        {
            float best = float.MaxValue;
            for (int i = 0; i < _args.Count; i++)
            {
                float d = Math.Abs(X(panel.Plot, _args[i]) - e.X);
                if (d < best)
                {
                    best = d;
                    h = i;
                }
            }
        }

        if (h != _hoverArg || h >= 0)
        {
            _hoverArg = h;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverArg = -1;
        Invalidate();
    }

    protected override DataTable BuildTableCore()
    {
        var dt = new DataTable("SmallMultiples");
        var series = Series.Where(s => s.Points.Count > 0).ToList();
        dt.Columns.Add("Argument", typeof(string));
        var names = new HashSet<string> { "Argument" };
        foreach (var s in series)
        {
            var n = s.Name;
            for (int k = 2; !names.Add(n); k++)
            {
                n = $"{s.Name} ({k})";
            }

            dt.Columns.Add(n, typeof(double));
        }

        var all = series.SelectMany(s => s.Points.Select(p => p.Argument)).ToList();
        bool cont = all.Count > 0 && (all.All(a => a is DateTime) || all.All(IsNumeric));
        foreach (var a in cont ? all.Distinct().OrderBy(ToNumber) : all.Distinct())
        {
            var row = dt.NewRow();
            row[0] = ArgText(a);
            for (int i = 0; i < series.Count; i++)
            {
                var hit = series[i].Points.Where(p => Equals(p.Argument, a)).Select(p => (double?)p.Value).FirstOrDefault();
                row[i + 1] = hit.HasValue ? hit.Value : DBNull.Value;
            }

            dt.Rows.Add(row);
        }

        return dt;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _owner.Dispose();
        }

        base.Dispose(disposing);
    }
}
