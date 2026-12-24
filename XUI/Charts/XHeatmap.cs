using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// A matrix of colored cells (rows × columns), e.g. activity by weekday and hour or a correlation table. Sequential or
/// diverging color scales, a color legend, values printed in cells that are big enough, hover details and a table view.
/// Fill it with <see cref="SetData"/>, bind a long-format list (row, column, value), or type it in the designer.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XHeatmapDesigner, XUI")]
[Design.SmartTag(nameof(Title), nameof(ColorScale), nameof(ShowValues), nameof(ColumnLabelsText), nameof(ValuesText), nameof(ShowDataTable))]
[Description("Heatmap: a matrix of colored cells with a sequential or diverging scale.")]
public class XHeatmap : XChartBase
{
    private string[] _rows = [];
    private string[] _cols = [];
    private double[,] _values = new double[0, 0];
    private HeatmapColorScale _scale = HeatmapColorScale.Sequential;
    private double _center;
    private double _min = double.NaN;
    private double _max = double.NaN;
    private bool _showValues = true;
    private bool _showLegend = true;
    private string _format = "";
    private string _colsText = "";
    private string _valuesText = "";
    private object? _dataSource;
    private string _rowMember = "";
    private string _colMember = "";
    private string _valueMember = "";
    private Rectangle _grid;
    private float _cellW;
    private float _cellH;
    private (int Row, int Col)? _hover;
    private Point _mouse;

    [Browsable(false)]
    public IReadOnlyList<string> RowLabels => _rows;

    [Browsable(false)]
    public IReadOnlyList<string> ColumnLabels => _cols;

    /// <summary>
    /// The value at a cell (NaN = no data).
    /// </summary>
    public double GetValue(int row, int column) => _values[row, column];

    [Category("Appearance"), DefaultValue(HeatmapColorScale.Sequential)]
    public HeatmapColorScale ColorScale
    {
        get => _scale;
        set
        {
            _scale = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(0d), Description("Diverging scale: the value shown as neutral gray.")]
    public double DivergingCenter
    {
        get => _center;
        set
        {
            _center = value;
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Fixed low end of the scale (NaN = the data's minimum).")]
    public double ScaleMinimum
    {
        get => _min;
        set
        {
            _min = value;
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Fixed high end of the scale (NaN = the data's maximum).")]
    public double ScaleMaximum
    {
        get => _max;
        set
        {
            _max = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeScaleMinimum() => !double.IsNaN(_min);
    private bool ShouldSerializeScaleMaximum() => !double.IsNaN(_max);
    private void ResetScaleMinimum() => ScaleMinimum = double.NaN;
    private void ResetScaleMaximum() => ScaleMaximum = double.NaN;

    [Category("Appearance"), DefaultValue(true), Description("Print values in cells big enough to hold them.")]
    public bool ShowValues
    {
        get => _showValues;
        set
        {
            _showValues = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("The color scale legend.")]
    public bool ShowLegend
    {
        get => _showLegend;
        set
        {
            _showLegend = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Value format (e.g. N1, 0%, C0). Empty = compact numbers.")]
    public string ValueFormat
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Invalidate();
        }
    }

    public event EventHandler<HeatmapCellEventArgs>? CellHover;
    public event EventHandler<HeatmapCellEventArgs>? CellClick;

    /// <summary>
    /// Replaces the data. <paramref name="values"/> is [row, column]; NaN marks a missing cell.
    /// </summary>
    public void SetData(IReadOnlyList<string> rows, IReadOnlyList<string> columns, double[,] values)
    {
        if (values.GetLength(0) != rows.Count || values.GetLength(1) != columns.Count)
        {
            throw new ArgumentException("The values must be rows × columns.", nameof(values));
        }

        _rows = rows.ToArray();
        _cols = columns.ToArray();
        _values = (double[,])values.Clone();
        _hover = null;
        DataChanged();
    }

    #region Designer text

    /// <summary>
    /// Column labels, comma separated: "Mon, Tue, Wed".
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true), Description("Column labels, comma separated (Mon, Tue, Wed).")]
    public string ColumnLabelsText
    {
        get => _colsText;
        set
        {
            _colsText = value ?? "";
            ParseText();
        }
    }

    /// <summary>
    /// One row per line: "Label=1, 2, 3" (a blank or '-' is a missing cell).
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true), Description("One row per line: Label=1, 2, 3 (blank or - = no data).")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public string ValuesText
    {
        get => _valuesText;
        set
        {
            _valuesText = value ?? "";
            ParseText();
        }
    }

    private void ParseText()
    {
        if (_valuesText.Trim().Length == 0)
        {
            return;
        }

        var cols = _colsText.Split(',', StringSplitOptions.TrimEntries).Where(s => s.Length > 0).ToList();
        var rows = new List<(string, double[])>();
        foreach (var line in _valuesText.Split(['\n', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = line.Split('=', 2);
            string label = kv.Length == 2 ? kv[0].Trim() : $"Row {rows.Count + 1}";
            var nums = (kv.Length == 2 ? kv[1] : kv[0])
                .Split(',')
                .Select(s => double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : double.NaN)
                .ToArray();
            rows.Add((label, nums));
        }

        int n = Math.Max(cols.Count, rows.Count == 0 ? 0 : rows.Max(r => r.Item2.Length));
        while (cols.Count < n)
        {
            cols.Add((cols.Count + 1).ToString(CultureInfo.CurrentCulture));
        }

        var v = new double[rows.Count, n];
        for (int r = 0; r < rows.Count; r++)
        {
            for (int c = 0; c < n; c++)
            {
                v[r, c] = c < rows[r].Item2.Length ? rows[r].Item2[c] : double.NaN;
            }
        }

        SetData(rows.Select(r => r.Item1).ToList(), cols, v);
    }

    #endregion

    #region Data binding

    /// <summary>
    /// A long-format list: one item per cell with a row, a column and a value property.
    /// </summary>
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
    public string RowMember
    {
        get => _rowMember;
        set
        {
            _rowMember = value ?? "";
            Rebind();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string ColumnMember
    {
        get => _colMember;
        set
        {
            _colMember = value ?? "";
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

    /// <summary>
    /// Re-reads DataSource (rows and columns keep their first-seen order; repeated cells add up).
    /// </summary>
    public void Rebind()
    {
        if (_dataSource == null || _rowMember.Length == 0 || _colMember.Length == 0 || _valueMember.Length == 0)
        {
            return;
        }

        if (ListBindingHelper.GetList(_dataSource, "") is not IEnumerable list)
        {
            return;
        }

        var props = ListBindingHelper.GetListItemProperties(list);
        PropertyDescriptor? rp = props.Find(_rowMember, true);
        PropertyDescriptor? cp = props.Find(_colMember, true);
        PropertyDescriptor? vp = props.Find(_valueMember, true);
        if (rp == null || cp == null || vp == null)
        {
            return;
        }

        var rows = new List<string>();
        var cols = new List<string>();
        var cells = new Dictionary<(string, string), double>();
        foreach (var o in list)
        {
            string r = Convert.ToString(rp.GetValue(o), CultureInfo.CurrentCulture) ?? "";
            string c = Convert.ToString(cp.GetValue(o), CultureInfo.CurrentCulture) ?? "";
            var raw = vp.GetValue(o);
            if (raw == null || raw == DBNull.Value)
            {
                continue;
            }

            if (!rows.Contains(r))
            {
                rows.Add(r);
            }

            if (!cols.Contains(c))
            {
                cols.Add(c);
            }

            cells[(r, c)] = cells.GetValueOrDefault((r, c)) + Convert.ToDouble(raw, CultureInfo.InvariantCulture);
        }

        var v = new double[rows.Count, cols.Count];
        for (int i = 0; i < rows.Count; i++)
        {
            for (int j = 0; j < cols.Count; j++)
            {
                v[i, j] = cells.TryGetValue((rows[i], cols[j]), out var x) ? x : double.NaN;
            }
        }

        SetData(rows, cols, v);
    }

    #endregion

    #region Scale

    private (double Lo, double Hi) Range()
    {
        double lo = double.MaxValue;
        double hi = double.MinValue;
        foreach (var v in _values)
        {
            if (!double.IsNaN(v))
            {
                lo = Math.Min(lo, v);
                hi = Math.Max(hi, v);
            }
        }

        if (lo == double.MaxValue)
        {
            lo = 0;
            hi = 1;
        }

        if (!double.IsNaN(_min))
        {
            lo = _min;
        }

        if (!double.IsNaN(_max))
        {
            hi = _max;
        }

        if (_scale == HeatmapColorScale.Diverging)
        {
            // symmetric around the center, so equal distances get equal intensity
            double d = Math.Max(Math.Abs(hi - _center), Math.Abs(_center - lo));
            if (double.IsNaN(_min))
            {
                lo = _center - d;
            }

            if (double.IsNaN(_max))
            {
                hi = _center + d;
            }
        }

        if (hi <= lo)
        {
            hi = lo + 1;
        }

        return (lo, hi);
    }

    /// <summary>
    /// The fill for a value on the current scale and theme.
    /// </summary>
    public Color ColorFor(double value)
    {
        var (lo, hi) = Range();
        double t = (value - lo) / (hi - lo);
        return _scale == HeatmapColorScale.Diverging ? ChartPalette.Diverging(t, Theme.IsDark) : ChartPalette.Sequential(t, Theme.IsDark);
    }

    private string FormatValue(double v) => double.IsNaN(v) ? "—" : ChartMath.Format(v, _format, compact: true);

    #endregion

    #region Paint

    private protected override void RenderChart(ChartCanvas g, XTheme t, Rectangle area, bool exporting)
    {
        int nr = _rows.Length;
        int nc = _cols.Length;
        if (nr == 0 || nc == 0)
        {
            g.DrawText(
                DesignMode ? "XHeatmap: set ColumnLabelsText and ValuesText" : EmptyText,
                Font,
                area,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var surface = ChartPalette.Surface(t);
        int rowLabelW = Math.Min(
            area.Width / 3,
            _rows.Max(r => g.MeasureText(r, Font, Size.Empty, TextFormatFlags.NoPadding).Width) + S(14));
        int colLabelH = Font.Height + S(6);
        // the scale legend stands beside the grid (a vertical bar), so rows keep the height
        var (lo0, hi0) = Range();
        int legendW = _showLegend
            ? S(14) + S(8) + new[] { lo0, hi0, _center }.Max(v => g.MeasureText(
                FormatValue(v),
                Font,
                Size.Empty,
                TextFormatFlags.NoPadding).Width) + S(10)
            : 0;
        _grid = Rectangle.FromLTRB(area.Left + rowLabelW, area.Top + colLabelH, area.Right - legendW, area.Bottom);
        if (_grid.Width < nc || _grid.Height < nr)
        {
            return;
        }

        _cellW = _grid.Width / (float)nc;
        _cellH = Math.Min(_grid.Height / (float)nr, Math.Max(_cellW, Font.Height + S(8)) * 1.2f);
        _grid.Height = (int)Math.Round(_cellH * nr);
        float gap = _cellW > S(8) && _cellH > S(8) ? S(2f) : 0; // the surface gap between fills

        // column labels: skip some when they'd collide
        int widest = _cols.Max(c => g.MeasureText(c, Font, Size.Empty, TextFormatFlags.NoPadding).Width) + S(4);
        int every = Math.Max(1, (int)Math.Ceiling(widest / Math.Max(1f, _cellW)));
        for (int c = 0; c < nc; c += every)
        {
            g.DrawText(
                _cols[c],
                Font,
                new Rectangle((int)(_grid.Left + c * _cellW - _cellW * (every - 1) / 2), area.Top, (int)(_cellW * every), colLabelH - S(4)),
                _hover?.Col == c ? t.Text : t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        int everyRow = Math.Max(1, (int)Math.Ceiling(Font.Height / Math.Max(1f, _cellH)));
        for (int r = 0; r < nr; r += everyRow)
        {
            g.DrawText(
                _rows[r],
                Font,
                new Rectangle(area.Left, (int)(_grid.Top + r * _cellH + _cellH / 2 - Font.Height / 2f), rowLabelW - S(8), Font.Height),
                _hover?.Row == r ? t.Text : t.TextMuted,
                TextFormatFlags.Right
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding);
        }

        int valueW = 0;
        if (_showValues)
        {
            foreach (var v in _values)
            {
                valueW = Math.Max(valueW, g.MeasureText(FormatValue(v), Font, Size.Empty, TextFormatFlags.NoPadding).Width);
            }
        }

        bool printValues = _showValues && valueW + S(6) <= _cellW - gap && Font.Height + S(2) <= _cellH - gap;
        using var missingPen = new Pen(ChartPalette.Grid(t), 1f);
        for (int r = 0; r < nr; r++)
        {
            for (int c = 0; c < nc; c++)
            {
                var cell = new RectangleF(_grid.Left + c * _cellW + gap / 2, _grid.Top + r * _cellH + gap / 2, _cellW - gap, _cellH - gap);
                double v = _values[r, c];
                if (double.IsNaN(v))
                {
                    g.DrawRectangle(missingPen, cell.X + 0.5f, cell.Y + 0.5f, cell.Width - 1, cell.Height - 1);
                    continue;
                }

                var fill = ColorFor(v);
                g.FillRound(fill, cell, gap > 0 ? S(2f) : 0);
                if (printValues)
                {
                    g.DrawText(
                        FormatValue(v),
                        Font,
                        Rectangle.Round(cell),
                        ChartPalette.TextOn(fill),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }

        if (_showLegend)
        {
            PaintScaleLegend(g, t, new Rectangle(_grid.Right + S(12), _grid.Top, legendW - S(12), Math.Min(_grid.Height, S(220))));
        }

        if (!exporting && _hover is { } h)
        {
            var cell = new RectangleF(_grid.Left + h.Col * _cellW, _grid.Top + h.Row * _cellH, _cellW, _cellH);
            g.DrawRound(t.Text, Math.Max(1.5f, S(1.5f)), RectangleF.Inflate(cell, -0.5f, -0.5f), S(3f));
            double v = _values[h.Row, h.Col];
            PaintTooltip(
                g,
                t,
                _mouse,
                $"{_rows[h.Row]} · {_cols[h.Col]}",
                [(double.IsNaN(v) ? surface : ColorFor(v), FormatValue(v), double.IsNaN(v) ? "no data" : "")]);
        }
    }

    private void PaintScaleLegend(ChartCanvas g, XTheme t, Rectangle r)
    {
        var (lo, hi) = Range();
        int barW = S(10);
        int steps = 32;
        float h = r.Height / (float)steps;
        for (int i = 0; i < steps; i++)
        {
            // high at the top
            var c = ColorFor(hi - (hi - lo) * (i + 0.5) / steps);
            using var b = new SolidBrush(c);
            g.FillRectangle(b, r.Left, r.Top + i * h, barW, h + 0.6f);
        }

        var labels = _scale == HeatmapColorScale.Diverging ? new[] { hi, _center, lo } : new[] { hi, lo };
        foreach (var v in labels)
        {
            float y = r.Top + (float)((hi - v) / (hi - lo)) * r.Height;
            int ty = (int)Math.Clamp(y - Font.Height / 2f, r.Top - Font.Height / 2f, r.Bottom - Font.Height / 2f);
            g.DrawText(FormatValue(v), Font, new Point(r.Left + barW + S(6), ty), t.TextMuted, TextFormatFlags.NoPadding);
        }
    }

    #endregion

    #region Input

    private (int, int)? CellAt(Point p)
    {
        if (_rows.Length == 0 || !_grid.Contains(p) || _cellW <= 0 || _cellH <= 0)
        {
            return null;
        }

        int c = (int)((p.X - _grid.Left) / _cellW);
        int r = (int)((p.Y - _grid.Top) / _cellH);
        return r >= 0 && r < _rows.Length && c >= 0 && c < _cols.Length ? (r, c) : null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = e.Location;
        var h = ShowDataTable || OverTableButton(e.Location) ? null : CellAt(e.Location);
        if (h != _hover || h != null)
        {
            bool changed = h != _hover;
            _hover = h;
            Invalidate();
            if (changed && h is { } c)
            {
                CellHover?.Invoke(
                    this,
                    new HeatmapCellEventArgs(c.Item1, c.Item2, _rows[c.Item1], _cols[c.Item2], _values[c.Item1, c.Item2]));
            }
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = null;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && CellAt(e.Location) is { } c)
        {
            CellClick?.Invoke(this, new HeatmapCellEventArgs(c.Item1, c.Item2, _rows[c.Item1], _cols[c.Item2], _values[c.Item1, c.Item2]));
        }
    }

    #endregion

    protected override DataTable BuildTableCore()
    {
        var dt = new DataTable("Heatmap");
        dt.Columns.Add("", typeof(string));
        var names = new HashSet<string> { "" };
        foreach (var c in _cols)
        {
            var n = c;
            for (int k = 2; !names.Add(n); k++)
            {
                n = $"{c} ({k})";
            }

            dt.Columns.Add(n, typeof(double));
        }

        for (int r = 0; r < _rows.Length; r++)
        {
            var row = dt.NewRow();
            row[0] = _rows[r];
            for (int c = 0; c < _cols.Length; c++)
            {
                row[c + 1] = double.IsNaN(_values[r, c]) ? DBNull.Value : _values[r, c];
            }

            dt.Rows.Add(row);
        }

        return dt;
    }
}
