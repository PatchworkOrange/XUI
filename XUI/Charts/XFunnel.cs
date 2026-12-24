using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// A funnel: stages of a process (visits → sign-ups → orders) as centered bars in one color, with each stage's share
/// of the first and the conversion from the previous stage, so the biggest drop is obvious. Hover details and a table.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XFunnelDesigner, XUI")]
[Design.SmartTag(nameof(Title), nameof(StagesText), nameof(ShowConversion), nameof(ColorSlot), nameof(ShowDataTable))]
[Description("Funnel: process stages with the share kept and the conversion between stages.")]
public class XFunnel : XChartBase
{
    private readonly List<FunnelStage> _stages = [];
    private string _stagesText = "";
    private string _format = "";
    private int _slot;
    private bool _showConversion = true;
    private bool _highlightDrop = true;
    private object? _dataSource;
    private string _nameMember = "";
    private string _valueMember = "";
    private readonly List<RectangleF> _bars = [];
    private int _hover = -1;
    private Point _mouse;

    [Browsable(false)]
    public IReadOnlyList<FunnelStage> Stages => _stages;

    public void SetStages(IEnumerable<FunnelStage> stages)
    {
        _stages.Clear();
        _stages.AddRange(stages);
        _hover = -1;
        DataChanged();
    }

    public void SetStages(params (string Name, double Value)[] stages) => SetStages(stages.Select(s => new FunnelStage(s.Name, s.Value)));

    /// <summary>
    /// "Visited=12000; Signed up=4200; Ordered=900".
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true), Description("Stages as Name=Value; ... e.g. Visited=12000; Signed up=4200.")]
    public string StagesText
    {
        get => _stagesText;
        set
        {
            _stagesText = value ?? "";
            var list = new List<FunnelStage>();
            foreach (var part in _stagesText.Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=', 2);
                if (kv.Length == 2 && double.TryParse(kv[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                {
                    list.Add(new FunnelStage(kv[0].Trim(), v));
                }
            }

            SetStages(list);
        }
    }

    [Category("Appearance"), DefaultValue(0), Description("Palette slot 0-7 for the bars.")]
    public int ColorSlot
    {
        get => _slot;
        set
        {
            _slot = Math.Clamp(value, 0, ChartPalette.SlotCount - 1);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Conversion from each stage to the next between the bars.")]
    public bool ShowConversion
    {
        get => _showConversion;
        set
        {
            _showConversion = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Mark the biggest drop between two stages.")]
    public bool HighlightBiggestDrop
    {
        get => _highlightDrop;
        set
        {
            _highlightDrop = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Value format (e.g. N0, C0). Empty = compact numbers.")]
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

    [Category("Data"), DefaultValue("")]
    public string NameMember
    {
        get => _nameMember;
        set
        {
            _nameMember = value ?? "";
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
        if (_dataSource == null || _nameMember.Length == 0 || _valueMember.Length == 0)
        {
            return;
        }

        if (ListBindingHelper.GetList(_dataSource, "") is not IEnumerable list)
        {
            return;
        }

        var props = ListBindingHelper.GetListItemProperties(list);
        PropertyDescriptor? np = props.Find(_nameMember, true);
        PropertyDescriptor? vp = props.Find(_valueMember, true);
        if (np == null || vp == null)
        {
            return;
        }

        var stages = new List<FunnelStage>();
        foreach (var o in list)
        {
            var raw = vp.GetValue(o);
            if (raw == null || raw == DBNull.Value)
            {
                continue;
            }

            stages.Add(new FunnelStage(
                Convert.ToString(np.GetValue(o), CultureInfo.CurrentCulture) ?? "",
                Convert.ToDouble(raw, CultureInfo.InvariantCulture)));
        }

        SetStages(stages);
    }

    public event EventHandler<FunnelStageEventArgs>? StageHover;
    public event EventHandler<FunnelStageEventArgs>? StageClick;

    private string FormatValue(double v) => ChartMath.Format(v, _format, compact: true);

    private double First => _stages.Count > 0 && _stages[0].Value > 0 ? _stages[0].Value : 1;

    /// <summary>
    /// Conversion from stage i-1 to stage i (NaN for the first).
    /// </summary>
    public double Conversion(int i) => i <= 0 || i >= _stages.Count || _stages[i - 1].Value == 0
        ? double.NaN
        : _stages[i].Value / _stages[i - 1].Value;

    /// <summary>
    /// The stage with the lowest conversion from its predecessor (-1 when there are fewer than two stages).
    /// </summary>
    public int BiggestDropStage => Enumerable
        .Range(1, Math.Max(0, _stages.Count - 1))
        .Where(i => !double.IsNaN(Conversion(i)))
        .DefaultIfEmpty(-1)
        .MinBy(i => i < 0 ? double.MaxValue : Conversion(i));

    private protected override void RenderChart(ChartCanvas g, XTheme t, Rectangle area, bool exporting)
    {
        _bars.Clear();
        if (_stages.Count == 0)
        {
            g.DrawText(
                DesignMode ? "XFunnel: set StagesText" : EmptyText,
                Font,
                area,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var color = ChartPalette.Series(_slot, t.IsDark);
        var surface = ChartPalette.Surface(t);
        using var bold = new Font(Font, FontStyle.Bold);
        int labelW = Math.Min(area.Width / 3, _stages.Max(s => g.MeasureText(s.Name, Font).Width) + S(12));
        int valueW = _stages.Select((s, i) => g.MeasureText($"{FormatValue(s.Value)}  {s.Value / First:P0}", bold).Width).Max() + S(10);
        var plot = Rectangle.FromLTRB(area.Left + labelW, area.Top, area.Right - valueW, area.Bottom);
        if (plot.Width < S(40))
        {
            return;
        }

        int n = _stages.Count;
        float connector = _showConversion && n > 1 ? Font.Height + S(2) : S(4);
        float barH = Math.Min(S(46), (plot.Height - connector * (n - 1)) / n);
        if (barH < S(6))
        {
            connector = S(2);
            barH = Math.Max(1, (plot.Height - connector * (n - 1)) / n);
        }

        double max = Math.Max(1e-9, _stages.Max(s => s.Value));
        int drop = _highlightDrop ? BiggestDropStage : -1;
        float cx = plot.Left + plot.Width / 2f;
        float y = plot.Top;
        for (int i = 0; i < n; i++)
        {
            var s = _stages[i];
            float w = Math.Max(S(2), (float)(Math.Max(0, s.Value) / max * plot.Width));
            var bar = new RectangleF(cx - w / 2, y, w, barH);
            _bars.Add(bar);
            // the connector to the next stage: a soft trapezoid showing what's kept
            if (i < n - 1)
            {
                float nw = Math.Max(S(2), (float)(Math.Max(0, _stages[i + 1].Value) / max * plot.Width));
                using var path = new GraphicsPath();
                path.AddPolygon(new[] {
                    new PointF(cx - w / 2, bar.Bottom),
                    new PointF(cx + w / 2, bar.Bottom),
                    new PointF(cx + nw / 2, bar.Bottom + connector),
                    new PointF(cx - nw / 2, bar.Bottom + connector) });
                using var b = new SolidBrush(ColorUtil.WithAlpha(color, t.IsDark ? 50 : 38));
                g.FillPath(b, path);
                if (_showConversion && connector >= Font.Height)
                {
                    double conv = Conversion(i + 1);
                    string ct = double.IsNaN(conv) ? "" : $"↓ {conv:P0}";
                    bool worst = i + 1 == drop;
                    var cr = new Rectangle((int)(cx + Math.Max(w, nw) / 2 + S(8)), (int)bar.Bottom, S(140), (int)connector);
                    using var cf = worst ? new Font(Font, FontStyle.Bold) : null;
                    g.DrawText(
                        ct + (worst ? "  biggest drop" : ""),
                        cf ?? Font,
                        cr,
                        worst ? t.Text : t.TextMuted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }

            bool hot = !exporting && i == _hover;
            g.FillRound(hot ? ColorUtil.Blend(color, t.IsDark ? Color.White : Color.Black, 0.12f) : color, bar, Math.Min(S(4f), barH / 3));
            // labels center on the bar at full text height (bars can be thinner than a line of text)
            int ly = (int)(bar.Top + barH / 2 - Font.Height / 2f);
            g.DrawText(
                s.Name,
                Font,
                new Rectangle(area.Left, ly, labelW - S(10), Font.Height),
                t.Text,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            // value + share of the first stage, after the widest bar edge so it never overlaps
            var vr = new Rectangle((int)(cx + plot.Width / 2f + S(8)), ly, valueW, Font.Height);
            int vw = g.MeasureText(FormatValue(s.Value), bold, Size.Empty, TextFormatFlags.NoPadding).Width;
            g.DrawText(
                FormatValue(s.Value),
                bold,
                vr,
                t.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            if (i > 0)
            {
                g.DrawText(
                    $"{s.Value / First:P0}",
                    Font,
                    new Rectangle(vr.Left + vw + S(6), vr.Top, valueW - vw, vr.Height),
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            y += barH + connector;
        }

        if (!exporting && _hover >= 0 && _hover < n)
        {
            var s = _stages[_hover];
            var rows = new List<(Color, string, string)> { (color, FormatValue(s.Value), s.Name) };
            if (_hover > 0)
            {
                rows.Add((ColorUtil.WithAlpha(color, 90), $"{s.Value / First:P1}", "of " + _stages[0].Name));
                rows.Add((ColorUtil.WithAlpha(color, 90), $"{Conversion(_hover):P1}", "of " + _stages[_hover - 1].Name));
            }

            PaintTooltip(g, t, _mouse, $"Stage {_hover + 1} of {n}", rows);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = e.Location;
        int h = ShowDataTable
            ? -1
            : _bars.FindIndex(b => e.Y >= b.Top
                && e.Y <= b.Bottom
                && e.X >= Math.Min(b.Left, b.Left + b.Width / 2 - S(20))
                && e.X <= Math.Max(b.Right, b.Left + b.Width / 2 + S(20)));
        if (h != _hover || h >= 0)
        {
            bool changed = h != _hover;
            _hover = h;
            Invalidate();
            if (changed && h >= 0)
            {
                StageHover?.Invoke(this, new FunnelStageEventArgs(h, _stages[h]));
            }
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && _hover >= 0)
        {
            StageClick?.Invoke(this, new FunnelStageEventArgs(_hover, _stages[_hover]));
        }
    }

    protected override DataTable BuildTableCore()
    {
        var dt = new DataTable("Funnel");
        dt.Columns.Add("Stage", typeof(string));
        dt.Columns.Add("Value", typeof(double));
        dt.Columns.Add("Of first", typeof(string));
        dt.Columns.Add("Of previous", typeof(string));
        for (int i = 0; i < _stages.Count; i++)
        {
            dt.Rows.Add(
                _stages[i].Name,
                _stages[i].Value,
                (_stages[i].Value / First).ToString("P1", CultureInfo.CurrentCulture),
                i == 0 ? "" : Conversion(i).ToString("P1", CultureInfo.CurrentCulture));
        }

        return dt;
    }
}
