using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Pivot;

/// <summary>
/// Pivot grid: summarizes any list / DataTable by row and column fields (with date and range grouping), several
/// data fields with six summary types and Show-as calculations, subtotals and grand totals, expand / collapse,
/// tabular or compact row layout, field drag-and-drop between areas, value filters, sorting by value or summary,
/// top N, data bars and color scales, drill-down to the source rows, field list, layout save / restore, and export
/// to XLSX / CSV or a workbook. Only visible cells are painted.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XPivotGridDesigner, XUI")]
[Design.SmartTag(nameof(RowLayout), nameof(ShowRowTotals), nameof(ShowColumnTotals), nameof(ShowRowGrandTotals), nameof(ShowColumnGrandTotals), nameof(ShowFilterArea), nameof(ShowFieldHeaders), nameof(AllowDrag))]
[Docking(DockingBehavior.Ask)]
[DefaultEvent(nameof(CellDoubleClick)), DefaultProperty(nameof(DataSource))]
[ComplexBindingProperties(nameof(DataSource), nameof(DataMember))]
[Description("Pivot grid: rows × columns summaries with totals, grouping, filters, drill-down and export.")]
public partial class XPivotGrid : XControl
{
    private object? _dataSource;
    private string _dataMember = "";
    private IList? _list;
    private PropertyDescriptorCollection _props = PropertyDescriptorCollection.Empty;
    private readonly PivotFieldCollection _fields;
    private int _update;
    private bool _dirty = true;
    private bool _layoutDirty = true;
    private PivotResult? _result;
    private readonly HashSet<string> _collapsedRows = [];
    private readonly HashSet<string> _collapsedCols = [];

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

    private int _scrollX;
    private int _scrollY;

    public XPivotGrid()
    {
        _fields = new PivotFieldCollection(this);
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
        AllowDrop = true;
        _vbar.Scroll += (_, _) =>
        {
            _scrollY = _vbar.Value;
            Invalidate();
        };
        _hbar.Scroll += (_, _) =>
        {
            _scrollX = _hbar.Value;
            Invalidate();
        };
        Controls.Add(_vbar);
        Controls.Add(_hbar);
    }

    protected override Size DefaultSize => new(640, 400);

    #region Events

    public event EventHandler? DataSourceChanged;

    /// <summary>
    /// Raised after the summaries are recomputed (data, fields, filters or grouping changed).
    /// </summary>
    public event EventHandler? DataRefreshed;

    /// <summary>
    /// Raised when a field moves to another area or position.
    /// </summary>
    public event EventHandler<PivotFieldEventArgs>? FieldAreaChanged;

    public event EventHandler<PivotCellEventArgs>? CellClick;

    /// <summary>
    /// Double-clicking a data cell; the default action (drill-down) runs unless you handle this.
    /// </summary>
    public event EventHandler<PivotCellEventArgs>? CellDoubleClick;

    public event EventHandler<PivotCellFormattingEventArgs>? CellFormatting;
    public event EventHandler? SelectionChanged;

    #endregion

    #region Data

    [Category("Data"), DefaultValue(null), AttributeProvider(typeof(IListSource)), RefreshProperties(RefreshProperties.Repaint)]
    [Description("List, BindingList, DataTable, DataSet (with DataMember), BindingSource or any IEnumerable.")]
    public object? DataSource
    {
        get => _dataSource;
        set
        {
            if (ReferenceEquals(_dataSource, value))
            {
                return;
            }

            _dataSource = value;
            Bind();
        }
    }

    [Category("Data"), DefaultValue(""), Editor("System.Windows.Forms.Design.DataMemberListEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    public string DataMember
    {
        get => _dataMember;
        set
        {
            _dataMember = value ?? "";
            Bind();
        }
    }

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), MergableProperty(false)]
    public PivotFieldCollection Fields => _fields;

    /// <summary>
    /// The bound rows.
    /// </summary>
    [Browsable(false)]
    public IList? List => _list;

    /// <summary>
    /// The current summaries (computed on demand).
    /// </summary>
    [Browsable(false)]
    public PivotResult Result
    {
        get
        {
            EnsureResult();
            return _result!;
        }
    }

    public void BeginUpdate() => _update++;

    public void EndUpdate()
    {
        if (_update > 0 && --_update == 0)
        {
            if (_dirty)
            {
                Refresh2();
            }
            else
            {
                Invalidate();
            }
        }
    }

    private void Bind()
    {
        if (_list is IBindingList bl)
        {
            bl.ListChanged -= OnListChanged;
        }

        if (_list is INotifyCollectionChanged ncc)
        {
            ncc.CollectionChanged -= OnCollectionChanged;
        }

        _list = null;
        _props = PropertyDescriptorCollection.Empty;
        if (_dataSource != null)
        {
            var obj = ListBindingHelper.GetList(_dataSource, _dataMember);
            _list = obj switch
            {
                IList l => l,
                IEnumerable e => e.Cast<object>().ToList(),
                _ => null
            };
            if (_list != null)
            {
                _props = ListBindingHelper.GetListItemProperties(_list);
                if (_props.Count == 0 && _list.Count > 0 && _list[0] is { } first)
                {
                    _props = TypeDescriptor.GetProperties(first);
                }
            }

            if (_list is IBindingList b2)
            {
                b2.ListChanged += OnListChanged;
            }
            else if (_list is INotifyCollectionChanged n2)
            {
                n2.CollectionChanged += OnCollectionChanged;
            }
        }

        ResolveFields();
        DataSourceChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnListChanged(object? s, ListChangedEventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnListChanged(s, e));
        }
        else if (e.ListChangedType is ListChangedType.PropertyDescriptorAdded
            or ListChangedType.PropertyDescriptorDeleted
            or ListChangedType.PropertyDescriptorChanged)
        {
            Bind();
        }
        else
        {
            MarkDirty();
        }
    }

    private void OnCollectionChanged(object? s, NotifyCollectionChangedEventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnCollectionChanged(s, e));
        }
        else
        {
            MarkDirty();
        }
    }

    private void ResolveFields()
    {
        foreach (var f in _fields)
        {
            f._prop = f.FieldName.Length > 0 ? _props.Find(f.FieldName, true) : null;
        }

        MarkDirty();
    }

    /// <summary>
    /// Adds a hidden field for every property of the data source that has none yet (the field list then offers them).
    /// </summary>
    public void RetrieveFields()
    {
        BeginUpdate();
        foreach (PropertyDescriptor p in _props)
        {
            if (!p.IsBrowsable || _fields[p.Name] != null)
            {
                continue;
            }

            var t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
            if (t != typeof(string) && typeof(IEnumerable).IsAssignableFrom(t))
            {
                continue;
            }

            _fields.Add(p.Name);
        }

        EndUpdate();
    }

    /// <summary>
    /// Recomputes the summaries now (normally automatic).
    /// </summary>
    public void RefreshData()
    {
        MarkDirty();
        EnsureResult();
    }

    internal void OnFieldsStructureChanged()
    {
        if (_list != null || _props.Count > 0)
        {
            foreach (var f in _fields)
            {
                f._prop = f.FieldName.Length > 0 ? _props.Find(f.FieldName, true) : null;
            }
        }

        MarkDirty();
        NotifyFieldListChanged();
    }

    internal void OnFieldChanged(PivotField f, bool data)
    {
        if (data)
        {
            MarkDirty();
        }
        else
        {
            _layoutDirty = true;
            Invalidate();
        }

        NotifyFieldListChanged();
    }

    private void MarkDirty()
    {
        _dirty = true;
        _layoutDirty = true;
        if (_update == 0)
        {
            Invalidate();
        }
    }

    private void Refresh2()
    {
        EnsureResult();
        Invalidate();
    }

    private void EnsureResult()
    {
        if (!_dirty && _result != null)
        {
            return;
        }

        _dirty = false;
        _layoutDirty = true;
        // text in Values can only be counted
        foreach (var f in _fields)
        {
            if (f.Area == PivotArea.Data
                && f._prop != null
                && !f.IsNumeric
                && f.SummaryType is PivotSummaryType.Sum or PivotSummaryType.Average or PivotSummaryType.Min or PivotSummaryType.Max)
            {
                f.SetSummarySilently(PivotSummaryType.Count);
            }
        }

        _result = PivotResult.Build(
            _list ?? (IList)Array.Empty<object>(),
            _fields,
            (path, rows) => (rows ? _collapsedRows : _collapsedCols).Contains(path));
        DataRefreshed?.Invoke(this, EventArgs.Empty);
    }

    #endregion

    #region Expand / collapse

    /// <summary>
    /// Expands or collapses a row or column value.
    /// </summary>
    public void SetExpanded(PivotNode node, bool expanded)
    {
        if (node.IsRoot || node.Children.Count == 0 || node.Expanded == expanded)
        {
            return;
        }

        bool rows = IsRowNode(node);
        var set = rows ? _collapsedRows : _collapsedCols;
        if (expanded)
        {
            set.Remove(node.Path);
        }
        else
        {
            set.Add(node.Path);
        }

        node.Expanded = expanded;
        _layoutDirty = true;
        ClampSelection();
        Invalidate();
    }

    private bool IsRowNode(PivotNode n)
    {
        var r = n;
        while (r.Parent != null)
        {
            r = r.Parent;
        }

        return r == Result.RowRoot;
    }

    /// <summary>
    /// Expands or collapses every value of a row / column field (and, collapsing, everything under it).
    /// </summary>
    public void SetFieldExpanded(PivotField field, bool expanded)
    {
        var res = Result;
        bool rows = field.Area == PivotArea.Row;
        var root = rows ? res.RowRoot : res.ColumnRoot;
        var set = rows ? _collapsedRows : _collapsedCols;
        foreach (var n in root.Descendants().Where(n => n.Field == field && n.Children.Count > 0))
        {
            n.Expanded = expanded;
            if (expanded)
            {
                set.Remove(n.Path);
            }
            else
            {
                set.Add(n.Path);
            }
        }

        _layoutDirty = true;
        ClampSelection();
        Invalidate();
    }

    public void ExpandAll()
    {
        _collapsedRows.Clear();
        _collapsedCols.Clear();
        MarkDirty();
    }

    public void CollapseAll()
    {
        var res = Result;
        foreach (var n in res.RowRoot.Descendants().Where(n => n.Children.Count > 0))
        {
            n.Expanded = false;
            _collapsedRows.Add(n.Path);
        }

        foreach (var n in res.ColumnRoot.Descendants().Where(n => n.Children.Count > 0))
        {
            n.Expanded = false;
            _collapsedCols.Add(n.Path);
        }

        _layoutDirty = true;
        ClampSelection();
        Invalidate();
    }

    #endregion

    #region Appearance properties

    private PivotRowLayout _rowLayout = PivotRowLayout.Tabular;

    private bool _rowTotals = true;
    private bool _colTotals = true;
    private bool _rowGrand = true;
    private bool _colGrand = true;
    private bool _filterArea = true;
    private bool _fieldHeaders = true;
    private bool _gridLines = true;
    private bool _allowDrag = true;
    private bool _allowExpand = true;
    private int _indent = 18;
    private int _cellPadding = 8;
    private int _minColumnWidth = 60;
    private Color _headerBack;
    private Color _totalBack;
    private Color _grandBack;
    private Color _chipBack;
    private Color _cellFore;
    private Color _gridColor;
    private Color _cellBack;
    private string _emptyText = "";

    private void Relayout()
    {
        _layoutDirty = true;
        Invalidate();
    }

    [Category("Layout"), DefaultValue(PivotRowLayout.Tabular), Description("Row headers in a column per field with Total rows (tabular), or one indented column with subtotals on parent rows (compact).")]
    public PivotRowLayout RowLayout
    {
        get => _rowLayout;
        set
        {
            _rowLayout = value;
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(true), Description("A Total row after each expanded row value (tabular layout).")]
    public bool ShowRowTotals
    {
        get => _rowTotals;
        set
        {
            _rowTotals = value;
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(true), Description("A Total column after each expanded column value.")]
    public bool ShowColumnTotals
    {
        get => _colTotals;
        set
        {
            _colTotals = value;
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(true), Description("The Grand Total row at the bottom.")]
    public bool ShowRowGrandTotals
    {
        get => _rowGrand;
        set
        {
            _rowGrand = value;
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(true), Description("The Grand Total column at the right.")]
    public bool ShowColumnGrandTotals
    {
        get => _colGrand;
        set
        {
            _colGrand = value;
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(true), Description("The strip of filter fields at the top.")]
    public bool ShowFilterArea
    {
        get => _filterArea;
        set
        {
            _filterArea = value;
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(true), Description("Field headers (chips) you can drag, sort and filter.")]
    public bool ShowFieldHeaders
    {
        get => _fieldHeaders;
        set
        {
            _fieldHeaders = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowGridLines
    {
        get => _gridLines;
        set
        {
            _gridLines = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Fields can be dragged between areas (and out, to hide them).")]
    public bool AllowDrag
    {
        get => _allowDrag;
        set
        {
            _allowDrag = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowExpand
    {
        get => _allowExpand;
        set
        {
            _allowExpand = value;
            Invalidate();
        }
    }

    [Category("Layout"), DefaultValue(18), Description("Indent per level in the compact layout (logical pixels).")]
    public int CompactIndent
    {
        get => _indent;
        set
        {
            _indent = Math.Max(0, value);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(8)]
    public int CellPadding
    {
        get => _cellPadding;
        set
        {
            _cellPadding = Math.Max(0, value);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(60)]
    public int MinColumnWidth
    {
        get => _minColumnWidth;
        set
        {
            _minColumnWidth = Math.Max(20, value);
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Text for cells with no rows.")]
    public string EmptyCellText
    {
        get => _emptyText;
        set
        {
            _emptyText = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Header background (empty = theme).")]
    public Color HeaderBackColor
    {
        get => _headerBack;
        set
        {
            _headerBack = value;
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Subtotal background (empty = theme).")]
    public Color TotalBackColor
    {
        get => _totalBack;
        set
        {
            _totalBack = value;
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Grand total background (empty = theme).")]
    public Color GrandTotalBackColor
    {
        get => _grandBack;
        set
        {
            _grandBack = value;
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Field header chip color (empty = theme).")]
    public Color FieldHeaderColor
    {
        get => _chipBack;
        set
        {
            _chipBack = value;
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Cell background (empty = theme).")]
    public Color CellBackColor
    {
        get => _cellBack;
        set
        {
            _cellBack = value;
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Cell text (empty = theme).")]
    public Color CellForeColor
    {
        get => _cellFore;
        set
        {
            _cellFore = value;
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Grid lines (empty = theme).")]
    public Color GridLineColor
    {
        get => _gridColor;
        set
        {
            _gridColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeHeaderBackColor() => !_headerBack.IsEmpty;
    private void ResetHeaderBackColor() => HeaderBackColor = Color.Empty;
    private bool ShouldSerializeTotalBackColor() => !_totalBack.IsEmpty;
    private void ResetTotalBackColor() => TotalBackColor = Color.Empty;
    private bool ShouldSerializeGrandTotalBackColor() => !_grandBack.IsEmpty;
    private void ResetGrandTotalBackColor() => GrandTotalBackColor = Color.Empty;
    private bool ShouldSerializeFieldHeaderColor() => !_chipBack.IsEmpty;
    private void ResetFieldHeaderColor() => FieldHeaderColor = Color.Empty;
    private bool ShouldSerializeCellBackColor() => !_cellBack.IsEmpty;
    private void ResetCellBackColor() => CellBackColor = Color.Empty;
    private bool ShouldSerializeCellForeColor() => !_cellFore.IsEmpty;
    private void ResetCellForeColor() => CellForeColor = Color.Empty;
    private bool ShouldSerializeGridLineColor() => !_gridColor.IsEmpty;
    private void ResetGridLineColor() => GridLineColor = Color.Empty;

    internal Color CellBack => _cellBack.IsEmpty ? Theme.Surface : _cellBack;
    internal Color HeaderBack => _headerBack.IsEmpty
        ? ColorUtil.Blend(Theme.Surface, Theme.Text, Theme.IsDark ? 0.06f : 0.04f)
        : _headerBack;
    internal Color TotalBack => _totalBack.IsEmpty ? ColorUtil.Blend(CellBack, Theme.Accent, Theme.IsDark ? 0.10f : 0.06f) : _totalBack;
    internal Color GrandBack => _grandBack.IsEmpty ? ColorUtil.Blend(CellBack, Theme.Accent, Theme.IsDark ? 0.18f : 0.12f) : _grandBack;
    internal Color ChipBack => _chipBack.IsEmpty ? ColorUtil.Blend(Theme.Surface, Theme.Text, Theme.IsDark ? 0.10f : 0.06f) : _chipBack;
    internal Color CellFore => _cellFore.IsEmpty ? Theme.Text : _cellFore;
    internal Color GridColor => _gridColor.IsEmpty ? ColorUtil.Blend(CellBack, Theme.Text, Theme.IsDark ? 0.14f : 0.12f) : _gridColor;

    #endregion

    #region Geometry

    // computed by EnsureLayout
    private List<PivotLine> _rowLines = [];

    private List<PivotLine> _colLines = [];
    private int[] _rowHeaderX = [0];      // left edge of each row header column (+ total width at the end)
    private int[] _colX = [0];            // left edge of each data column in content space (+ total width)
    private int _nd;                      // data fields shown (at least 1 column slot)
    private int _bands;                   // column header bands
    private int _rowH;
    private int _stripH;
    private int _filterTop;
    private int _fieldTop;
    private int _headerTop;
    private int _bodyTop;
    private readonly Dictionary<PivotField, (double Min, double Max)> _visualRange = [];
    private Font? _bold;

    internal int RowH => _rowH;
    private int BarW => S(12);
    private int RowHeaderW => _rowHeaderX[^1];
    private int ColumnCount => _colX.Length - 1;
    private int ContentW => _colX[^1];
    private int ContentH => _rowLines.Count * _rowH;

    /// <summary>
    /// The scrollable cell area.
    /// </summary>
    internal Rectangle BodyRect => Rectangle.FromLTRB(
        RowHeaderW,
        _bodyTop,
        Width - (_vbar.Visible ? BarW : 0),
        Height - (_hbar.Visible ? BarW : 0));

    [Browsable(false)]
    public IReadOnlyList<PivotLine> RowLines
    {
        get
        {
            EnsureLayout();
            return _rowLines;
        }
    }

    [Browsable(false)]
    public IReadOnlyList<PivotLine> ColumnLines
    {
        get
        {
            EnsureLayout();
            return _colLines;
        }
    }

    /// <summary>
    /// Data columns: one per column line and data field.
    /// </summary>
    [Browsable(false)]
    public int DataColumnCount
    {
        get
        {
            EnsureLayout();
            return ColumnCount;
        }
    }

    private Font BoldFont => _bold != null && _bold.Size == Font.Size && _bold.FontFamily.Name == Font.FontFamily.Name
        ? _bold
        : (_bold = new Font(Font, FontStyle.Bold));

    protected override void OnFontChanged(EventArgs e)
    {
        _bold?.Dispose();
        _bold = null;
        base.OnFontChanged(e);
        Relayout();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Relayout();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Relayout();
    }

    private void EnsureLayout()
    {
        EnsureResult();
        if (!_layoutDirty)
        {
            return;
        }

        _layoutDirty = false;
        var r = _result!;
        _rowH = Math.Max(S(26), Font.Height + S(10));
        _stripH = _rowH + S(10);
        _filterTop = 0;
        _fieldTop = _filterArea && _fieldHeaders ? _stripH : 0;
        _headerTop = _fieldTop + (_fieldHeaders ? _stripH : 0);
        _nd = Math.Max(1, r.DataFields.Count);
        _bands = r.ColumnFields.Count + (r.DataFields.Count > 1 || r.ColumnFields.Count == 0 ? 1 : 0);
        _bodyTop = _headerTop + _bands * _rowH;
        bool compact = _rowLayout == PivotRowLayout.Compact;
        _rowLines = PivotResult.Lines(r.RowRoot, compact, _rowTotals && !compact, _rowGrand);
        _colLines = PivotResult.Lines(r.ColumnRoot, false, _colTotals, _colGrand);

        // row header columns
        int pad = S(_cellPadding);
        int btn = S(16);
        using var g = CreateGraphics();
        int Measure(string s, Font f) => TextRenderer.MeasureText(
            g,
            s,
            f,
            Size.Empty,
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
        int Widest(IEnumerable<string> texts, Font f) => texts
            .Distinct()
            .OrderByDescending(t => t.Length)
            .Take(12)
            .Select(t => Measure(t, f))
            .DefaultIfEmpty(0)
            .Max();
        int chipExtra = S(44);
        if (compact)
        {
            int w = r.RowFields.Count == 0
                ? Measure("Grand Total", BoldFont)
                : r.RowRoot.Descendants().Select(n => Measure(n.Text, Font) + n.Level * S(_indent)).DefaultIfEmpty(0).Max();
            w = Math.Max(w, Measure("Grand Total", BoldFont));
            // the corner holds every row field's header side by side
            if (_fieldHeaders && r.RowFields.Count > 0)
            {
                w = Math.Max(w, r.RowFields.Sum(f => ChipWidth(f, PivotArea.Row) + S(4)) + S(8) - btn - 2 * pad);
            }

            _rowHeaderX = [0, Math.Clamp(w + btn + 2 * pad, S(110), Math.Max(S(110), Width / 2))];
        }
        else
        {
            int n = Math.Max(1, r.RowFields.Count);
            _rowHeaderX = new int[n + 1];
            for (int k = 0; k < n; k++)
            {
                int w;
                if (r.RowFields.Count == 0)
                {
                    w = Measure("Grand Total", BoldFont);
                }
                else
                {
                    var nodes = r.RowRoot.Descendants().Where(x => x.Level == k).ToList();
                    w = Widest(nodes.Select(x => x.Text), Font) + (nodes.Any(x => x.Children.Count > 0) ? btn : 0);
                    if (k == n - 1)
                    {
                        w = Math.Max(w, Measure("Grand Total", BoldFont));
                    }

                    if (_fieldHeaders)
                    {
                        w = Math.Max(w, Measure(r.RowFields[k].DisplayCaption, Font) + chipExtra);
                    }
                }

                _rowHeaderX[k + 1] = _rowHeaderX[k] + Math.Clamp(w + 2 * pad, S(70), Math.Max(S(70), Width / 3));
            }
        }

        // data column widths: one width per data field (from its widest value), widened where a header needs it
        var fieldW = new int[_nd];
        for (int d = 0; d < _nd; d++)
        {
            int w = r.DataFields.Count > 0 ? Measure(r.DataFields[d].DataCaption, BoldFont) : Measure("Grand Total", BoldFont);
            if (r.DataFields.Count > 0)
            {
                var f = r.DataFields[d];
                double lo = 0;
                double hi = 0;
                foreach (var rl in _rowLines)
                {
                    foreach (var cl in _colLines)
                    {
                        if (r.Shown(rl.Node, cl.Node, d) is double v)
                        {
                            if (v < lo)
                            {
                                lo = v;
                            }

                            if (v > hi)
                            {
                                hi = v;
                            }
                        }
                    }
                }

                w = Math.Max(w, Math.Max(Measure(f.FormatData(hi), BoldFont), Measure(f.FormatData(lo), BoldFont)));
            }

            fieldW[d] = Math.Max(S(_minColumnWidth), w + 2 * pad);
        }

        var widths = new List<int>();
        foreach (var cl in _colLines)
        {
            string label = cl.IsGrandTotal ? "Grand Total" : cl.IsTotal ? cl.Node.Text + " Total" : cl.Node.Text;
            int need = Measure(label, cl.IsTotal ? BoldFont : Font) + 2 * pad + (cl.Node.Children.Count > 0 ? btn : 0);
            int have = fieldW.Sum();
            for (int d = 0; d < _nd; d++)
            {
                widths.Add(have >= need ? fieldW[d] : fieldW[d] + (int)Math.Ceiling((need - have) / (double)_nd));
            }
        }

        _colX = new int[widths.Count + 1];
        for (int i = 0; i < widths.Count; i++)
        {
            _colX[i + 1] = _colX[i] + widths[i];
        }

        // value ranges for data bars / color scales (leaf cells only)
        _visualRange.Clear();
        for (int d = 0; d < r.DataFields.Count; d++)
        {
            var f = r.DataFields[d];
            if (f.Visualization == PivotVisualization.None)
            {
                continue;
            }

            double lo = double.MaxValue;
            double hi = double.MinValue;
            foreach (var rl in _rowLines)
            {
                if (!IsTotalRow(rl))
                {
                    foreach (var cl in _colLines)
                    {
                        if (!cl.IsTotal && r.Shown(rl.Node, cl.Node, d) is double v)
                        {
                            lo = Math.Min(lo, v);
                            hi = Math.Max(hi, v);
                        }
                    }
                }
            }

            if (lo <= hi)
            {
                _visualRange[f] = (lo, hi);
            }
        }

        UpdateScrollBars();
    }

    /// <summary>
    /// Total rows, the grand total, and (compact) parent rows that show a subtotal.
    /// </summary>
    private bool IsTotalRow(PivotLine l) => l.IsTotal
        || _rowLayout == PivotRowLayout.Compact && l.Node.Children.Count > 0 && l.Node.Expanded;

    private void UpdateScrollBars()
    {
        int availW = Width - RowHeaderW;
        int availH = Height - _bodyTop;
        bool needV = ContentH > availH;
        bool needH = ContentW > availW;
        if (needV)
        {
            needH = ContentW > availW - BarW;
        }

        if (needH)
        {
            needV = ContentH > availH - BarW;
        }

        int vh = availH - (needH ? BarW : 0);
        int vw = availW - (needV ? BarW : 0);
        _vbar.Visible = needV;
        _hbar.Visible = needH;
        if (needV)
        {
            _vbar.SetBounds(Width - BarW, _bodyTop, BarW, Math.Max(0, vh));
            _vbar.Maximum = ContentH;
            _vbar.LargeChange = Math.Max(1, vh);
            _vbar.SmallChange = _rowH;
        }

        if (needH)
        {
            _hbar.SetBounds(RowHeaderW, Height - BarW, Math.Max(0, vw), BarW);
            _hbar.Maximum = ContentW;
            _hbar.LargeChange = Math.Max(1, vw);
            _hbar.SmallChange = S(60);
        }

        _scrollY = needV ? Math.Clamp(_scrollY, 0, Math.Max(0, ContentH - vh)) : 0;
        _scrollX = needH ? Math.Clamp(_scrollX, 0, Math.Max(0, ContentW - vw)) : 0;
        if (needV)
        {
            _vbar.Value = _scrollY;
        }

        if (needH)
        {
            _hbar.Value = _scrollX;
        }
    }

    private int DataX(int col) => RowHeaderW + _colX[col] - _scrollX;
    private int LineY(int row) => _bodyTop + row * _rowH - _scrollY;
    private int ColWidth(int col) => _colX[col + 1] - _colX[col];

    /// <summary>
    /// The data column under an x (−1 if none).
    /// </summary>
    private int ColAt(int x)
    {
        int cx = x - RowHeaderW + _scrollX;
        if (cx < 0 || cx >= ContentW)
        {
            return -1;
        }

        int i = Array.BinarySearch(_colX, cx);
        return i >= 0 ? Math.Min(i, ColumnCount - 1) : ~i - 1;
    }

    private int RowAt(int y)
    {
        int i = (y - _bodyTop + _scrollY) / Math.Max(1, _rowH);
        return y < _bodyTop || i >= _rowLines.Count ? -1 : i;
    }

    /// <summary>
    /// The cell at a data row / column index.
    /// </summary>
    public PivotCellInfo GetCellInfo(int row, int column)
    {
        EnsureLayout();
        return new PivotCellInfo(_result!, _rowLines[row], _colLines[column / _nd], _result!.DataFields.Count == 0 ? -1 : column % _nd);
    }

    /// <summary>
    /// The value of a cell by its row and column values (outermost first); empty arrays mean grand totals.
    /// </summary>
    public double? GetCellValue(object?[] rowValues, object?[] columnValues, PivotField? dataField = null)
    {
        var r = Result;
        PivotNode? Walk(PivotNode root, object?[] values)
        {
            var n = root;
            foreach (var v in values)
            {
                n = n._all.FirstOrDefault(c => Equals(c.Value, v) || c.Text == Convert.ToString(v));
                if (n == null)
                {
                    return null;
                }
            }

            return n;
        }

        int d = dataField == null ? 0 : r.DataFields.ToList().IndexOf(dataField);
        return Walk(r.RowRoot, rowValues) is { } rn && Walk(r.ColumnRoot, columnValues) is { } cn ? r.GetValue(rn, cn, d) : null;
    }

    public Rectangle GetCellBounds(int row, int column)
    {
        EnsureLayout();
        return new Rectangle(DataX(column), LineY(row), ColWidth(column), _rowH);
    }

    #endregion

    #region Painting

    private readonly List<(Rectangle Bounds, PivotNode Node)> _expanders = [];

    protected override void PaintControl(PaintEventArgs e)
    {
        EnsureLayout();
        var g = e.Graphics;
        var t = Theme;
        _expanders.Clear();
        _chips.Clear();
        using (var b = new SolidBrush(CellBack))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        PaintFieldAreas(g, t);
        var body = BodyRect;
        var r = _result!;
        // corner over the row headers
        var corner = Rectangle.FromLTRB(0, _headerTop, RowHeaderW, _bodyTop);
        using (var hb = new SolidBrush(HeaderBack))
        {
            g.FillRectangle(hb, corner);
        }

        PaintRowFieldChips(g, t, corner);
        // column headers
        var colHead = Rectangle.FromLTRB(RowHeaderW, _headerTop, body.Right, _bodyTop);
        g.SetClip(colHead);
        PaintColumnHeaders(g, t, colHead);
        // row headers
        var rowHead = Rectangle.FromLTRB(0, _bodyTop, RowHeaderW, body.Bottom);
        g.SetClip(rowHead);
        PaintRowHeaders(g, t, rowHead);
        // cells
        g.SetClip(body);
        PaintCells(g, t, body);
        g.ResetClip();
        // frame lines between areas
        using (var p = new Pen(ColorUtil.Blend(CellBack, t.Text, 0.28f)))
        {
            g.DrawLine(p, RowHeaderW - 1, _headerTop, RowHeaderW - 1, body.Bottom);
            g.DrawLine(p, 0, _bodyTop - 1, body.Right, _bodyTop - 1);
        }

        if (_vbar.Visible && _hbar.Visible)
        {
            using (var cb = new SolidBrush(t.Surface))
            {
                g.FillRectangle(cb, Width - BarW, Height - BarW, BarW, BarW);
            }
        }

        PaintDropMarker(g, t);
    }

    private void FillCell(Graphics g, Rectangle rc, Color back)
    {
        using (var b = new SolidBrush(back))
        {
            g.FillRectangle(b, rc);
        }

        if (_gridLines)
        {
            using (var p = new Pen(GridColor))
            {
                g.DrawLine(p, rc.Right - 1, rc.Top, rc.Right - 1, rc.Bottom - 1);
                g.DrawLine(p, rc.Left, rc.Bottom - 1, rc.Right - 1, rc.Bottom - 1);
            }
        }
    }

    private void DrawText(Graphics g, string text, Font f, Rectangle rc, Color c, TextFormatFlags align) =>
        TextRenderer.DrawText(
            g,
            text,
            f,
            rc,
            c,
            align
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.PreserveGraphicsClipping
                | TextFormatFlags.NoPadding);

    private Rectangle Expander(Graphics g, XTheme t, PivotNode node, int x, int midY)
    {
        int s = S(12);
        var b = new Rectangle(x, midY - s / 2, s, s);
        Painter.DrawShape(g, ColorUtil.Blend(HeaderBack, t.Text, 0.5f), 1f, b, S(2), CornerShape);
        using var p = new Pen(t.Text, Math.Max(1f, S(1)));
        int cx = b.Left + s / 2;
        int cy = b.Top + s / 2;
        int a = s / 2 - S(3);
        g.DrawLine(p, cx - a, cy, cx + a, cy);
        if (!node.Expanded)
        {
            g.DrawLine(p, cx, cy - a, cx, cy + a);
        }

        if (_allowExpand)
        {
            _expanders.Add((Rectangle.Inflate(b, S(3), S(3)), node));
        }

        return b;
    }

    /// <summary>
    /// A header cell: background, optional expand button, text.
    /// </summary>
    private void HeaderCell(
        Graphics g,
        XTheme t,
        Rectangle rc,
        PivotNode? node,
        string text,
        bool total,
        bool grand,
        TextFormatFlags align = TextFormatFlags.Left,
        int indent = 0)
    {
        FillCell(g, rc, grand ? GrandBack : total ? TotalBack : HeaderBack);
        int pad = S(_cellPadding);
        int x = rc.Left + pad + indent;
        if (node != null && !total && node.Children.Count > 0)
        {
            Expander(g, t, node, x, rc.Top + Math.Min(rc.Height, _rowH) / 2);
            x += S(18);
        }

        var tr = Rectangle.FromLTRB(
            x,
            rc.Top,
            rc.Right - pad,
            rc.Top + (align == TextFormatFlags.Left && rc.Height > _rowH ? _rowH : rc.Height));
        DrawText(g, text, total || grand ? BoldFont : Font, tr, t.Text, align);
    }

    private void PaintColumnHeaders(Graphics g, XTheme t, Rectangle area)
    {
        var r = _result!;
        int nf = r.ColumnFields.Count;
        int first = Math.Max(0, ColAt(area.Left) / _nd);
        int last = ColAt(area.Right - 1) is var lc && lc >= 0 ? lc / _nd : _colLines.Count - 1;
        // a line's x-range covers all of its data sub-columns
        int LX(int j) => DataX(j * _nd);
        int LR(int j) => DataX((j + 1) * _nd);
        for (int k = 0; k < nf; k++)
        {
            int y = _headerTop + k * _rowH;
            int j = first;
            while (j <= last)
            {
                var line = _colLines[j];
                int m = line.IsGrandTotal ? 0 : line.Node.Level;
                if (k > m)
                {
                    j++;
                    continue;
                } // covered by a taller cell started higher up

                if (k < m)
                {
                    // an ancestor value: spans every following line under the same ancestor
                    var anc = Ancestor(line.Node, k);
                    int j2 = j;
                    while (j2 + 1 < _colLines.Count
                        && !_colLines[j2 + 1].IsGrandTotal
                        && _colLines[j2 + 1].Node.Level >= k
                        && Ancestor(_colLines[j2 + 1].Node, k) == anc
                        && !(_colLines[j2 + 1].IsTotal && _colLines[j2 + 1].Node == anc))
                    {
                        j2++;
                    }

                    // start the span at its true beginning even if scrolled
                    int j0 = j;
                    while (j0 - 1 >= 0
                        && !_colLines[j0 - 1].IsGrandTotal
                        && _colLines[j0 - 1].Node.Level >= k
                        && Ancestor(_colLines[j0 - 1].Node, k) == anc
                        && !(_colLines[j0 - 1].IsTotal && _colLines[j0 - 1].Node == anc))
                    {
                        j0--;
                    }

                    var rc = Rectangle.FromLTRB(LX(j0), y, LR(j2), y + _rowH);
                    HeaderCell(g, t, rc, anc, anc.Text, false, false);
                    j = j2 + 1;
                    continue;
                }

                // k == m: the line's own cell, down to the last field band
                var cell = Rectangle.FromLTRB(LX(j), y, LR(j), _headerTop + nf * _rowH);
                if (line.IsGrandTotal)
                {
                    HeaderCell(g, t, cell, null, "Grand Total", true, true);
                }
                else if (line.IsTotal)
                {
                    HeaderCell(g, t, cell, null, line.Node.Text + " Total", true, false);
                }
                else
                {
                    HeaderCell(g, t, cell, line.Node, line.Node.Text, false, false);
                }

                j++;
            }
        }

        // data band (data field captions, or the only band when there are no column fields)
        if (_bands > nf)
        {
            int y = _headerTop + nf * _rowH;
            int c0 = Math.Max(0, ColAt(area.Left));
            int c1 = ColAt(area.Right - 1) is var cc && cc >= 0 ? cc : ColumnCount - 1;
            for (int c = c0; c <= c1; c++)
            {
                var line = _colLines[c / _nd];
                var rc = new Rectangle(DataX(c), y, ColWidth(c), _rowH);
                string text = r.DataFields.Count > 0 ? r.DataFields[c % _nd].DataCaption : nf == 0 ? "Grand Total" : "";
                if (nf == 0 && r.DataFields.Count <= 1)
                {
                    text = r.DataFields.Count == 1 ? r.DataFields[0].DataCaption : "Grand Total";
                }

                HeaderCell(g, t, rc, null, text, line.IsTotal, line.IsGrandTotal && nf > 0, TextFormatFlags.Right);
            }
        }
    }

    private static PivotNode Ancestor(PivotNode n, int level)
    {
        while (n.Level > level)
        {
            n = n.Parent!;
        }

        return n;
    }

    private void PaintRowHeaders(Graphics g, XTheme t, Rectangle area)
    {
        if (_rowLines.Count == 0)
        {
            return;
        }

        var r = _result!;
        int first = Math.Max(0, RowAt(area.Top));
        int last = RowAt(area.Bottom - 1) is var lr && lr >= 0 ? lr : _rowLines.Count - 1;
        if (_rowLayout == PivotRowLayout.Compact)
        {
            for (int i = first; i <= last; i++)
            {
                var line = _rowLines[i];
                var rc = new Rectangle(0, LineY(i), RowHeaderW, _rowH);
                if (line.IsGrandTotal)
                {
                    HeaderCell(g, t, rc, null, "Grand Total", true, true);
                }
                else
                {
                    HeaderCell(
                        g,
                        t,
                        rc,
                        line.Node,
                        line.Node.Text,
                        false,
                        false,
                        TextFormatFlags.Left,
                        line.Node.Level * S(_indent) + (line.Node.Children.Count > 0 ? 0 : S(18)));
                }
            }

            return;
        }

        int nf = Math.Max(1, r.RowFields.Count);
        for (int k = 0; k < nf; k++)
        {
            int x0 = _rowHeaderX[k];
            int i = first;
            while (i <= last)
            {
                var line = _rowLines[i];
                int m = line.IsGrandTotal ? 0 : Math.Max(0, line.Node.Level);
                if (k > m)
                {
                    i++;
                    continue;
                }

                if (k < m)
                {
                    var anc = Ancestor(line.Node, k);
                    bool Same(int x) => x >= 0
                        && x < _rowLines.Count
                        && !_rowLines[x].IsGrandTotal
                        && _rowLines[x].Node.Level >= k
                        && Ancestor(_rowLines[x].Node, k) == anc
                        && !(_rowLines[x].IsTotal && _rowLines[x].Node == anc);
                    int i2 = i;
                    while (Same(i2 + 1))
                    {
                        i2++;
                    }

                    int i0 = i;
                    while (Same(i0 - 1))
                    {
                        i0--;
                    }

                    var rc = Rectangle.FromLTRB(x0, LineY(i0), _rowHeaderX[k + 1], LineY(i2) + _rowH);
                    // keep the label in view while its span scrolls
                    var vis = Rectangle.Intersect(rc, area);
                    FillCell(g, rc, HeaderBack);
                    HeaderCell(
                        g,
                        t,
                        new Rectangle(rc.Left, Math.Max(rc.Top, Math.Min(vis.Top, rc.Bottom - _rowH)), rc.Width, _rowH),
                        anc,
                        anc.Text,
                        false,
                        false);
                    if (_gridLines)
                    {
                        using (var p = new Pen(GridColor))
                        {
                            g.DrawLine(p, rc.Left, rc.Bottom - 1, rc.Right - 1, rc.Bottom - 1);
                        }
                    }

                    i = i2 + 1;
                    continue;
                }

                var cell = Rectangle.FromLTRB(x0, LineY(i), RowHeaderW, LineY(i) + _rowH);
                if (line.IsGrandTotal)
                {
                    HeaderCell(g, t, cell, null, "Grand Total", true, true);
                }
                else if (line.IsTotal)
                {
                    HeaderCell(g, t, cell, null, line.Node.Text + " Total", true, false);
                }
                else
                {
                    HeaderCell(g, t, cell, line.Node, line.Node.Text, false, false);
                }

                i++;
            }
        }
    }

    private void PaintCells(Graphics g, XTheme t, Rectangle body)
    {
        if (_rowLines.Count == 0 || ColumnCount == 0)
        {
            return;
        }

        var r = _result!;
        int r0 = Math.Max(0, RowAt(body.Top));
        int r1 = RowAt(body.Bottom - 1) is var lr && lr >= 0 ? lr : _rowLines.Count - 1;
        int c0 = Math.Max(0, ColAt(body.Left));
        int c1 = ColAt(body.Right - 1) is var lc && lc >= 0 ? lc : ColumnCount - 1;
        var sel = SelectionRect;
        int pad = S(_cellPadding);
        for (int i = r0; i <= r1; i++)
        {
            var rl = _rowLines[i];
            bool rowTotal = IsTotalRow(rl);
            for (int c = c0; c <= c1; c++)
            {
                var cl = _colLines[c / _nd];
                int d = r.DataFields.Count == 0 ? -1 : c % _nd;
                var rc = new Rectangle(DataX(c), LineY(i), ColWidth(c), _rowH);
                bool grand = rl.IsGrandTotal || cl.IsGrandTotal;
                bool total = rowTotal || cl.IsTotal;
                var back = grand ? GrandBack : total ? TotalBack : CellBack;
                var info = new PivotCellInfo(r, rl, cl, d);
                string text = info.DataField == null ? "" : info.ShownValue == null ? _emptyText : info.Text;
                Color fore = CellFore;
                bool bold = total || grand;
                if (CellFormatting != null)
                {
                    var a = new PivotCellFormattingEventArgs(info, text);
                    CellFormatting(this, a);
                    text = a.Text;
                    if (!a.BackColor.IsEmpty)
                    {
                        back = a.BackColor;
                    }

                    if (!a.ForeColor.IsEmpty)
                    {
                        fore = a.ForeColor;
                    }

                    if (a.Bold is bool bb)
                    {
                        bold = bb;
                    }
                }

                bool selected = sel.Contains(c, i);
                FillCell(g, rc, back);
                // data bars / color scales on leaf cells
                if (info.DataField is { Visualization: not PivotVisualization.None } vf
                    && !total
                    && !grand
                    && info.ShownValue is double v
                    && _visualRange.TryGetValue(vf, out var range))
                {
                    double frac = range.Max <= range.Min ? 1 : (v - Math.Min(0, range.Min)) / (range.Max - Math.Min(0, range.Min));
                    if (vf.Visualization == PivotVisualization.DataBar)
                    {
                        var br = new Rectangle(
                            rc.Left + S(3),
                            rc.Top + S(4),
                            (int)((rc.Width - S(7)) * Math.Clamp(frac, 0, 1)),
                            rc.Height - S(9));
                        if (br.Width > 1)
                        {
                            using var bb = new SolidBrush(ColorUtil.WithAlpha(t.Accent, t.IsDark ? 110 : 80));
                            g.FillRectangle(bb, br);
                        }
                    }
                    else
                    {
                        // one hue, light to dark (sequential): the accent blended into the cell color
                        double s2 = range.Max <= range.Min ? 1 : (v - range.Min) / (range.Max - range.Min);
                        var c2 = ColorUtil.Blend(CellBack, t.Accent, (float)(0.08 + 0.62 * Math.Clamp(s2, 0, 1)));
                        using (var sb = new SolidBrush(c2))
                        {
                            g.FillRectangle(sb, rc.Left, rc.Top, rc.Width - (_gridLines ? 1 : 0), rc.Height - (_gridLines ? 1 : 0));
                        }

                        // text follows the cell's own lightness (perceived luma), not the theme
                        fore = c2.R * 0.299 + c2.G * 0.587 + c2.B * 0.114 > 150 ? Color.FromArgb(0x1F, 0x1F, 0x1F) : Color.White;
                    }
                }

                if (selected)
                {
                    using (var sbr = new SolidBrush(ColorUtil.WithAlpha(t.Accent, 46)))
                    {
                        g.FillRectangle(sbr, rc.Left, rc.Top, rc.Width - 1, rc.Height - 1);
                    }
                }

                DrawText(
                    g,
                    text,
                    bold ? BoldFont : Font,
                    Rectangle.FromLTRB(rc.Left + pad, rc.Top, rc.Right - pad, rc.Bottom),
                    fore,
                    TextFormatFlags.Right);
            }
        }

        // focus outline around the selection
        if (_selAnchor.Row >= 0 && ColumnCount > 0)
        {
            var s = sel;
            var a = Rectangle.FromLTRB(DataX(s.Left), LineY(s.Top), DataX(s.Right) + ColWidth(s.Right), LineY(s.Bottom) + _rowH);
            using var p = new Pen(t.Accent, Math.Max(1f, S(2)));
            g.DrawRectangle(p, a.Left, a.Top, a.Width - 1, a.Height - 1);
        }
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _bold?.Dispose();
            if (_list is IBindingList bl)
            {
                bl.ListChanged -= OnListChanged;
            }
        }

        base.Dispose(disposing);
    }
}
