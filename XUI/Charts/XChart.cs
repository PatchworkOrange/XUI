using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// Chart control: line, spline, area, stacked area, column, bar (clustered or stacked), scatter, doughnut,
/// segmented bar, candlestick and OHLC, with reference lines, bands and labels (Annotations). One value axis by design (no dual axes — they invent correlations). Crosshair tooltips listing every
/// series, per-bar hover, a legend that toggles series (colors stay with their series), selective direct labels,
/// wheel zoom / drag pan, an animated entrance, a built-in table view of the same numbers, and image export.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Series))]
[Designer("XUI.Design.XChartDesigner, XUI")]
[Design.SmartTag(nameof(Title), nameof(Subtitle), nameof(Series), nameof(Annotations), nameof(LegendPosition), nameof(ShowGrid), nameof(AllowZoom), nameof(ShowDataTable))]
[Description("Charts: line, area, column, bar, stacked, scatter, doughnut, segmented bar; tooltips, zoom, table view.")]
public partial class XChart : XControl
{
    private string _title = "";
    private string _subtitle = "";
    private string _xTitle = "";
    private string _yTitle = "";
    private string _yFormat = "";
    private string _xFormat = "";
    private string _emptyText = "No data";
    private ChartLegendPosition _legendPos = ChartLegendPosition.Top;
    private bool _showLegend = true;
    private bool _showGrid = true;
    private bool _allowZoom = true;
    private bool _animate = true;
    private bool _showTable;
    private bool _showTableButton = true;
    private bool _includeZero;
    private double _yMin = double.NaN;
    private double _yMax = double.NaN;
    private int _maxSegments = 6;
    private readonly AnimatedValue _progress;
    private double _vs;
    private double _ve = 1; // visible window as fractions of the argument domain
    private Grid.XGrid? _table;

    // per-paint state used for hit testing
    private Model? _model;

    private Rectangle _plot;
    private Rectangle _tableButton;
    private Rectangle _resetButton;
    private int _axisLeft;
    private readonly List<(XChartSeries Series, Rectangle Bounds)> _legendItems = [];
    private readonly List<(XChartSeries Series, int Category, RectangleF Bounds, double Value)> _bars = [];
    private readonly List<(int Index, GraphicsPath Path, string Name, double Value, double Share, Color Color)> _parts = [];
    private int _hoverIndex = -1;
    private int _hoverPart = -1;
    private (XChartSeries Series, int Category, double Value)? _hoverBar;
    private (XChartSeries Series, ChartPoint Point)? _hoverDot;
    private Point _mouse;
    private bool _panning;
    private int _panStartX;
    private double _panVs;
    private double _panVe;

    public XChart()
    {
        Series = new XChartSeriesCollection(this);
        _progress = CreateAnimation(1);
        _progress.Easing = Easing.EaseOutCubic;
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(520, 320);

    public event EventHandler<ChartHoverEventArgs>? PointHover;
    public event EventHandler<ChartHoverEventArgs>? PointClick;

    #region Properties

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public XChartSeriesCollection Series { get; }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string Subtitle
    {
        get => _subtitle;
        set
        {
            _subtitle = value ?? "";
            Invalidate();
        }
    }

    [Category("Axes"), DefaultValue(""), Localizable(true)]
    public string ArgumentAxisTitle
    {
        get => _xTitle;
        set
        {
            _xTitle = value ?? "";
            Invalidate();
        }
    }

    [Category("Axes"), DefaultValue(""), Localizable(true)]
    public string ValueAxisTitle
    {
        get => _yTitle;
        set
        {
            _yTitle = value ?? "";
            Invalidate();
        }
    }

    [Category("Axes"), DefaultValue(""), Description("Value axis label format (e.g. C0, N0, 0%). Empty = full numbers, compact from 10,000.")]
    public string ValueAxisFormat
    {
        get => _yFormat;
        set
        {
            _yFormat = value ?? "";
            Invalidate();
        }
    }

    [Category("Axes"), DefaultValue(""), Description("Argument label format for numbers or dates (e.g. MMM d, N0).")]
    public string ArgumentAxisFormat
    {
        get => _xFormat;
        set
        {
            _xFormat = value ?? "";
            Invalidate();
        }
    }

    [Category("Axes"), Description("Fixed value axis minimum (NaN = automatic).")]
    public double ValueAxisMinimum
    {
        get => _yMin;
        set
        {
            _yMin = value;
            Invalidate();
        }
    }

    [Category("Axes"), Description("Fixed value axis maximum (NaN = automatic).")]
    public double ValueAxisMaximum
    {
        get => _yMax;
        set
        {
            _yMax = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeValueAxisMinimum() => !double.IsNaN(_yMin);
    private bool ShouldSerializeValueAxisMaximum() => !double.IsNaN(_yMax);
    private void ResetValueAxisMinimum() => ValueAxisMinimum = double.NaN;
    private void ResetValueAxisMaximum() => ValueAxisMaximum = double.NaN;

    [Category("Axes"), DefaultValue(false), Description("Lines start the value axis at zero too (bars and areas always do).")]
    public bool ValueAxisIncludesZero
    {
        get => _includeZero;
        set
        {
            _includeZero = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Legend for two or more series (one series is named by the title).")]
    public bool ShowLegend
    {
        get => _showLegend;
        set
        {
            _showLegend = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(ChartLegendPosition.Top)]
    public ChartLegendPosition LegendPosition
    {
        get => _legendPos;
        set
        {
            _legendPos = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Hairline value gridlines.")]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(6), Description("Doughnut / segmented bar: parts past this fold into \"Other\".")]
    public int MaxSegments
    {
        get => _maxSegments;
        set
        {
            _maxSegments = Math.Clamp(value, 2, ChartPalette.SlotCount);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("No data"), Localizable(true)]
    public string EmptyText
    {
        get => _emptyText;
        set
        {
            _emptyText = value ?? "";
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Mouse wheel zooms, drag pans, double-click resets.")]
    public bool AllowZoom
    {
        get => _allowZoom;
        set
        {
            _allowZoom = value;
            if (!value)
            {
                ResetZoom();
            }
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Animate the first appearance and ReplayAnimation().")]
    public bool Animate
    {
        get => _animate;
        set => _animate = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("A small button that switches between the chart and a table of the same numbers.")]
    public bool ShowTableButton
    {
        get => _showTableButton;
        set
        {
            _showTableButton = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Shows the numbers as a table instead of the plot (the accessible twin of every chart).
    /// </summary>
    [Category("Behavior"), DefaultValue(false)]
    public bool ShowDataTable
    {
        get => _showTable;
        set
        {
            _showTable = value;
            SyncTable();
            Invalidate();
        }
    }

    [Browsable(false)]
    public bool IsZoomed => _vs > 0 || _ve < 1;

    #endregion

    #region Chart-level data binding

    private object? _dataSource;

    private string _argumentMember = "";
    private string[] _valueMembers = [];
    private ChartSeriesKind _defaultKind = ChartSeriesKind.Line;

    /// <summary>
    /// Binds one list to several series: one per ValueMembers entry (existing series with that name keep their settings).
    /// </summary>
    [Category("Data"), DefaultValue(null), AttributeProvider(typeof(IListSource))]
    public object? DataSource
    {
        get => _dataSource;
        set
        {
            _dataSource = value;
            RebuildFromData();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string ArgumentMember
    {
        get => _argumentMember;
        set
        {
            _argumentMember = value ?? "";
            RebuildFromData();
        }
    }

    [Category("Data"), Description("Value properties; each becomes a series.")]
    public string[] ValueMembers
    {
        get => _valueMembers;
        set
        {
            _valueMembers = value ?? [];
            RebuildFromData();
        }
    }

    private bool ShouldSerializeValueMembers() => _valueMembers.Length > 0;
    private void ResetValueMembers() => ValueMembers = [];

    [Category("Data"), DefaultValue(ChartSeriesKind.Line), Description("Kind for series created by ValueMembers.")]
    public ChartSeriesKind DefaultSeriesKind
    {
        get => _defaultKind;
        set
        {
            _defaultKind = value;
            RebuildFromData();
        }
    }

    public void RebuildFromData()
    {
        if (_dataSource == null || _valueMembers.Length == 0)
        {
            return;
        }

        foreach (var member in _valueMembers)
        {
            var s = Series.FirstOrDefault(x => x.ValueMember == member
                && x.DataSource == _dataSource) ?? Series[member] ?? Series.Add(member, _defaultKind);
            s.ArgumentMember = _argumentMember;
            s.ValueMember = member;
            s.DataSource = _dataSource;
        }
    }

    #endregion
    #region Model

    /// <summary>
    /// Raised when series or annotations change (small multiples reuse a chart's series collection).
    /// </summary>
    internal event Action? SeriesChangedInternal;

    internal void OnSeriesChanged(XChartSeries? series, bool data)
    {
        _model = null;
        SeriesChangedInternal?.Invoke();
        if (data && _table != null && _showTable)
        {
            SyncTable();
        }

        Invalidate();
    }

    private static bool IsBand(ChartSeriesKind k) => k is ChartSeriesKind.Column
        or ChartSeriesKind.StackedColumn
        or ChartSeriesKind.Bar
        or ChartSeriesKind.StackedBar;
    private static bool IsStacked(ChartSeriesKind k) => k is ChartSeriesKind.StackedColumn
        or ChartSeriesKind.StackedBar
        or ChartSeriesKind.StackedArea;
    private static bool IsParts(ChartSeriesKind k) => k is ChartSeriesKind.Doughnut or ChartSeriesKind.SegmentedBar;
    private static bool IsFinancial(ChartSeriesKind k) => k is ChartSeriesKind.Candlestick or ChartSeriesKind.Ohlc;
    private static double ToNumber(object a) => a is DateTime d ? d.ToOADate() : Convert.ToDouble(a, CultureInfo.InvariantCulture);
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

    private Model BuildModel()
    {
        var m = new Model();
        var withData = Series.Where(s => s.Points.Count > 0).ToList();
        m.Parts = withData.FirstOrDefault(s => s.Visible && IsParts(s.Kind));
        if (m.Parts != null)
        {
            return m;
        }

        m.Visible = withData.Where(s => s.Visible && !IsParts(s.Kind)).ToList();
        var all = withData.Where(s => !IsParts(s.Kind)).ToList(); // hidden series still define the categories (no jumping)
        m.Banded = all.Any(s => IsBand(s.Kind));
        m.Horizontal = all.Count > 0 && all.All(s => s.Kind is ChartSeriesKind.Bar or ChartSeriesKind.StackedBar);
        var args = all.SelectMany(s => s.Points.Select(p => p.Argument)).ToList();
        m.Arg = args.Count > 0 && args.All(a => a is DateTime)
            ? ArgKind.Date
            : args.Count > 0 && args.All(IsNumeric) ? ArgKind.Number : ArgKind.Category;
        if (m.Banded || m.Arg == ArgKind.Category)
        {
            IEnumerable<object> distinct = args.Distinct();
            if (m.Arg != ArgKind.Category)
            {
                distinct = distinct.OrderBy(ToNumber);
            }

            m.Categories = distinct.ToList();
            for (int i = 0; i < m.Categories.Count; i++)
            {
                m.CategoryIndex[m.Categories[i]] = i;
            }
        }

        if (!m.Banded && m.Arg != ArgKind.Category && args.Count > 0)
        {
            m.DMin = args.Min(ToNumber);
            m.DMax = args.Max(ToNumber);
            if (m.DMax == m.DMin)
            {
                m.DMin -= 1;
                m.DMax += 1;
            }
        }

        return m;
    }

    private bool Continuous(Model m) => !m.Banded && m.Arg != ArgKind.Category;

    /// <summary>
    /// Position of an argument in the domain as a fraction 0..1 (band centers for categories).
    /// </summary>
    private double Fraction(Model m, object arg)
    {
        if (Continuous(m))
        {
            return (ToNumber(arg) - m.DMin) / (m.DMax - m.DMin);
        }

        return m.CategoryIndex.TryGetValue(arg, out var i) ? (i + 0.5) / m.Categories.Count : double.NaN;
    }

    private double CategoryFraction(Model m, int i) => (i + 0.5) / Math.Max(1, m.Categories.Count);

    /// <summary>
    /// Screen coordinate along the argument axis for a domain fraction.
    /// </summary>
    private float ArgPos(Model m, double f)
    {
        double t = (f - _vs) / (_ve - _vs);
        return m.Horizontal ? (float)(_plot.Top + t * _plot.Height) : (float)(_plot.Left + t * _plot.Width);
    }

    private float ValPos(Model m, double v)
    {
        double t = (v - m.YMin) / (m.YMax - m.YMin);
        return m.Horizontal ? (float)(_plot.Left + t * _plot.Width) : (float)(_plot.Bottom - t * _plot.Height);
    }

    private float BandSize(Model m) => (float)((m.Horizontal
        ? _plot.Height
        : _plot.Width) / (Math.Max(1, m.Categories.Count) * (_ve - _vs)));

    private bool InView(double f, double slack = 0) => f >= _vs - slack && f <= _ve + slack;

    private void ComputeValueRange(Model m, int targetTicks)
    {
        double min = double.MaxValue;
        double max = double.MinValue;
        bool zero = _includeZero;
        double slack = Continuous(m) ? (_ve - _vs) * 0.02 : 0.5 / Math.Max(1, m.Categories.Count);
        var stackPos = new Dictionary<(bool Area, object Arg), double>();
        var stackNeg = new Dictionary<(bool Area, object Arg), double>();
        foreach (var s in m.Visible)
        {
            if (s.Kind is not (ChartSeriesKind.Line
                or ChartSeriesKind.Spline
                or ChartSeriesKind.Scatter
                or ChartSeriesKind.Candlestick
                or ChartSeriesKind.Ohlc))
            {
                zero = true;
            }

            foreach (var p in s.Points)
            {
                double f = Fraction(m, p.Argument);
                if (double.IsNaN(f) || !InView(f, slack))
                {
                    continue;
                }

                if (IsStacked(s.Kind))
                {
                    var key = (s.Kind == ChartSeriesKind.StackedArea, p.Argument);
                    var d = p.Value >= 0 ? stackPos : stackNeg;
                    d[key] = d.GetValueOrDefault(key) + p.Value;
                    min = Math.Min(min, d[key]);
                    max = Math.Max(max, d[key]);
                }
                else if (IsFinancial(s.Kind) && p.IsFinancial)
                {
                    min = Math.Min(min, p.Low);
                    max = Math.Max(max, p.High);
                }
                else
                {
                    min = Math.Min(min, p.Value);
                    max = Math.Max(max, p.Value);
                }
            }
        }

        foreach (var a in _annotations) // reference lines and bands stay in view
        {
            if (a.Kind is ChartAnnotationKind.ValueLine or ChartAnnotationKind.ValueBand or ChartAnnotationKind.Label
                && !double.IsNaN(a.Value))
            {
                min = Math.Min(min, a.Value);
                max = Math.Max(max, a.Value);
            }

            if (a.Kind == ChartAnnotationKind.ValueBand && !double.IsNaN(a.Value2))
            {
                min = Math.Min(min, a.Value2);
                max = Math.Max(max, a.Value2);
            }
        }

        if (min == double.MaxValue)
        {
            min = 0;
            max = 1;
        }

        if (zero)
        {
            min = Math.Min(min, 0);
            max = Math.Max(max, 0);
        }

        if (!double.IsNaN(_yMin))
        {
            min = _yMin;
        }

        if (!double.IsNaN(_yMax))
        {
            max = _yMax;
        }

        var (lo, hi, step) = ChartMath.NiceRange(min, max, targetTicks);
        if (!double.IsNaN(_yMin))
        {
            lo = _yMin;
        }

        if (!double.IsNaN(_yMax))
        {
            hi = _yMax;
        }

        m.YMin = lo;
        m.YMax = hi;
        m.YStep = step;
    }

    private string ArgText(Model m, object arg)
    {
        if (arg is DateTime d)
        {
            return d.ToString(_xFormat.Length > 0 ? _xFormat : d.TimeOfDay == TimeSpan.Zero ? "d" : "g", CultureInfo.CurrentCulture);
        }

        if (IsNumeric(arg) && _xFormat.Length > 0)
        {
            return ToNumber(arg).ToString(_xFormat, CultureInfo.CurrentCulture);
        }

        return Convert.ToString(arg, CultureInfo.CurrentCulture) ?? "";
    }

    private string ValueText(XChartSeries s, double v) => ChartMath.Format(
        v,
        s.ValueFormat.Length > 0 ? s.ValueFormat : _yFormat,
        compact: true);

    private Color SeriesColor(XChartSeries s) => ChartPalette.Series(s.ColorSlot >= 0 ? s.ColorSlot : Series.IndexOf(s), Theme.IsDark);

    #endregion

    #region Paint

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_animate && !DesignMode)
        {
            _progress.Snap(0);
            _progress.AnimateTo(1, 700);
        }
    }

    /// <summary>
    /// Replays the entrance animation.
    /// </summary>
    public void ReplayAnimation()
    {
        _progress.Snap(0);
        _progress.AnimateTo(1, _animate ? 700 : 0);
        Invalidate();
    }

    protected override void PaintControl(PaintEventArgs e) => Render(new ChartCanvas(e.Graphics, DeviceDpi));

    private bool _exporting;

    /// <summary>
    /// The chart as an SVG document (vector, current size), matching what the screen shows.
    /// </summary>
    public string ToSvg()
    {
        var canvas = ChartCanvas.Svg(Math.Max(1, Width), Math.Max(1, Height), DeviceDpi);
        _exporting = true;
        try
        {
            _progress.Snap(1);
            Render(canvas);
        }
        finally
        {
            _exporting = false;
        }

        return canvas.ToSvg();
    }

    public void SaveSvg(string path) => File.WriteAllText(path, ToSvg(), new System.Text.UTF8Encoding(false));

    private void Render(ChartCanvas g)
    {
        var t = Theme;
        var surface = ChartPalette.Surface(t);
        using (var b = new SolidBrush(surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        _legendItems.Clear();
        _bars.Clear();
        foreach (var p in _parts)
        {
            p.Path.Dispose();
        }

        _parts.Clear();
        _model ??= BuildModel();
        var m = _model;

        int pad = S(14);
        var area = Rectangle.FromLTRB(pad, pad, Width - pad, Height - pad);
        area = PaintTitle(g, t, area);
        if (_showTable)
        {
            return;
        }

        if (m.Parts != null)
        {
            PaintParts(g, t, m.Parts, area, surface);
            return;
        }

        if (m.Visible.Count == 0 && !Series.Any(s => s.Points.Count > 0))
        {
            g.DrawText(
                DesignMode && Series.Count == 0 ? "XChart: add series in the smart tag" : _emptyText,
                Font,
                area,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        area = PaintLegend(g, t, area, m);
        LayoutPlot(g, m, area);
        PaintAxes(g, t, m);

        var state = g.Save();
        float prog = _progress.Value;
        var clip = _plot;
        clip.Inflate(S(6), S(6));
        if (!m.Banded)
        {
            clip.Width = (int)(clip.Width * Math.Clamp(prog, 0, 1)); // lines draw in left to right
        }

        g.SetClip(clip);
        PaintAnnotationBands(g, t, m);
        PaintAreas(g, m, surface);
        PaintBands(g, t, m, surface, m.Banded ? prog : 1);
        PaintFinancial(g, m, surface);
        PaintLines(g, m, surface);
        PaintAnnotationLines(g, t, m, surface);
        g.Restore(state);
        if (prog >= 1)
        {
            PaintDirectLabels(g, t, m);
        }

        if (_exporting)
        {
            return; // exports show the data, not the pointer or buttons
        }

        PaintHover(g, t, m, surface);
        if (IsZoomed)
        {
            PaintResetButton(g, t);
        }
    }

    private Rectangle PaintTitle(ChartCanvas g, XTheme t, Rectangle area)
    {
        int top = area.Top;
        int buttonW = _showTableButton && !DesignMode ? S(28) : 0;
        if (_title.Length > 0)
        {
            using var tf = new Font(Font.FontFamily, Font.Size * 1.25f, FontStyle.Bold);
            g.DrawText(
                _title,
                tf,
                new Rectangle(area.Left, top, area.Width - buttonW, tf.Height + S(2)),
                t.Text,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            top += tf.Height + S(2);
        }

        if (_subtitle.Length > 0 && Height >= S(220))
        {
            g.DrawText(
                _subtitle,
                Font,
                new Rectangle(area.Left, top, area.Width - buttonW, Font.Height + S(2)),
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            top += Font.Height + S(2);
        }

        _tableButton = buttonW > 0 ? new Rectangle(area.Right - buttonW, area.Top - S(2), buttonW, S(26)) : Rectangle.Empty;
        if (!_tableButton.IsEmpty && !_exporting)
        {
            PaintTableButton(g, t);
        }

        if (top > area.Top)
        {
            top += S(10);
        }
        else if (!_tableButton.IsEmpty)
        {
            top = Math.Max(top, area.Top); // legend shares the button row
        }

        var rest = Rectangle.FromLTRB(area.Left, top, area.Right, area.Bottom);
        if (_table != null)
        {
            _table.Bounds = rest;
        }

        return rest;
    }

    private void PaintTableButton(ChartCanvas g, XTheme t)
    {
        var r = _tableButton;
        bool hot = r.Contains(_mouse);
        if (hot)
        {
            g.FillRound(ColorUtil.WithAlpha(t.Text, 18), r, S(4f));
        }

        var c = hot ? t.Text : t.TextMuted;
        using var pen = new Pen(c, Math.Max(1f, S(1.2f)));
        var ir = new RectangleF(r.Left + r.Width / 2f - S(7f), r.Top + r.Height / 2f - S(6f), S(14f), S(12f));
        if (_showTable)
        {
            // chart icon: three bars
            using var b = new SolidBrush(c);
            for (int i = 0; i < 3; i++)
            {
                float h = ir.Height * (0.45f + 0.27f * ((i * 2 + 1) % 3));
                g.FillRectangle(b, ir.Left + i * S(5f), ir.Bottom - h, S(3f), h);
            }
        }
        else
        {
            g.DrawRectangle(pen, ir.X, ir.Y, ir.Width, ir.Height);
            g.DrawLine(pen, ir.Left, ir.Top + ir.Height / 3, ir.Right, ir.Top + ir.Height / 3);
            g.DrawLine(pen, ir.Left, ir.Top + ir.Height * 2 / 3, ir.Right, ir.Top + ir.Height * 2 / 3);
            g.DrawLine(pen, ir.Left + ir.Width / 2.5f, ir.Top, ir.Left + ir.Width / 2.5f, ir.Bottom);
        }
    }

    private Rectangle PaintLegend(ChartCanvas g, XTheme t, Rectangle area, Model m)
    {
        var entries = Series.Where(s => s.Points.Count > 0 && !IsParts(s.Kind)).ToList();
        int reserveButton = !_tableButton.IsEmpty && _title.Length == 0 && _subtitle.Length == 0 ? _tableButton.Width + S(8) : 0;
        if (!_showLegend || entries.Count < 2)
        {
            return reserveButton > 0 ? Rectangle.FromLTRB(area.Left, area.Top + S(30), area.Right, area.Bottom) : area;
        }

        int keyW = S(16);
        int gap = S(18);
        int rowH = Font.Height + S(8);
        var sizes = entries.Select(s => keyW + S(6) + g.MeasureText(s.Name, Font, Size.Empty, TextFormatFlags.NoPadding).Width).ToList();
        if (_legendPos == ChartLegendPosition.Right)
        {
            int w = Math.Min(area.Width / 3, sizes.Max() + S(8));
            int y = area.Top;
            for (int i = 0; i < entries.Count; i++)
            {
                PaintLegendItem(g, t, entries[i], new Rectangle(area.Right - w, y, w, rowH));
                y += rowH;
            }

            return Rectangle.FromLTRB(area.Left, area.Top, area.Right - w - S(12), area.Bottom);
        }

        // rows that wrap
        var rows = new List<List<int>> { new() };
        int x = 0;
        int maxW = area.Width - reserveButton;
        for (int i = 0; i < entries.Count; i++)
        {
            if (x > 0 && x + sizes[i] > maxW)
            {
                rows.Add([]);
                x = 0;
            }

            rows[^1].Add(i);
            x += sizes[i] + gap;
        }

        int height = rows.Count * rowH;
        int top = _legendPos == ChartLegendPosition.Top ? area.Top : area.Bottom - height;
        for (int r = 0; r < rows.Count; r++)
        {
            x = area.Left;
            foreach (var i in rows[r])
            {
                PaintLegendItem(g, t, entries[i], new Rectangle(x, top + r * rowH, sizes[i], rowH));
                x += sizes[i] + gap;
            }
        }

        return _legendPos == ChartLegendPosition.Top
            ? Rectangle.FromLTRB(area.Left, area.Top + height + S(8), area.Right, area.Bottom)
            : Rectangle.FromLTRB(area.Left, area.Top, area.Right, area.Bottom - height - S(8));
    }

    private void PaintLegendItem(ChartCanvas g, XTheme t, XChartSeries s, Rectangle r)
    {
        _legendItems.Add((s, r));
        var color = s.Visible ? SeriesColor(s) : ColorUtil.WithAlpha(t.TextMuted, 90);
        float cy = r.Top + r.Height / 2f;
        if (s.Kind is ChartSeriesKind.Line or ChartSeriesKind.Spline)
        {
            using (var p = new Pen(color, S(2f))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                g.DrawLine(p, r.Left + S(1f), cy, r.Left + S(15f), cy);
            }
        }
        else if (s.Kind == ChartSeriesKind.Scatter)
        {
            using (var b = new SolidBrush(color))
            {
                g.FillEllipse(b, r.Left + S(4f), cy - S(4f), S(8f), S(8f));
            }
        }
        else
        {
            g.FillRound(color, new RectangleF(r.Left + S(3f), cy - S(5f), S(10f), S(10f)), S(2f));
        }

        g.DrawText(
            s.Name,
            Font,
            Rectangle.FromLTRB(r.Left + S(22), r.Top, r.Right + S(4), r.Bottom),
            s.Visible ? t.Text : t.TextMuted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    private bool EndLabelsActive(Model m) =>
        m.Visible.Count(s => s.Kind is ChartSeriesKind.Line or ChartSeriesKind.Spline or ChartSeriesKind.Area) is > 0 and <= 4
        && m.Visible.Any(s => s.Kind is ChartSeriesKind.Line or ChartSeriesKind.Spline or ChartSeriesKind.Area
            && s.Labels is ChartLabelMode.Auto or ChartLabelMode.Last);

    private void LayoutPlot(ChartCanvas g, Model m, Rectangle area)
    {
        int lineH = Font.Height;
        int xBand = lineH + S(10) + (_xTitle.Length > 0 ? lineH + S(4) : 0);
        int yTitleW = _yTitle.Length > 0 ? lineH + S(6) : 0;
        int rightPad = !m.Horizontal && EndLabelsActive(m) ? S(52) : S(6);
        // first pass to know the plot height for the tick count, then measure tick labels
        int estH = Math.Max(S(40), area.Height - xBand);
        ComputeValueRange(m, Math.Clamp((m.Horizontal ? area.Width : estH) / S(m.Horizontal ? 90 : 46), 2, 10));
        int labelW;
        if (m.Horizontal)
        {
            labelW = m.Categories.Count == 0
                ? S(20)
                : Math.Min(area.Width * 2 / 5, m.Categories.Max(c => g.MeasureText(ArgText(m, c), Font).Width) + S(10));
            xBand = lineH + S(10) + (_yTitle.Length > 0 ? lineH + S(4) : 0);
            yTitleW = _xTitle.Length > 0 ? lineH + S(6) : 0;
            rightPad = S(40);
        }
        else
        {
            labelW = S(10);
            for (double v = m.YMin; v <= m.YMax + m.YStep * 0.01; v += m.YStep)
            {
                labelW = Math.Max(
                    labelW,
                    g.MeasureText(ChartMath.AxisLabel(v, Math.Max(Math.Abs(m.YMin), Math.Abs(m.YMax)), _yFormat), Font).Width + S(8));
            }
        }

        _plot = Rectangle.FromLTRB(area.Left + yTitleW + labelW, area.Top + S(6), area.Right - rightPad, area.Bottom - xBand);
        if (_plot.Width < S(30) || _plot.Height < S(30))
        {
            _plot = Rectangle.FromLTRB(area.Left, area.Top, area.Right, Math.Max(area.Top + 1, area.Bottom - xBand));
        }

        _axisLeft = area.Left;
        // ticks from the real plot length: at least ~2.4 text heights apart
        int length = m.Horizontal ? _plot.Width : _plot.Height;
        ComputeValueRange(m, Math.Clamp((int)(length / (m.Horizontal ? S(70) : Font.Height * 2.4f)), 1, 10));
    }

    private void PaintAxes(ChartCanvas g, XTheme t, Model m)
    {
        var gridColor = ChartPalette.Grid(t);
        var baseColor = ChartPalette.Baseline(t);
        using var grid = new Pen(gridColor, 1f);
        using var basePen = new Pen(baseColor, 1f);
        var muted = t.TextMuted;
        double absMax = Math.Max(Math.Abs(m.YMin), Math.Abs(m.YMax));
        var oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;

        // value ticks + gridlines (labels that would overlap the previous one are skipped)
        float lastLabel = float.NaN;
        for (double v = m.YMin; v <= m.YMax + m.YStep * 0.01; v += m.YStep)
        {
            float pos = ValPos(m, v);
            string label = ChartMath.AxisLabel(Math.Abs(v) < m.YStep * 1e-6 ? 0 : v, absMax, _yFormat);
            if (m.Horizontal)
            {
                if (_showGrid && Math.Abs(v) > m.YStep * 1e-6)
                {
                    g.DrawLine(grid, pos, _plot.Top, pos, _plot.Bottom);
                }

                var sz = g.MeasureText(label, Font);
                if (!float.IsNaN(lastLabel) && pos - sz.Width / 2f < lastLabel + S(6))
                {
                    continue;
                }

                g.DrawText(label, Font, new Point((int)(pos - sz.Width / 2f), _plot.Bottom + S(5)), muted);
                lastLabel = pos + sz.Width / 2f;
            }
            else
            {
                if (_showGrid && Math.Abs(v) > m.YStep * 1e-6)
                {
                    g.DrawLine(grid, _plot.Left, pos, _plot.Right, pos);
                }

                if (!float.IsNaN(lastLabel) && lastLabel - pos < Font.Height + S(2))
                {
                    continue;
                }

                g.DrawText(
                    label,
                    Font,
                    new Rectangle(_plot.Left - S(200), (int)pos - Font.Height / 2, S(200) - S(8), Font.Height),
                    muted,
                    TextFormatFlags.Right | TextFormatFlags.NoPadding);
                lastLabel = pos;
            }
        }

        // baseline at zero (or the axis edge)
        double baseV = m.YMin <= 0 && m.YMax >= 0 ? 0 : m.YMin;
        float bp = ValPos(m, baseV);
        if (m.Horizontal)
        {
            g.DrawLine(basePen, bp, _plot.Top, bp, _plot.Bottom);
        }
        else
        {
            g.DrawLine(basePen, _plot.Left, bp, _plot.Right, bp);
        }

        // argument labels
        if (Continuous(m))
        {
            PaintContinuousArgs(g, m, muted);
        }
        else
        {
            PaintCategoryArgs(g, m, muted);
        }

        // axis titles
        if (_xTitle.Length > 0 && !m.Horizontal)
        {
            g.DrawText(
                _xTitle,
                Font,
                new Rectangle(_plot.Left, _plot.Bottom + Font.Height + S(10), _plot.Width, Font.Height + S(2)),
                muted,
                TextFormatFlags.HorizontalCenter);
        }

        var vTitle = m.Horizontal ? _xTitle : _yTitle;
        if (vTitle.Length > 0)
        {
            var st = g.Save();
            g.TranslateTransform(
                Math.Max(0, _plot.Left - S(4) - (m.Horizontal ? 0 : MeasureYLabels(g, m)) - Font.Height - S(4)),
                _plot.Top + _plot.Height / 2f);
            g.RotateTransform(-90);
            using var b = new SolidBrush(muted);
            using var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(vTitle, Font, b, 0, 0, sf);
            g.Restore(st);
        }

        if (m.Horizontal && _yTitle.Length > 0)
        {
            g.DrawText(
                _yTitle,
                Font,
                new Rectangle(_plot.Left, _plot.Bottom + Font.Height + S(10), _plot.Width, Font.Height + S(2)),
                muted,
                TextFormatFlags.HorizontalCenter);
        }

        g.SmoothingMode = oldMode;
    }

    private int MeasureYLabels(ChartCanvas g, Model m)
    {
        int w = 0;
        double absMax = Math.Max(Math.Abs(m.YMin), Math.Abs(m.YMax));
        for (double v = m.YMin; v <= m.YMax + m.YStep * 0.01; v += m.YStep)
        {
            w = Math.Max(w, g.MeasureText(ChartMath.AxisLabel(v, absMax, _yFormat), Font).Width);
        }

        return w;
    }

    private void PaintCategoryArgs(ChartCanvas g, Model m, Color muted)
    {
        int n = m.Categories.Count;
        if (n == 0)
        {
            return;
        }

        float band = BandSize(m);
        if (m.Horizontal)
        {
            int step = Math.Max(1, (int)Math.Ceiling((Font.Height + S(2)) / Math.Max(1f, band)));
            for (int i = 0; i < n; i += step)
            {
                double f = CategoryFraction(m, i);
                if (!InView(f))
                {
                    continue;
                }

                float y = ArgPos(m, f);
                g.DrawText(
                    ArgText(m, m.Categories[i]),
                    Font,
                    Rectangle.FromLTRB(_axisLeft, (int)(y - Font.Height / 2f), _plot.Left - S(10), (int)(y + Font.Height / 2f) + 1),
                    muted,
                    TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            return;
        }

        int maxW = 0;
        int sample = Math.Max(1, n / 60);
        for (int i = 0; i < n; i += sample)
        {
            maxW = Math.Max(maxW, g.MeasureText(ArgText(m, m.Categories[i]), Font).Width);
        }

        int stepX = Math.Max(1, (int)Math.Ceiling((maxW + S(10)) / Math.Max(1f, band)));
        for (int i = 0; i < n; i += stepX)
        {
            double f = CategoryFraction(m, i);
            if (!InView(f))
            {
                continue;
            }

            float x = ArgPos(m, f);
            var text = ArgText(m, m.Categories[i]);
            int w = g.MeasureText(text, Font).Width;
            g.DrawText(
                text,
                Font,
                new Point((int)Math.Clamp(x - w / 2f, _plot.Left - S(10), Width - w - S(2)), _plot.Bottom + S(6)),
                muted);
        }
    }

    private void PaintContinuousArgs(ChartCanvas g, Model m, Color muted)
    {
        double lo = m.DMin + _vs * (m.DMax - m.DMin);
        double hi = m.DMin + _ve * (m.DMax - m.DMin);
        var labels = new List<(double Value, string Text)>();
        if (m.Arg == ArgKind.Date)
        {
            var (ticks, fmt) = ChartMath.DateTicks(DateTime.FromOADate(lo), DateTime.FromOADate(hi), Math.Max(2, _plot.Width / S(90)));
            labels.AddRange(ticks.Select(d => (d.ToOADate(), d.ToString(
                _xFormat.Length > 0 ? _xFormat : fmt,
                CultureInfo.CurrentCulture))));
        }
        else
        {
            var (a, b, step) = ChartMath.NiceRange(lo, hi, Math.Max(2, _plot.Width / S(80)));
            for (double v = a; v <= b + step * 0.01; v += step)
            {
                if (v >= lo - step * 0.01 && v <= hi + step * 0.01)
                {
                    labels.Add((v, _xFormat.Length > 0
                        ? v.ToString(_xFormat, CultureInfo.CurrentCulture)
                        : ChartMath.AxisLabel(v, Math.Max(Math.Abs(a), Math.Abs(b)), "")));
                }
            }
        }

        int lastRight = int.MinValue;
        foreach (var (v, text) in labels)
        {
            float x = ArgPos(m, (v - m.DMin) / (m.DMax - m.DMin));
            int w = g.MeasureText(text, Font).Width;
            int left = (int)Math.Clamp(x - w / 2f, _plot.Left - S(10), Width - w - S(2));
            if (left < lastRight + S(6))
            {
                continue;
            }

            g.DrawText(text, Font, new Point(left, _plot.Bottom + S(6)), muted);
            lastRight = left + w;
        }
    }

    /// <summary>
    /// Screen points of a series (stacked areas include the series below).
    /// </summary>
    private List<(PointF Pt, ChartPoint Src, float BaseY)> SeriesPoints(Model m, XChartSeries s, Dictionary<object, double>? stackBase)
    {
        var pts = new List<(PointF, ChartPoint, float)>();
        IEnumerable<ChartPoint> ordered = Continuous(m)
            ? s.Points.OrderBy(p => ToNumber(p.Argument))
            : s.Points.OrderBy(p => m.CategoryIndex.GetValueOrDefault(p.Argument));
        foreach (var p in ordered)
        {
            double f = Fraction(m, p.Argument);
            if (double.IsNaN(f))
            {
                continue;
            }

            double baseV = 0;
            double v = p.Value;
            if (stackBase != null)
            {
                baseV = stackBase.GetValueOrDefault(p.Argument);
                v = baseV + p.Value;
                stackBase[p.Argument] = v;
            }

            pts.Add((new PointF(ArgPos(m, f), ValPos(m, v)), p, ValPos(m, stackBase != null ? baseV : Math.Clamp(0, m.YMin, m.YMax))));
        }

        return pts;
    }

    private void PaintAreas(ChartCanvas g, Model m, Color surface)
    {
        var stack = new Dictionary<object, double>();
        foreach (var s in m.Visible.Where(s => s.Kind is ChartSeriesKind.Area or ChartSeriesKind.StackedArea))
        {
            bool stacked = s.Kind == ChartSeriesKind.StackedArea;
            var pts = SeriesPoints(m, s, stacked ? stack : null);
            if (pts.Count < 2)
            {
                continue;
            }

            var color = SeriesColor(s);
            using var path = new GraphicsPath();
            path.AddLines(pts.Select(p => p.Pt).ToArray());
            path.AddLines(pts.AsEnumerable().Reverse().Select(p => new PointF(p.Pt.X, p.BaseY)).ToArray());
            path.CloseFigure();
            using (var b = new SolidBrush(ColorUtil.WithAlpha(color, stacked ? 56 : 26)))
            {
                g.FillPath(b, path);
            }

            using var pen = new Pen(color, S(2f))
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLines(pen, pts.Select(p => p.Pt).ToArray());
        }
    }

    private void PaintLines(ChartCanvas g, Model m, Color surface)
    {
        foreach (var s in m.Visible.Where(s => s.Kind is ChartSeriesKind.Line or ChartSeriesKind.Spline or ChartSeriesKind.Scatter))
        {
            var pts = SeriesPoints(m, s, null);
            var color = SeriesColor(s);
            if (s.Kind != ChartSeriesKind.Scatter && pts.Count >= 2)
            {
                using var pen = new Pen(color, S(2f))
                {
                    LineJoin = LineJoin.Round,
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                var arr = pts.Select(p => p.Pt).ToArray();
                if (s.Kind == ChartSeriesKind.Spline && arr.Length >= 3)
                {
                    g.DrawCurve(pen, arr, 0.5f);
                }
                else
                {
                    g.DrawLines(pen, arr);
                }
            }

            if (s.Kind == ChartSeriesKind.Scatter || s.ShowMarkers || pts.Count == 1)
            {
                foreach (var (pt, _, _) in pts)
                {
                    Dot(g, pt, color, surface);
                }
            }
        }

        // area markers on request
        foreach (var s in m.Visible.Where(s => s.ShowMarkers && s.Kind is ChartSeriesKind.Area))
        {
            foreach (var (pt, _, _) in SeriesPoints(m, s, null))
            {
                Dot(g, pt, SeriesColor(s), surface);
            }
        }
    }

    private void Dot(ChartCanvas g, PointF c, Color color, Color surface, float radius = 4)
    {
        float r = S(radius);
        float ring = S(2f);
        using (var b = new SolidBrush(surface))
        {
            g.FillEllipse(b, c.X - r - ring, c.Y - r - ring, (r + ring) * 2, (r + ring) * 2);
        }

        using (var b = new SolidBrush(color))
        {
            g.FillEllipse(b, c.X - r, c.Y - r, r * 2, r * 2);
        }
    }

    /// <summary>
    /// A bar with a rounded data end and a square baseline end.
    /// </summary>
    private static GraphicsPath BarPath(RectangleF r, float radius, bool horizontal, bool positive)
    {
        var path = new GraphicsPath();
        float rad = Math.Min(radius, Math.Min(r.Width, r.Height) / 2);
        if (rad <= 0.5f)
        {
            path.AddRectangle(r);
            return path;
        }

        float d = rad * 2;
        if (!horizontal && positive)
        {
            path.AddLine(r.Left, r.Bottom, r.Left, r.Top + rad);
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddLine(r.Right, r.Top + rad, r.Right, r.Bottom);
        }
        else if (!horizontal)
        {
            path.AddLine(r.Right, r.Top, r.Right, r.Bottom - rad);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.AddLine(r.Left, r.Bottom - rad, r.Left, r.Top);
        }
        else if (positive)
        {
            path.AddLine(r.Left, r.Top, r.Right - rad, r.Top);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddLine(r.Right - rad, r.Bottom, r.Left, r.Bottom);
        }
        else
        {
            path.AddLine(r.Right, r.Bottom, r.Left + rad, r.Bottom);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddLine(r.Left + rad, r.Top, r.Right, r.Top);
        }

        path.CloseFigure();
        return path;
    }

    private void PaintBands(ChartCanvas g, XTheme t, Model m, Color surface, float progress)
    {
        var bandSeries = m.Visible.Where(s => IsBand(s.Kind)).ToList();
        if (bandSeries.Count == 0)
        {
            return;
        }

        var clustered = bandSeries.Where(s => !IsStacked(s.Kind)).ToList();
        bool hasStack = bandSeries.Any(s => IsStacked(s.Kind));
        int slots = clustered.Count + (hasStack ? 1 : 0);
        // slot index per series is stable against hiding: use all band series for the slot order
        float band = BandSize(m);
        float gap = S(2f);
        float w = Math.Min(S(24f), Math.Max(S(2f), (band * 0.72f - (slots - 1) * gap) / slots));
        float total = slots * w + (slots - 1) * gap;
        var stackPos = new Dictionary<int, double>();
        var stackNeg = new Dictionary<int, double>();
        var topSegment = new Dictionary<(int Cat, bool Pos), XChartSeries>();
        foreach (var s in bandSeries.Where(s => IsStacked(s.Kind)))
        {
            foreach (var p in s.Points)
            {
                if (m.CategoryIndex.TryGetValue(p.Argument, out var ci) && p.Value != 0)
                {
                    topSegment[(ci, p.Value > 0)] = s;
                }
            }
        }

        float zero = ValPos(m, Math.Clamp(0, m.YMin, m.YMax));

        foreach (var s in bandSeries)
        {
            var color = SeriesColor(s);
            bool stacked = IsStacked(s.Kind);
            int slot = stacked ? clustered.Count : clustered.IndexOf(s);
            foreach (var p in s.Points)
            {
                if (!m.CategoryIndex.TryGetValue(p.Argument, out var ci))
                {
                    continue;
                }

                double f = CategoryFraction(m, ci);
                if (!InView(f, 0.5 / Math.Max(1, m.Categories.Count)))
                {
                    continue;
                }

                float center = ArgPos(m, f);
                float a0 = center - total / 2 + slot * (w + gap);
                double v0 = 0;
                double v1 = p.Value * progress;
                if (stacked)
                {
                    var acc = p.Value >= 0 ? stackPos : stackNeg;
                    v0 = acc.GetValueOrDefault(ci);
                    v1 = v0 + p.Value * progress;
                    acc[ci] = v0 + p.Value;
                }

                float p0 = v0 == 0 ? zero : ValPos(m, v0);
                float p1 = ValPos(m, v1);
                bool positive = p.Value >= 0;
                bool isEnd = !stacked || topSegment.GetValueOrDefault((ci, positive)) == s;
                RectangleF r = m.Horizontal
                    ? RectangleF.FromLTRB(Math.Min(p0, p1), a0, Math.Max(p0, p1), a0 + w)
                    : RectangleF.FromLTRB(a0, Math.Min(p0, p1), a0 + w, Math.Max(p0, p1));
                if (stacked && v0 != 0)
                {
                    // 2px surface gap between stacked segments
                    if (m.Horizontal)
                    {
                        if (positive)
                        {
                            r.X += gap;
                        }

                        r.Width = Math.Max(0, r.Width - gap);
                    }
                    else
                    {
                        if (!positive)
                        {
                            r.Y += gap;
                        }

                        r.Height = Math.Max(0, r.Height - gap);
                    }
                }

                bool hot = _hoverBar is { } hb && hb.Series == s && hb.Category == ci;
                var fill = hot ? ColorUtil.Lighten(color, 0.14f) : color;
                if (r.Width > 0.1f && r.Height > 0.1f)
                {
                    using var path = BarPath(r, isEnd ? S(4f) : 0, m.Horizontal, positive);
                    using var b = new SolidBrush(fill);
                    g.FillPath(b, path);
                }

                // generous hit target: the whole slot across the full band depth of this bar
                var hit = m.Horizontal
                    ? RectangleF.FromLTRB(Math.Min(p0, p1) - S(2), a0 - gap, Math.Max(p0, p1) + S(2), a0 + w + gap)
                    : RectangleF.FromLTRB(a0 - gap, Math.Min(p0, p1) - S(2), a0 + w + gap, Math.Max(p0, p1) + S(2));
                if (hit.Height < S(24) && !m.Horizontal)
                {
                    hit = RectangleF.Inflate(hit, 0, (S(24) - hit.Height) / 2);
                }

                _bars.Add((s, ci, hit, p.Value));
            }
        }
    }

    private void PaintDirectLabels(ChartCanvas g, XTheme t, Model m)
    {
        var placed = new List<Rectangle>();
        var pending = new List<(Rectangle R, string Text)>();
        // lines / areas: value at the end (or extremes)
        if (!m.Horizontal)
        {
            foreach (var s in m.Visible.Where(s => s.Kind is ChartSeriesKind.Line
                or ChartSeriesKind.Spline
                or ChartSeriesKind.Area
                or ChartSeriesKind.StackedArea))
            {
                var mode = s.Labels;
                if (mode == ChartLabelMode.None
                    || mode == ChartLabelMode.Auto && (!EndLabelsActive(m) || s.Kind == ChartSeriesKind.StackedArea))
                {
                    continue;
                }

                var pts = SeriesPoints(m, s, null).Where(p => p.Pt.X >= _plot.Left - 1 && p.Pt.X <= _plot.Right + 1).ToList();
                if (pts.Count == 0)
                {
                    continue;
                }

                var chosen = mode == ChartLabelMode.Extremes
                    ? new[] { pts.MaxBy(p => p.Src.Value), pts.MinBy(p => p.Src.Value) }.Distinct().ToList()
                    : [pts[^1]];
                foreach (var (pt, src, _) in chosen)
                {
                    var text = ValueText(s, src.Value);
                    var sz = g.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding);
                    var r = mode == ChartLabelMode.Extremes
                        ? new Rectangle((int)(pt.X - sz.Width / 2f), (int)(pt.Y - sz.Height - S(8)), sz.Width, sz.Height)
                        : new Rectangle((int)pt.X + S(8), (int)(pt.Y - sz.Height / 2f), sz.Width, sz.Height);
                    pending.Add((r, text));
                }
            }
        }

        // a collision means the labels would detach from their lines: drop them and let legend + tooltip carry it
        bool collide = pending.Any(a => pending.Any(b => !ReferenceEquals(a.Text, b.Text)
            && a.R != b.R
            && Rectangle.Inflate(a.R, 0, S(1)).IntersectsWith(b.R)));
        if (!collide)
        {
            foreach (var (r, text) in pending)
            {
                g.DrawText(text, Font, r.Location, t.TextMuted);
                placed.Add(r);
            }
        }

        // single column/bar series: value at the tip when there's room
        var bandSeries = m.Visible.Where(s => IsBand(s.Kind)).ToList();
        if (bandSeries.Count == 1 && !IsStacked(bandSeries[0].Kind) && bandSeries[0].Labels != ChartLabelMode.None)
        {
            var s = bandSeries[0];
            var bars = _bars.Where(b => b.Series == s).ToList();
            float band = BandSize(m);
            if (bars.Count <= 24 && (!m.Horizontal || band >= Font.Height + S(4)))
            {
                foreach (var b in bars)
                {
                    var text = ValueText(s, b.Value);
                    var sz = g.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding);
                    if (!m.Horizontal && sz.Width > band - S(4))
                    {
                        return; // won't fit: tooltip and table view carry it
                    }

                    var r = m.Horizontal
                        ? new Rectangle(
                            (int)(b.Value >= 0 ? b.Bounds.Right + S(4) : b.Bounds.Left - sz.Width - S(4)),
                            (int)(b.Bounds.Top + (b.Bounds.Height - sz.Height) / 2),
                            sz.Width,
                            sz.Height)
                        : new Rectangle(
                            (int)(b.Bounds.Left + (b.Bounds.Width - sz.Width) / 2),
                            (int)(b.Value >= 0 ? b.Bounds.Top - sz.Height - S(2) : b.Bounds.Bottom + S(2)),
                            sz.Width,
                            sz.Height);
                    g.DrawText(text, Font, r.Location, t.TextMuted);
                }
            }
        }
    }

    private void PaintResetButton(ChartCanvas g, XTheme t)
    {
        const string text = "Reset zoom";
        var sz = g.MeasureText(text, Font);
        _resetButton = new Rectangle(_plot.Right - sz.Width - S(14), _plot.Top + S(4), sz.Width + S(10), sz.Height + S(6));
        g.FillRound(ColorUtil.WithAlpha(t.MenuBack, 230), _resetButton, S(4f));
        g.DrawRound(
            t.MenuBorder,
            1f,
            new RectangleF(_resetButton.X + 0.5f, _resetButton.Y + 0.5f, _resetButton.Width - 1, _resetButton.Height - 1),
            S(4f));
        g.DrawText(
            text,
            Font,
            _resetButton,
            _resetButton.Contains(_mouse) ? t.Text : t.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    #endregion

    #region Parts (doughnut, segmented bar)

    private List<(string Name, double Value, Color Color)> PartList(XChartSeries s)
    {
        var pts = s.Points.Where(p => p.Value > 0).ToList();
        var list = new List<(string, double, Color)>();
        int keep = pts.Count > _maxSegments ? _maxSegments - 1 : pts.Count;
        for (int i = 0; i < keep; i++)
        {
            list.Add((Convert.ToString(
                pts[i].Argument,
                CultureInfo.CurrentCulture) ?? "", pts[i].Value, ChartPalette.Series(i, Theme.IsDark)));
        }

        if (pts.Count > keep)
        {
            list.Add(("Other", pts.Skip(keep).Sum(p => p.Value), ColorUtil.Blend(ChartPalette.Surface(Theme), Theme.TextMuted, 0.7f)));
        }

        return list;
    }

    private void PaintParts(ChartCanvas g, XTheme t, XChartSeries s, Rectangle area, Color surface)
    {
        var parts = PartList(s);
        double sum = parts.Sum(p => p.Value);
        if (sum <= 0)
        {
            g.DrawText(_emptyText, Font, area, t.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        float prog = Math.Clamp(_progress.Value, 0, 1);
        if (s.Kind == ChartSeriesKind.SegmentedBar)
        {
            PaintSegmentedBar(g, t, s, parts, sum, area, surface, prog);
            return;
        }

        // doughnut on the left, legend list with shares on the right
        int nameMax = parts.Max(p => g.MeasureText(p.Name, Font).Width);
        int legendW = Math.Min((int)(area.Width * 0.55f), nameMax + S(140));
        bool showValues = legendW - S(24) - S(100) >= Math.Min(nameMax, S(70));
        if (!showValues)
        {
            legendW = Math.Min((int)(area.Width * 0.55f), nameMax + S(84));
        }

        int d = Math.Max(S(40), Math.Min(area.Height, area.Width - legendW - S(20)));
        var ring = new RectangleF(area.Left + (area.Width - legendW - S(20) - d) / 2f, area.Top + (area.Height - d) / 2f, d, d);
        float thick = d * 0.17f;
        float angle = -90;
        for (int i = 0; i < parts.Count; i++)
        {
            var (name, value, color) = parts[i];
            float sweep = (float)(value / sum * 360) * prog;
            var path = new GraphicsPath();
            var r = ring;
            if (i == _hoverPart)
            {
                double mid = (angle + sweep / 2) * Math.PI / 180;
                r.Offset((float)Math.Cos(mid) * S(4), (float)Math.Sin(mid) * S(4));
            }

            var inner = RectangleF.Inflate(r, -thick, -thick);
            if (sweep > 0.01f)
            {
                path.AddArc(r, angle, sweep);
                path.AddArc(inner, angle + sweep, -sweep);
                path.CloseFigure();
                using var b = new SolidBrush(i == _hoverPart ? ColorUtil.Lighten(color, 0.12f) : color);
                g.FillPath(b, path);
            }

            _parts.Add((i, path, name, value, value / sum, color));
            angle += sweep;
        }

        // 2px surface gaps between segments
        if (parts.Count > 1)
        {
            using var gapPen = new Pen(surface, S(2f));
            angle = -90;
            var c = new PointF(ring.Left + d / 2f, ring.Top + d / 2f);
            foreach (var p in parts)
            {
                double rad = angle * Math.PI / 180;
                g.DrawLine(
                    gapPen,
                    c.X + (float)Math.Cos(rad) * (d / 2f - thick - S(2)),
                    c.Y + (float)Math.Sin(rad) * (d / 2f - thick - S(2)),
                    c.X + (float)Math.Cos(rad) * (d / 2f + S(6)),
                    c.Y + (float)Math.Sin(rad) * (d / 2f + S(6)));
                angle += (float)(p.Value / sum * 360) * prog;
            }
        }

        // total in the center
        var center = Rectangle.Round(RectangleF.Inflate(ring, -thick - S(6), -thick - S(6)));
        using (var big = new Font(Font.FontFamily, Math.Max(Font.Size, d / 9f / (DeviceDpi / 72f)), FontStyle.Bold))
        {
            var totalText = ValueText(s, sum);
            var sz = g.MeasureText(totalText, big);
            int y = center.Top + (center.Height - sz.Height - Font.Height) / 2;
            g.DrawText(
                totalText,
                big,
                new Rectangle(center.Left, y, center.Width, sz.Height),
                t.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            var caption = s.Name.Length > 0 && s.Name != "Series" ? s.Name : "Total";
            if (g.MeasureText(caption, Font).Width <= center.Width)
            {
                g.DrawText(
                    caption,
                    Font,
                    new Rectangle(center.Left, y + sz.Height, center.Width, Font.Height + S(2)),
                    t.TextMuted,
                    TextFormatFlags.HorizontalCenter);
            }
        }

        // legend: name, value, share
        int rowH = Font.Height + S(10);
        int ly = area.Top + Math.Max(0, (area.Height - parts.Count * rowH) / 2);
        int lx = area.Right - legendW;
        using var bold = new Font(Font, FontStyle.Bold);
        for (int i = 0; i < parts.Count; i++)
        {
            var (name, value, color) = parts[i];
            var row = new Rectangle(lx, ly + i * rowH, legendW, rowH);
            if (i == _hoverPart)
            {
                g.FillRound(ColorUtil.WithAlpha(t.Text, 14), row, S(4f));
            }

            g.FillRound(color, new RectangleF(row.Left + S(6f), row.Top + rowH / 2f - S(5f), S(10f), S(10f)), S(2f));
            int shareRight = showValues ? row.Right - S(52) : row.Right - S(4);
            g.DrawText(
                name,
                Font,
                Rectangle.FromLTRB(row.Left + S(24), row.Top, shareRight - S(48), row.Bottom),
                t.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            g.DrawText(
                (value / sum).ToString("P0", CultureInfo.CurrentCulture),
                bold,
                Rectangle.FromLTRB(shareRight - S(44), row.Top, shareRight, row.Bottom),
                t.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            if (showValues)
            {
                g.DrawText(
                    ValueText(s, value),
                    Font,
                    Rectangle.FromLTRB(row.Right - S(50), row.Top, row.Right - S(4), row.Bottom),
                    t.TextMuted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            }
        }

        if (_hoverPart >= 0 && _hoverPart < parts.Count)
        {
            var hp = parts[_hoverPart];
            PaintTooltip(
                g,
                t,
                hp.Name,
                [(hp.Color, ValueText(s, hp.Value), (hp.Value / sum).ToString("P1", CultureInfo.CurrentCulture), false)]);
        }
    }

    private void PaintSegmentedBar(
        ChartCanvas g,
        XTheme t,
        XChartSeries s,
        List<(string Name, double Value, Color Color)> parts,
        double sum,
        Rectangle area,
        Color surface,
        float prog)
    {
        int h = S(28);
        int gap = S(2);
        var bar = new Rectangle(area.Left, area.Top + S(4), area.Width, h);
        float x = bar.Left;
        float avail = (bar.Width - gap * (parts.Count - 1)) * prog;
        var printed = new bool[parts.Count];
        using var bold = new Font(Font, FontStyle.Bold);
        for (int i = 0; i < parts.Count; i++)
        {
            var (name, value, color) = parts[i];
            float w = (float)(value / sum * avail);
            var r = new RectangleF(x, bar.Top, w, h);
            var path = new GraphicsPath();
            if (w > 0.5f)
            {
                path.AddPath(RoundRect(r, S(4f)), false);
                using var b = new SolidBrush(i == _hoverPart ? ColorUtil.Lighten(color, 0.12f) : color);
                g.FillPath(b, path);
                var share = (value / sum).ToString("P0", CultureInfo.CurrentCulture);
                var sz = g.MeasureText(share, bold, Size.Empty, TextFormatFlags.NoPadding);
                if (sz.Width + S(16) <= w && prog >= 1)
                {
                    g.DrawText(share, bold, new Point((int)r.Left + S(8), (int)(r.Top + (h - sz.Height) / 2f)), ChartPalette.TextOn(color));
                    printed[i] = true;
                }
            }

            _parts.Add((i, path, name, value, value / sum, color));
            x += w + gap;
        }

        // legend under the bar, in block order; a number only for blocks too narrow to print theirs
        int lx = area.Left;
        int ly = bar.Bottom + S(12);
        int rowH = Font.Height + S(8);
        for (int i = 0; i < parts.Count; i++)
        {
            var (name, value, color) = parts[i];
            string text = printed[i] ? name : $"{name}  {(value / sum).ToString("P0", CultureInfo.CurrentCulture)}";
            int w = S(18) + g.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(18);
            if (lx + w > area.Right && lx > area.Left)
            {
                lx = area.Left;
                ly += rowH;
            }

            g.FillRound(color, new RectangleF(lx, ly + rowH / 2f - S(5f), S(10f), S(10f)), S(2f));
            g.DrawText(
                text,
                Font,
                new Rectangle(lx + S(16), ly, w, rowH),
                t.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            lx += w;
        }

        if (_hoverPart >= 0 && _hoverPart < parts.Count)
        {
            var hp = parts[_hoverPart];
            PaintTooltip(
                g,
                t,
                hp.Name,
                [(hp.Color, ValueText(s, hp.Value), (hp.Value / sum).ToString("P1", CultureInfo.CurrentCulture), false)]);
        }
    }

    private static GraphicsPath RoundRect(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        rad = Math.Min(rad, Math.Min(r.Width, r.Height) / 2);
        if (rad < 0.5f)
        {
            p.AddRectangle(r);
            return p;
        }

        float d = rad * 2;
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    #endregion

    #region Hover & tooltip

    private void PaintHover(ChartCanvas g, XTheme t, Model m, Color surface)
    {
        if (_hoverBar is { } hb)
        {
            PaintTooltip(
                g,
                t,
                ArgText(m, m.Categories[hb.Category]),
                [(SeriesColor(hb.Series), ValueText(hb.Series, hb.Value), hb.Series.Name, true)]);
            return;
        }

        if (_hoverDot is { } hd)
        {
            var c = new PointF(ArgPos(m, Fraction(m, hd.Point.Argument)), ValPos(m, hd.Point.Value));
            Dot(g, c, SeriesColor(hd.Series), surface, 5);
            PaintTooltip(
                g,
                t,
                ArgText(m, hd.Point.Argument),
                [(SeriesColor(hd.Series), ValueText(hd.Series, hd.Point.Value), hd.Series.Name, false)]);
            return;
        }

        if (_hoverIndex < 0)
        {
            return;
        }

        // crosshair: snap to the hovered argument, one tooltip listing every series there
        var arg = HoverArgument(m);
        if (arg == null)
        {
            return;
        }

        float x = ArgPos(m, Fraction(m, arg));
        if (x < _plot.Left - 1 || x > _plot.Right + 1)
        {
            return;
        }

        using (var pen = new Pen(ChartPalette.Baseline(t), 1f))
        {
            g.DrawLine(pen, x, _plot.Top, x, _plot.Bottom);
        }

        var rows = new List<(Color, string, string, bool)>();
        var stack = new Dictionary<object, double>();
        foreach (var s in m.Visible)
        {
            if (s.Kind == ChartSeriesKind.Scatter)
            {
                continue;
            }

            var match = s.Points.Where(p => Equals(p.Argument, arg)).Select(p => (ChartPoint?)p).FirstOrDefault();
            if (s.Kind == ChartSeriesKind.StackedArea)
            {
                // the dot sits on the stacked edge
                var pts = SeriesPoints(m, s, stack);
                var hit = pts.FirstOrDefault(p => Equals(p.Src.Argument, arg));
                if (match != null && hit.Src.Argument != null)
                {
                    Dot(g, hit.Pt, SeriesColor(s), surface);
                }
            }
            else if (match is { } mp && !IsBand(s.Kind) && !IsFinancial(s.Kind))
            {
                Dot(g, new PointF(x, ValPos(m, mp.Value)), SeriesColor(s), surface);
            }

            if (match is { IsFinancial: true } fp && IsFinancial(s.Kind))
            {
                var dir = fp.IsRising ? UpColor : DownColor;
                string prefix = m.Visible.Count(v => IsFinancial(v.Kind)) > 1 ? s.Name + " " : "";
                rows.Add((dir, ValueText(s, fp.Open), prefix + "Open", true));
                rows.Add((dir, ValueText(s, fp.High), prefix + "High", true));
                rows.Add((dir, ValueText(s, fp.Low), prefix + "Low", true));
                rows.Add((dir, ValueText(s, fp.Close), prefix + "Close" + (fp.Open != 0
                    ? $"  {(fp.Close - fp.Open) / fp.Open:+0.0%;-0.0%;0%}"
                    : ""), true));
            }
            else if (match is { } v)
            {
                rows.Add((SeriesColor(s), ValueText(s, v.Value), s.Name, IsBand(s.Kind)
                    || s.Kind is ChartSeriesKind.Area or ChartSeriesKind.StackedArea));
            }
        }

        if (rows.Count > 0)
        {
            PaintTooltip(g, t, ArgText(m, arg), rows);
        }
    }

    private object? HoverArgument(Model m)
    {
        if (_hoverIndex < 0)
        {
            return null;
        }

        if (!Continuous(m))
        {
            return _hoverIndex < m.Categories.Count ? m.Categories[_hoverIndex] : null;
        }

        var args = AllContinuousArgs(m);
        return _hoverIndex < args.Count ? args[_hoverIndex] : null;
    }

    private List<object> AllContinuousArgs(Model m) =>
        m.Visible
            .Where(s => s.Kind != ChartSeriesKind.Scatter)
            .SelectMany(s => s.Points.Select(p => p.Argument))
            .Distinct()
            .OrderBy(ToNumber)
            .ToList();

    /// <summary>
    /// Tooltip: the argument on top, then per series a line key, the value (strong) and the name (secondary).
    /// </summary>
    private void PaintTooltip(ChartCanvas g, XTheme t, string title, List<(Color Color, string Value, string Name, bool Block)> rows)
    {
        using var bold = new Font(Font, FontStyle.Bold);
        int padX = S(10);
        int rowH = Font.Height + S(4);
        int valueW = rows.Max(r => g.MeasureText(r.Value, bold, Size.Empty, TextFormatFlags.NoPadding).Width);
        int nameW = rows.Max(r => g.MeasureText(r.Name, Font, Size.Empty, TextFormatFlags.NoPadding).Width);
        int titleW = g.MeasureText(title, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        int w = Math.Max(titleW, S(18) + valueW + S(10) + nameW) + padX * 2;
        int h = S(8) + Font.Height + S(4) + rows.Count * rowH + S(6);
        var anchor = _mouse;
        int x = anchor.X + S(16);
        int y = anchor.Y - h - S(8);
        if (x + w > Width - S(4))
        {
            x = anchor.X - w - S(16);
        }

        if (y < S(4))
        {
            y = anchor.Y + S(20);
        }

        if (y + h > Height - S(4))
        {
            y = Height - h - S(4);
        }

        x = Math.Max(S(4), x);
        var r = new Rectangle(x, y, w, h);
        using (var sh = new SolidBrush(Color.FromArgb(t.IsDark ? 90 : 30, 0, 0, 0)))
        {
            g.FillPath(sh, RoundRect(new RectangleF(r.X + 1, r.Y + 3, r.Width, r.Height), S(6f)));
        }

        g.FillRound(t.MenuBack, r, S(6f));
        g.DrawRound(t.MenuBorder, 1f, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), S(6f));
        g.DrawText(title, Font, new Point(r.Left + padX, r.Top + S(7)), t.TextMuted, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        int ry = r.Top + S(8) + Font.Height + S(4);
        foreach (var (color, value, name, block) in rows)
        {
            float cy = ry + rowH / 2f;
            using (var p = new Pen(color, S(block ? 4f : 2f))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                g.DrawLine(p, r.Left + padX + S(1), cy, r.Left + padX + S(11), cy);
            }

            g.DrawText(value, bold, new Point(r.Left + padX + S(18), ry + S(2)), t.Text, TextFormatFlags.NoPadding);
            g.DrawText(
                name,
                Font,
                new Point(r.Left + padX + S(18) + valueW + S(10), ry + S(2)),
                t.TextMuted,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            ry += rowH;
        }
    }

    private void UpdateHover(Point p)
    {
        _mouse = p;
        var m = _model;
        int oldIndex = _hoverIndex;
        int oldPart = _hoverPart;
        var oldBar = _hoverBar;
        var oldDot = _hoverDot;
        _hoverIndex = -1;
        _hoverPart = -1;
        _hoverBar = null;
        _hoverDot = null;
        if (m == null || _showTable)
        {
            InvalidateIfChanged();
            return;
        }

        if (m.Parts != null)
        {
            foreach (var part in _parts)
            {
                if (part.Path.IsVisible(p))
                {
                    _hoverPart = part.Index;
                    break;
                }
            }
        }
        else if (_plot.Contains(p))
        {
            var bar = _bars.LastOrDefault(b => b.Bounds.Contains(p));
            if (bar.Series != null)
            {
                _hoverBar = (bar.Series, bar.Category, bar.Value);
            }
            else
            {
                // scatter: nearest point within 24px
                double best = S(24) * S(24);
                foreach (var s in m.Visible.Where(s => s.Kind == ChartSeriesKind.Scatter))
                {
                    foreach (var pt in s.Points)
                    {
                        float x = ArgPos(m, Fraction(m, pt.Argument));
                        float y = ValPos(m, pt.Value);
                        double d = (x - p.X) * (x - p.X) + (y - p.Y) * (y - p.Y);
                        if (d < best)
                        {
                            best = d;
                            _hoverDot = (s, pt);
                        }
                    }
                }

                if (_hoverDot == null && m.Visible.Any(s => s.Kind != ChartSeriesKind.Scatter && !IsBand(s.Kind)))
                {
                    _hoverIndex = NearestIndex(m, m.Horizontal ? p.Y : p.X);
                }
            }
        }

        InvalidateIfChanged();

        void InvalidateIfChanged()
        {
            if (oldIndex != _hoverIndex
                || oldPart != _hoverPart
                || !Equals(oldBar, _hoverBar)
                || !Equals(oldDot, _hoverDot)
                || _hoverIndex >= 0
                || _hoverPart >= 0
                || _hoverBar != null
                || _hoverDot != null)
            {
                Invalidate();
                if (oldIndex != _hoverIndex || oldPart != _hoverPart || !Equals(oldBar, _hoverBar) || !Equals(oldDot, _hoverDot))
                {
                    RaiseHover();
                }
            }
        }
    }

    private int NearestIndex(Model m, int pos)
    {
        if (!Continuous(m))
        {
            int best = -1;
            float bd = float.MaxValue;
            for (int i = 0; i < m.Categories.Count; i++)
            {
                float d = Math.Abs(ArgPos(m, CategoryFraction(m, i)) - pos);
                if (d < bd)
                {
                    bd = d;
                    best = i;
                }
            }

            return best;
        }

        var args = AllContinuousArgs(m);
        int bi = -1;
        float bdist = float.MaxValue;
        for (int i = 0; i < args.Count; i++)
        {
            float d = Math.Abs(ArgPos(m, Fraction(m, args[i])) - pos);
            if (d < bdist)
            {
                bdist = d;
                bi = i;
            }
        }

        return bi;
    }

    private ChartHoverEventArgs? CurrentHover()
    {
        var m = _model;
        if (m == null)
        {
            return null;
        }

        if (_hoverBar is { } hb)
        {
            return new ChartHoverEventArgs(hb.Series, m.Categories[hb.Category], hb.Value);
        }

        if (_hoverDot is { } hd)
        {
            return new ChartHoverEventArgs(hd.Series, hd.Point.Argument, hd.Point.Value);
        }

        if (_hoverPart >= 0 && m.Parts != null && _hoverPart < _parts.Count)
        {
            return new ChartHoverEventArgs(m.Parts, _parts[_hoverPart].Name, _parts[_hoverPart].Value);
        }

        if (HoverArgument(m) is { } a)
        {
            return new ChartHoverEventArgs(null, a, double.NaN);
        }

        return null;
    }

    private void RaiseHover()
    {
        if (CurrentHover() is { } e)
        {
            PointHover?.Invoke(this, e);
        }
    }

    #endregion

    #region Mouse & keyboard

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_panning && _model is { } m)
        {
            double span = _panVe - _panVs;
            double d = (e.X - _panStartX) / (double)Math.Max(1, m.Horizontal ? _plot.Height : _plot.Width) * span;
            if (m.Horizontal)
            {
                d = (e.Y - _panStartX) / (double)Math.Max(1, _plot.Height) * span;
            }

            double vs = Math.Clamp(_panVs - d, 0, 1 - span);
            _vs = vs;
            _ve = vs + span;
            _model = null;
            Invalidate();
            return;
        }

        bool overLegend = _legendItems.Any(i => i.Bounds.Contains(e.Location))
            || _tableButton.Contains(e.Location)
            || IsZoomed && _resetButton.Contains(e.Location);
        Cursor = overLegend ? Cursors.Hand : Cursors.Default;
        if (_tableButton.Contains(e.Location) != _tableButton.Contains(_mouse))
        {
            Invalidate(_tableButton);
        }

        UpdateHover(e.Location);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _mouse = new Point(-1000, -1000);
        _hoverIndex = -1;
        _hoverPart = -1;
        _hoverBar = null;
        _hoverDot = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_tableButton.Contains(e.Location))
        {
            ShowDataTable = !_showTable;
            return;
        }

        if (IsZoomed && _resetButton.Contains(e.Location))
        {
            ResetZoom();
            return;
        }

        var legend = _legendItems.FirstOrDefault(i => i.Bounds.Contains(e.Location));
        if (legend.Series != null && !DesignMode)
        {
            // keep at least one series showing
            if (!legend.Series.Visible || Series.Count(s => s.Visible && s.Points.Count > 0) > 1)
            {
                legend.Series.Visible = !legend.Series.Visible;
            }

            return;
        }

        if (e.Clicks >= 2 && IsZoomed)
        {
            ResetZoom();
            return;
        }

        if (CurrentHover() is { } h)
        {
            PointClick?.Invoke(this, h);
        }

        if (_allowZoom && _model is { Parts: null } && _plot.Contains(e.Location) && IsZoomed)
        {
            _panning = true;
            _panStartX = _model.Horizontal ? e.Y : e.X;
            _panVs = _vs;
            _panVe = _ve;
            Capture = true;
            Cursor = Cursors.SizeAll;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_panning)
        {
            _panning = false;
            Capture = false;
            Cursor = Cursors.Default;
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_allowZoom || _model is not { Parts: null } m || !_plot.Contains(e.Location))
        {
            return;
        }

        double span = _ve - _vs;
        double minSpan = Continuous(m) ? 0.01 : Math.Min(1, 2.0 / Math.Max(1, m.Categories.Count));
        double newSpan = Math.Clamp(span * (e.Delta > 0 ? 0.8 : 1.25), minSpan, 1);
        double at = m.Horizontal
            ? (e.Y - _plot.Top) / (double)Math.Max(1, _plot.Height)
            : (e.X - _plot.Left) / (double)Math.Max(1, _plot.Width);
        double focus = _vs + at * span;
        double vs = Math.Clamp(focus - at * newSpan, 0, 1 - newSpan);
        _vs = vs;
        _ve = vs + newSpan;
        if (newSpan >= 1)
        {
            _vs = 0;
            _ve = 1;
        }

        _model = null;
        Invalidate();
    }

    /// <summary>
    /// Zooms the argument axis to a window (fractions 0..1 of the data range).
    /// </summary>
    public void ZoomTo(double start, double end)
    {
        start = Math.Clamp(start, 0, 1);
        end = Math.Clamp(end, 0, 1);
        if (end - start < 0.005)
        {
            return;
        }

        _vs = start;
        _ve = end;
        _model = null;
        Invalidate();
    }

    public void ResetZoom()
    {
        _vs = 0;
        _ve = 1;
        _model = null;
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Left
        or Keys.Right
        or Keys.Up
        or Keys.Down
        or Keys.Home
        or Keys.End
        || base.IsInputKey(keyData);

    /// <summary>
    /// Keyboard shows the same readout as hover: ←/→ step through the arguments (or parts).
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var m = _model;
        if (m == null)
        {
            return;
        }

        int count = m.Parts != null ? _parts.Count : Continuous(m) ? AllContinuousArgs(m).Count : m.Categories.Count;
        if (count == 0)
        {
            return;
        }

        int cur = m.Parts != null ? _hoverPart : _hoverIndex;
        int next = e.KeyCode switch
        {
            Keys.Right or Keys.Down => Math.Min(count - 1, cur + 1),
            Keys.Left or Keys.Up => Math.Max(0, cur < 0 ? 0 : cur - 1),
            Keys.Home => 0,
            Keys.End => count - 1,
            Keys.Escape => -1,
            _ => int.MinValue,
        };
        if (next == int.MinValue)
        {
            return;
        }

        _hoverBar = null;
        _hoverDot = null;
        if (m.Parts != null)
        {
            _hoverPart = next;
        }
        else
        {
            _hoverIndex = next;
            if (next >= 0)
            {
                // ensure the tooltip anchors at the point
                var arg = Continuous(m) ? AllContinuousArgs(m)[next] : m.Categories[next];
                float pos = ArgPos(m, Fraction(m, arg));
                _mouse = m.Horizontal
                    ? new Point(_plot.Left + _plot.Width / 2, (int)pos)
                    : new Point((int)pos, _plot.Top + _plot.Height / 3);
            }
        }

        if (m.Parts != null && next >= 0 && next < _parts.Count)
        {
            var bounds = _parts[next].Path.GetBounds();
            _mouse = new Point((int)(bounds.Left + bounds.Width / 2), (int)(bounds.Top + bounds.Height / 2));
        }

        RaiseHover();
        Invalidate();
        e.Handled = true;
    }

    #endregion

    #region Table view & export

    private void SyncTable()
    {
        if (!_showTable)
        {
            if (_table != null)
            {
                _table.Visible = false;
            }

            return;
        }

        if (_table == null)
        {
            _table = new Grid.XGrid
            {
                ReadOnly = true,
                ShowHeaderFilterButtons = false,
                ColumnAutoWidth = true,
                ShowDetails = false
            };
            Controls.Add(_table);
        }

        _table.DataSource = BuildTable();
        _table.Visible = true;
        Invalidate();
    }

    /// <summary>
    /// The chart's numbers as a table (argument + one column per series; parts: name, value, share).
    /// </summary>
    public DataTable BuildTable()
    {
        var dt = new DataTable("Chart");
        var m = _model ??= BuildModel();
        if (m.Parts is { } ps)
        {
            dt.Columns.Add("Part", typeof(string));
            dt.Columns.Add(ps.Name, typeof(double));
            dt.Columns.Add("Share", typeof(string));
            double sum = ps.Points.Where(p => p.Value > 0).Sum(p => p.Value);
            foreach (var p in ps.Points)
            {
                dt.Rows.Add(
                    Convert.ToString(p.Argument, CultureInfo.CurrentCulture),
                    p.Value,
                    sum > 0 ? (p.Value / sum).ToString("P1", CultureInfo.CurrentCulture) : "");
            }

            return dt;
        }

        var series = Series.Where(s => s.Points.Count > 0 && !IsParts(s.Kind)).ToList();
        dt.Columns.Add(_xTitle.Length > 0 ? _xTitle : "Argument", typeof(string));
        var names = new HashSet<string>();
        var cols = new List<(XChartSeries Series, Func<ChartPoint, double> Pick)>();
        foreach (var s in series)
        {
            var parts = IsFinancial(s.Kind)
                ? new (string, Func<ChartPoint, double>)[] {
                    (" open", p => p.Open),
                    (" high", p => p.High),
                    (" low", p => p.Low),
                    (" close", p => p.Close) }
                : [("", p => p.Value)];
            foreach (var (suffix, pick) in parts)
            {
                var n = s.Name + suffix;
                for (int k = 2; !names.Add(n); k++)
                {
                    n = $"{s.Name}{suffix} ({k})";
                }

                dt.Columns.Add(n, typeof(double));
                cols.Add((s, pick));
            }
        }

        IEnumerable<object> args = series.SelectMany(s => s.Points.Select(p => p.Argument)).Distinct();
        if (m.Arg != ArgKind.Category || Continuous(m))
        {
            args = args.OrderBy(ToNumber);
        }

        foreach (var a in args)
        {
            var row = dt.NewRow();
            row[0] = ArgText(m, a);
            for (int i = 0; i < cols.Count; i++)
            {
                var (s, pick) = cols[i];
                var hit = s.Points.Where(p => Equals(p.Argument, a)).Select(p => (ChartPoint?)p).FirstOrDefault();
                row[i + 1] = hit.HasValue && !double.IsNaN(pick(hit.Value)) ? pick(hit.Value) : DBNull.Value;
            }

            dt.Rows.Add(row);
        }

        return dt;
    }

    /// <summary>
    /// Renders the chart to a bitmap (the current size by default).
    /// </summary>
    public Bitmap ToBitmap(Size? size = null)
    {
        var sz = size ?? Size;
        var old = Size;
        bool resize = size.HasValue && size.Value != old;
        if (resize)
        {
            Size = sz;
        }

        _progress.Snap(1);
        var bmp = new Bitmap(Math.Max(1, sz.Width), Math.Max(1, sz.Height), PixelFormat.Format32bppArgb);
        DrawToBitmap(bmp, new Rectangle(Point.Empty, sz));
        if (resize)
        {
            Size = old;
        }

        return bmp;
    }

    public void SaveImage(string path)
    {
        using var bmp = ToBitmap();
        var ext = Path.GetExtension(path).ToLowerInvariant();
        bmp.Save(path, ext switch
        {
            ".jpg" or ".jpeg" => ImageFormat.Jpeg,
            ".bmp" => ImageFormat.Bmp,
            ".gif" => ImageFormat.Gif,
            _ => ImageFormat.Png
        });
    }

    public void CopyImage()
    {
        using var bmp = ToBitmap();
        Clipboard.SetImage(bmp);
    }

    #endregion

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var p in _parts)
            {
                p.Path.Dispose();
            }
        }

        base.Dispose(disposing);
    }
}
