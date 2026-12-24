using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// Box plots: the spread of several groups side by side (median, quartiles, whiskers at 1.5 × IQR, outliers as dots, an
/// optional mean marker and a jittered strip of every sample). Vertical or horizontal; hover for the five numbers;
/// SVG / image export and a table view. Feed raw samples; the statistics are computed.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Title), nameof(SamplesText), nameof(Orientation), nameof(ShowMean), nameof(ShowPoints), nameof(ColorByGroup), nameof(ValueFormat), nameof(ShowDataTable))]
[DefaultProperty(nameof(SamplesText))]
[Description("Box plots: median, quartiles, whiskers and outliers of several groups.")]
public class XBoxPlot : XChartBase
{
    private readonly List<BoxStats> _groups = [];
    private string _samplesText = "";
    private string _format = "";
    private Orientation _orientation = Orientation.Vertical;
    private bool _showMean = true;
    private bool _showPoints;
    private bool _colorByGroup;
    private int _slot;
    private object? _dataSource;
    private string _groupMember = "";
    private string _valueMember = "";
    private readonly List<RectangleF> _hit = [];
    private int _hover = -1;
    private Point _mouse;

    [Browsable(false)]
    public IReadOnlyList<BoxStats> Groups => _groups;

    public void SetSamples(IEnumerable<(string Group, IEnumerable<double> Samples)> groups)
    {
        _groups.Clear();
        foreach (var (name, s) in groups)
        {
            _groups.Add(BoxStats.From(name, s));
        }

        _hover = -1;
        DataChanged();
    }

    /// <summary>
    /// "Kelly: 3.1, 3.4, 2.9, 4.0; Jack: 2.2, 2.8, 3.0" (one group per line works too).
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true), Description("Groups as Name: value, value, ...; one per line or separated by semicolons.")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public string SamplesText
    {
        get => _samplesText;
        set
        {
            _samplesText = value ?? "";
            var groups = new List<(string, IEnumerable<double>)>();
            foreach (var part in _samplesText.Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                int c = part.IndexOf(':');
                if (c <= 0)
                {
                    continue;
                }

                var vals = part[(c + 1)..].Split([',', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => double.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
                        ? v
                        : double.NaN).Where(v => !double.IsNaN(v)).ToList();
                groups.Add((part[..c].Trim(), vals));
            }

            SetSamples(groups);
        }
    }

    [Category("Appearance"), DefaultValue(Orientation.Vertical)]
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            _orientation = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("A diamond at each group's mean.")]
    public bool ShowMean
    {
        get => _showMean;
        set
        {
            _showMean = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Every sample as a small jittered dot beside its box.")]
    public bool ShowPoints
    {
        get => _showPoints;
        set
        {
            _showPoints = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("One palette color per group (first eight); otherwise every box uses ColorSlot.")]
    public bool ColorByGroup
    {
        get => _colorByGroup;
        set
        {
            _colorByGroup = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(0)]
    public int ColorSlot
    {
        get => _slot;
        set
        {
            _slot = Math.Clamp(value, 0, ChartPalette.SlotCount - 1);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Value format (N1, C0…). Empty = compact numbers.")]
    public string ValueFormat
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Invalidate();
        }
    }

    [Category("Data"), DefaultValue(null), AttributeProvider(typeof(IListSource))]
    public object? DataSource
    {
        get => _dataSource;
        set
        {
            _dataSource = value;
            Rebind();
        }
    }

    /// <summary>
    /// Field that names each row's group (rows are individual samples).
    /// </summary>
    [Category("Data"), DefaultValue("")]
    public string GroupMember
    {
        get => _groupMember;
        set
        {
            _groupMember = value ?? "";
            Rebind();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string ValueMember
    {
        get => _valueMember;
        set
        {
            _valueMember = value ?? "";
            Rebind();
        }
    }

    public void Rebind()
    {
        if (_dataSource == null || _groupMember.Length == 0 || _valueMember.Length == 0)
        {
            return;
        }

        if (ListBindingHelper.GetList(_dataSource, "") is not IEnumerable list)
        {
            return;
        }

        var props = ListBindingHelper.GetListItemProperties(list);
        PropertyDescriptor? gp = props.Find(_groupMember, true);
        PropertyDescriptor? vp = props.Find(_valueMember, true);
        if (gp == null || vp == null)
        {
            return;
        }

        var groups = new List<(string Name, List<double> Values)>();
        foreach (var o in list)
        {
            var raw = vp.GetValue(o);
            if (raw == null || raw is DBNull)
            {
                continue;
            }

            string name = Convert.ToString(gp.GetValue(o), CultureInfo.CurrentCulture) ?? "";
            var g = groups.FirstOrDefault(x => x.Name == name);
            if (g.Values == null)
            {
                g = (name, []);
                groups.Add(g);
            }

            g.Values.Add(Convert.ToDouble(raw, CultureInfo.InvariantCulture));
        }

        SetSamples(groups.Select(g => (g.Name, (IEnumerable<double>)g.Values)));
    }

    private string Fmt(double v) => ChartMath.Format(v, _format, compact: true);
    private Color ColorOf(int i, XTheme t) => _colorByGroup
        ? (i < 8 ? ChartPalette.Series(i, t.IsDark) : ColorUtil.Blend(ChartPalette.Surface(t), t.Text, 0.45f))
        : ChartPalette.Series(_slot, t.IsDark);

    private protected override void RenderChart(ChartCanvas g, XTheme t, Rectangle area, bool exporting)
    {
        _hit.Clear();
        var groups = _groups.Where(x => x.Count > 0).ToList();
        if (groups.Count == 0)
        {
            g.DrawText(
                DesignMode ? "XBoxPlot: set SamplesText" : EmptyText,
                Font,
                area,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        bool vertical = _orientation == Orientation.Vertical;
        double lo = groups.Min(x => x.Min);
        double hi = groups.Max(x => x.Max);
        if (hi <= lo)
        {
            lo -= 1;
            hi += 1;
        }

        // about one label per three lines of text along the value axis
        int axisLen = vertical ? area.Height - Font.Height - S(12) : area.Width - S(80);
        var (min, max, step) = ChartMath.NiceRange(lo, hi, Math.Clamp(axisLen / Math.Max(1, Font.Height * 3), 2, 8));
        var surface = ChartPalette.Surface(t);
        int axisW = vertical
            ? Enumerable
                .Range(0, (int)Math.Round((max - min) / step) + 1)
                .Max(i => g.MeasureText(ChartMath.AxisLabel(min + i * step, max, _format), Font).Width) + S(10)
            : groups.Max(x => g.MeasureText(x.Name, Font).Width) + S(12);
        int axisH = Font.Height + S(8);
        var plot = vertical
            ? Rectangle.FromLTRB(area.Left + axisW, area.Top + S(4), area.Right - S(6), area.Bottom - axisH)
            : Rectangle.FromLTRB(area.Left + axisW, area.Top + S(4), area.Right - S(10), area.Bottom - axisH);
        if (plot.Width < S(40) || plot.Height < S(40))
        {
            return;
        }

        float V(double v) => vertical
            ? (float)(plot.Bottom - (v - min) / (max - min) * plot.Height)
            : (float)(plot.Left + (v - min) / (max - min) * plot.Width);
        // value grid and labels
        using (var grid = new Pen(ChartPalette.Grid(t)))
        {
            for (double v = min; v <= max + step / 2; v += step)
            {
                float p = V(v);
                string label = ChartMath.AxisLabel(v, max, _format);
                if (vertical)
                {
                    g.DrawLine(grid, plot.Left, p, plot.Right, p);
                    g.DrawText(
                        label,
                        Font,
                        new Rectangle(area.Left, (int)p - Font.Height / 2, axisW - S(8), Font.Height),
                        t.TextMuted,
                        TextFormatFlags.Right | TextFormatFlags.NoPadding);
                }
                else
                {
                    g.DrawLine(grid, p, plot.Top, p, plot.Bottom);
                    var sz = g.MeasureText(label, Font);
                    g.DrawText(
                        label,
                        Font,
                        new Rectangle((int)p - sz.Width / 2, plot.Bottom + S(4), sz.Width, Font.Height),
                        t.TextMuted,
                        TextFormatFlags.NoPadding);
                }
            }
        }

        int n = groups.Count;
        float band = (vertical ? plot.Width : plot.Height) / (float)n;
        float boxW = Math.Min(band * (_showPoints ? 0.36f : 0.5f), S(64f));
        var rnd = new Random(17);
        for (int i = 0; i < n; i++)
        {
            var b = groups[i];
            var color = ColorOf(_groups.IndexOf(b), t);
            float c = (vertical ? plot.Left : plot.Top) + band * i + band / 2 - (_showPoints ? boxW * 0.45f : 0);
            bool hot = !exporting && i == _hover;
            using var pen = new Pen(ColorUtil.Blend(color, t.Text, hot ? 0.35f : 0.18f), Math.Max(1f, S(1.5f)));
            RectangleF box;
            if (vertical)
            {
                g.DrawLine(pen, c, V(b.UpperWhisker), c, V(b.Q3));
                g.DrawLine(pen, c, V(b.Q1), c, V(b.LowerWhisker));
                g.DrawLine(pen, c - boxW / 4, V(b.UpperWhisker), c + boxW / 4, V(b.UpperWhisker));
                g.DrawLine(pen, c - boxW / 4, V(b.LowerWhisker), c + boxW / 4, V(b.LowerWhisker));
                box = RectangleF.FromLTRB(c - boxW / 2, V(b.Q3), c + boxW / 2, Math.Max(V(b.Q3) + 1, V(b.Q1)));
            }
            else
            {
                g.DrawLine(pen, V(b.UpperWhisker), c, V(b.Q3), c);
                g.DrawLine(pen, V(b.Q1), c, V(b.LowerWhisker), c);
                g.DrawLine(pen, V(b.UpperWhisker), c - boxW / 4, V(b.UpperWhisker), c + boxW / 4);
                g.DrawLine(pen, V(b.LowerWhisker), c - boxW / 4, V(b.LowerWhisker), c + boxW / 4);
                box = RectangleF.FromLTRB(V(b.Q1), c - boxW / 2, Math.Max(V(b.Q1) + 1, V(b.Q3)), c + boxW / 2);
            }

            g.FillRound(ColorUtil.Blend(surface, color, hot ? 0.62f : 0.45f), box, S(3f));
            g.DrawRound(color, Math.Max(1f, S(1.5f)), box, S(3f));
            using (var mp = new Pen(t.IsDark ? Color.White : ColorUtil.Blend(color, Color.Black, 0.45f), Math.Max(1.5f, S(2.5f))))
            {
                if (vertical)
                {
                    g.DrawLine(mp, box.Left, V(b.Median), box.Right, V(b.Median));
                }
                else
                {
                    g.DrawLine(mp, V(b.Median), box.Top, V(b.Median), box.Bottom);
                }
            }

            if (_showMean)
            {
                float m = V(b.Mean);
                float d = S(4.5f);
                var pts = vertical
                    ? new[] { new PointF(c, m - d), new PointF(c + d, m), new PointF(c, m + d), new PointF(c - d, m) }
                    : new[] { new PointF(m, c - d), new PointF(m + d, c), new PointF(m, c + d), new PointF(m - d, c) };
                using var path = new System.Drawing.Drawing2D.GraphicsPath();
                path.AddPolygon(pts);
                using var mb = new SolidBrush(surface);
                g.FillPath(mb, path);
                using var mpen = new Pen(ColorUtil.Blend(color, t.Text, 0.3f), Math.Max(1f, S(1.2f)));
                g.DrawPath(mpen, path);
            }

            using (var ob = new SolidBrush(color))
            {
                using (var ring = new Pen(surface, Math.Max(1f, S(1.5f))))
                {
                    foreach (var o in b.Outliers)
                    {
                        float r = S(3.5f);
                        var dot = vertical ? new RectangleF(c - r, V(o) - r, 2 * r, 2 * r) : new RectangleF(V(o) - r, c - r, 2 * r, 2 * r);
                        g.FillEllipse(ob, dot);
                        g.DrawEllipse(ring, dot);
                    }
                }
            }

            if (_showPoints)
            {
                using var pb = new SolidBrush(ColorUtil.WithAlpha(color, 150));
                float strip = c + boxW * 0.55f + boxW * 0.45f;
                foreach (var v in b.Samples)
                {
                    float j = (float)(rnd.NextDouble() - 0.5) * boxW * 0.55f;
                    float r = S(2.2f);
                    var dot = vertical
                        ? new RectangleF(strip + j - r, V(v) - r, 2 * r, 2 * r)
                        : new RectangleF(V(v) - r, strip + j - r, 2 * r, 2 * r);
                    g.FillEllipse(pb, dot);
                }
            }

            // group label
            var hitBand = vertical
                ? new RectangleF(plot.Left + band * i, plot.Top, band, plot.Height)
                : new RectangleF(plot.Left, plot.Top + band * i, plot.Width, band);
            _hit.Add(hitBand);
            if (vertical)
            {
                g.DrawText(
                    b.Name,
                    Font,
                    new Rectangle((int)hitBand.Left, plot.Bottom + S(4), (int)hitBand.Width, Font.Height),
                    t.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                g.DrawText(
                    b.Name,
                    Font,
                    new Rectangle(area.Left, (int)(hitBand.Top + band / 2 - Font.Height / 2f), axisW - S(10), Font.Height),
                    t.Text,
                    TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        using (var basePen = new Pen(ChartPalette.Baseline(t)))
        {
            if (vertical)
            {
                g.DrawLine(basePen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
            }
            else
            {
                g.DrawLine(basePen, plot.Left, plot.Top, plot.Left, plot.Bottom);
            }
        }

        if (!exporting && _hover >= 0 && _hover < n)
        {
            var b = groups[_hover];
            var color = ColorOf(_groups.IndexOf(b), t);
            var rows = new List<(Color, string, string)>
            {
                (color, Fmt(b.Median), "median"), (color, $"{Fmt(b.Q1)} – {Fmt(b.Q3)}", "middle half (Q1 – Q3)"),
                (ColorUtil.WithAlpha(
                    color,
                    110), $"{Fmt(b.LowerWhisker)} – {Fmt(b.UpperWhisker)}", "whiskers"), (ColorUtil.WithAlpha(
                        color,
                        110), Fmt(b.Mean), "mean"),
                (ColorUtil.WithAlpha(color, 110), b.Count.ToString(CultureInfo.CurrentCulture), b.Outliers.Length > 0
                    ? $"samples, {b.Outliers.Length} outlier{(b.Outliers.Length == 1 ? "" : "s")}"
                    : "samples"),
            };
            PaintTooltip(g, t, _mouse, b.Name, rows);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = e.Location;
        int h = ShowDataTable ? -1 : _hit.FindIndex(r => r.Contains(e.Location));
        if (h != _hover || h >= 0)
        {
            _hover = h;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        Invalidate();
    }

    protected override DataTable BuildTableCore()
    {
        var dt = new DataTable("Box plot");
        dt.Columns.Add("Group", typeof(string));
        foreach (var c in new[] { "Count", "Min", "Q1", "Median", "Q3", "Max", "Mean" })
        {
            dt.Columns.Add(c, c == "Count" ? typeof(int) : typeof(double));
        }

        dt.Columns.Add("Outliers", typeof(string));
        foreach (var b in _groups)
        {
            dt.Rows.Add(
                b.Name,
                b.Count,
                b.Min,
                b.Q1,
                b.Median,
                b.Q3,
                b.Max,
                b.Mean,
                string.Join(", ", b.Outliers.Select(o => o.ToString("G4", CultureInfo.CurrentCulture))));
        }

        return dt;
    }
}
