using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using XUI.Controls;

namespace XUI.Grid;

/// <summary>
/// High-performance themed data grid: binds to any list / DataTable / BindingSource (or virtual mode),
/// multi-column sort, filter row, search panel, drag-to-group with group summaries, footer summaries,
/// frozen columns, column resize/reorder/best-fit, in-place editors (text, number, check, date, combo),
/// progress / image / button / color cells, multi-select, copy and CSV export.
/// Only visible rows are painted, so it scales to millions of rows.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XGridDesigner, XUI")]
[Docking(DockingBehavior.Ask)]
[DefaultEvent(nameof(FocusedRowChanged)), DefaultProperty(nameof(DataSource))]
[ComplexBindingProperties(nameof(DataSource), nameof(DataMember))]
[Description("Data grid with sorting, filtering, grouping, summaries, search and in-place editing.")]
public partial class XGrid : XControl
{
    private object? _dataSource;
    private string _dataMember = "";
    private IList? _list;
    private PropertyDescriptorCollection _props = PropertyDescriptorCollection.Empty;
    private bool _autoGenerate = true;
    private bool _virtual;
    private int _virtualRowCount;
    private int _updateDepth;
    private bool _pendingRebuild;
    private bool _pendingColumns;

    private readonly XGridColumnCollection _columns;

    public XGrid()
    {
        _columns = new XGridColumnCollection(this);
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
        InitView();
    }

    protected override Size DefaultSize => new(600, 360);

    #region Events

    public event EventHandler? DataSourceChanged;

    public event EventHandler? FocusedRowChanged;
    public event EventHandler? SelectionChanged;
    public event EventHandler<GridCellEventArgs>? CellClick;
    public event EventHandler<GridCellEventArgs>? CellDoubleClick;
    public event EventHandler<GridCellEventArgs>? CellButtonClick;

    /// <summary>
    /// Supplies values in virtual mode and for unbound columns.
    /// </summary>
    public event EventHandler<GridCellValueEventArgs>? CellValueNeeded;

    /// <summary>
    /// Receives edited values in virtual mode and for unbound columns.
    /// </summary>
    public event EventHandler<GridCellValueEventArgs>? CellValuePushed;

    public event EventHandler<GridCellFormattingEventArgs>? CellFormatting;
    public event EventHandler<GridCellValidatingEventArgs>? CellValidating;
    public event EventHandler<GridCellEventArgs>? CellValueChanged;
    public event EventHandler<GridRowFilterEventArgs>? CustomRowFilter;
    public event EventHandler<GridRowsDeletingEventArgs>? RowsDeleting;

    /// <summary>
    /// Raised after sorting, filtering or grouping changes the visible rows.
    /// </summary>
    public event EventHandler? ViewChanged;

    #endregion

    #region Data properties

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

    [Category("Data"), DefaultValue(true), Description("Create columns from the data source's properties when no columns are defined.")]
    public bool AutoGenerateColumns
    {
        get => _autoGenerate;
        set
        {
            _autoGenerate = value;
            Bind();
        }
    }

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), MergableProperty(false)]
    public XGridColumnCollection Columns => _columns;

    [Category("Data"), DefaultValue(false), Description("No data source: RowCount rows, values from CellValueNeeded. Sorting/filtering/grouping are off.")]
    public bool VirtualMode
    {
        get => _virtual;
        set
        {
            _virtual = value;
            Bind();
        }
    }

    [Category("Data"), DefaultValue(0), Description("Row count in virtual mode.")]
    public int RowCount
    {
        get => _virtual ? _virtualRowCount : _list?.Count ?? 0;
        set
        {
            _virtualRowCount = Math.Max(0, value);
            if (_virtual)
            {
                RebuildView();
            }
        }
    }

    /// <summary>
    /// The bound list (DataView for DataTables).
    /// </summary>
    [Browsable(false)]
    public IList? List => _list;

    #endregion

    #region Binding

    internal void BeginUpdateInternal() => _updateDepth++;

    internal void EndUpdateInternal()
    {
        if (--_updateDepth > 0)
        {
            return;
        }

        if (_pendingColumns)
        {
            _pendingColumns = false;
            ResolveColumns();
        }

        if (_pendingRebuild)
        {
            _pendingRebuild = false;
            RebuildView();
        }
    }

    /// <summary>
    /// Suspends view rebuilding while you change many settings.
    /// </summary>
    public void BeginUpdate() => BeginUpdateInternal();

    public void EndUpdate() => EndUpdateInternal();

    private void Unhook()
    {
        if (_list is IBindingList bl)
        {
            bl.ListChanged -= OnListChanged;
        }

        if (_list is INotifyCollectionChanged ncc)
        {
            ncc.CollectionChanged -= OnCollectionChanged;
        }
    }

    private void Bind()
    {
        Unhook();
        _list = null;
        _expandedDetails.Clear();
        _props = PropertyDescriptorCollection.Empty;
        if (!_virtual && _dataSource != null)
        {
            object? listObj = ListBindingHelper.GetList(_dataSource, _dataMember);
            _list = listObj switch
            {
                IList l => l,
                IEnumerable e => e.Cast<object>().ToList(),
                _ => null,
            };
            if (_list != null)
            {
                _props = ListBindingHelper.GetListItemProperties(_list);
                if (_props.Count == 0 && _list.Count > 0 && _list[0] is { } first)
                {
                    _props = TypeDescriptor.GetProperties(first);
                }
            }

            if (_list is IBindingList bl)
            {
                bl.ListChanged += OnListChanged;
            }
            else if (_list is INotifyCollectionChanged ncc)
            {
                ncc.CollectionChanged += OnCollectionChanged;
            }
        }

        ResolveColumns();
        DataSourceChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ResolveColumns()
    {
        if (_updateDepth > 0)
        {
            _pendingColumns = true;
            return;
        }

        bool onlyAuto = _columns.All(c => c._auto);
        if (_autoGenerate && onlyAuto && !DesignMode)
        {
            BeginUpdateInternal();
            foreach (var c in _columns.ToList())
            {
                _columns.Remove(c);
            }

            foreach (PropertyDescriptor p in _props)
            {
                if (!p.IsBrowsable)
                {
                    continue;
                }

                var t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
                if (t != typeof(string) && typeof(IEnumerable).IsAssignableFrom(t) && t != typeof(byte[]))
                {
                    continue;
                }

                var col = new XGridColumn(p.Name, p.DisplayName != p.Name ? p.DisplayName : null) { _auto = true };
                col.ReadOnly = p.IsReadOnly;
                _columns.Add(col);
            }

            _pendingColumns = false;
            _updateDepth--;
        }

        foreach (var c in _columns)
        {
            c._prop = c.FieldName.Length > 0 ? _props.Find(c.FieldName, true) : null;
        }

        ResolveDetailProperty();
        if (_autoGenerate && onlyAuto && !DesignMode)
        {
            BestFitColumns(sampleOnly: true);
        }

        RebuildView();
    }

    private void OnListChanged(object? sender, ListChangedEventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnListChanged(sender, e));
            return;
        }

        switch (e.ListChangedType)
        {
            case ListChangedType.PropertyDescriptorAdded
                or ListChangedType.PropertyDescriptorDeleted
                or ListChangedType.PropertyDescriptorChanged:
                Bind();
                break;
            case ListChangedType.ItemChanged when !NeedsRebuildFor(e.PropertyDescriptor):
                _summaryDirty = true;
                InvalidateRuleStats();
                Invalidate();
                break;
            default:
                RebuildView();
                break;
        }
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnCollectionChanged(sender, e));
            return;
        }

        RebuildView();
    }

    private bool NeedsRebuildFor(PropertyDescriptor? pd)
    {
        if (pd == null)
        {
            return true;
        }

        return _columns.Any(c => c.FieldName == pd.Name && (c.SortOrder != GridSortOrder.None || c.GroupIndex >= 0 || c.IsFiltered))
            || _search.Length > 0;
    }

    internal void OnColumnsChanged(bool structural)
    {
        if (_updateDepth > 0)
        {
            if (structural)
            {
                _pendingColumns = true;
            }
            else
            {
                _pendingRebuild = true;
            }

            return;
        }

        if (structural)
        {
            foreach (var c in _columns)
            {
                c._prop = c.FieldName.Length > 0 ? _props.Find(c.FieldName, true) : null;
            }
        }

        if (structural)
        {
            RebuildView();
        }
        else
        {
            LayoutRegions();
            UpdateScrollBars();
            Invalidate();
        } // regions too: hiding a banded column can change the band rows
    }

    internal void OnViewSettingsChanged()
    {
        if (_updateDepth > 0)
        {
            _pendingRebuild = true;
            return;
        }

        RebuildView();
    }

    internal void OnSummaryChanged()
    {
        _summaryDirty = true;
        LayoutRegions();
        Invalidate();
    }

    internal int NextSortIndex() => _columns
        .Where(c => c.SortOrder != GridSortOrder.None)
        .Select(c => c.SortIndex)
        .DefaultIfEmpty(-1)
        .Max() + 1;

    /// <summary>
    /// Re-reads the data source and rebuilds the view.
    /// </summary>
    public void RefreshData() => RebuildView();

    #endregion

    #region Values

    /// <summary>
    /// The data item at a data-source index (null in virtual mode).
    /// </summary>
    public object? GetRow(int rowIndex) => _list != null && rowIndex >= 0 && rowIndex < _list.Count ? _list[rowIndex] : null;

    public object? GetCellValue(int rowIndex, XGridColumn column)
    {
        if (!column.IsBound || _virtual)
        {
            if (CellValueNeeded == null)
            {
                return null;
            }

            var e = new GridCellValueEventArgs(rowIndex, GetRow(rowIndex), column);
            CellValueNeeded(this, e);
            return e.Value;
        }

        var row = GetRow(rowIndex);
        if (row == null)
        {
            return null;
        }

        try
        {
            return column.FastGet(row);
        }
        catch (Exception ex) when (ex is ArgumentException
            or InvalidCastException
            or IndexOutOfRangeException
            or System.Data.DeletedRowInaccessibleException
            or System.Data.RowNotInTableException)
        {
            return null;
        }
    }

    public object? GetCellValue(int rowIndex, string fieldName) => _columns[fieldName] is { } c ? GetCellValue(rowIndex, c) : null;

    public string GetCellText(int rowIndex, XGridColumn column) => column.FormatValue(GetCellValue(rowIndex, column));

    /// <summary>
    /// Writes a value back to the data source (or raises CellValuePushed).
    /// </summary>
    public void SetCellValue(int rowIndex, XGridColumn column, object? value)
    {
        var row = GetRow(rowIndex);
        if (!column.IsBound || _virtual)
        {
            CellValuePushed?.Invoke(this, new GridCellValueEventArgs(rowIndex, row, column) { Value = value });
        }
        else if (row != null)
        {
            var editable = row as IEditableObject;
            editable?.BeginEdit();
            column._prop!.SetValue(
                row,
                value ?? (column.DataType is { IsValueType: false } || Nullable.GetUnderlyingType(column.DataType!) != null
                    ? null
                    : DBNull.Value));
            editable?.EndEdit();
        }

        _summaryDirty = true;
        CellValueChanged?.Invoke(this, new GridCellEventArgs(rowIndex, row, column));
        if (_list is not IBindingList { SupportsChangeNotification: true } || !column.IsBound)
        {
            if (column.SortOrder != GridSortOrder.None || column.GroupIndex >= 0 || column.IsFiltered)
            {
                RebuildView();
            }
            else
            {
                Invalidate();
            }
        }
    }

    internal static int CompareValues(object? a, object? b)
    {
        if (a == DBNull.Value)
        {
            a = null;
        }

        if (b == DBNull.Value)
        {
            b = null;
        }

        if (a == null)
        {
            return b == null ? 0 : -1;
        }

        if (b == null)
        {
            return 1;
        }

        if (a is string sa && b is string sb)
        {
            return string.Compare(sa, sb, StringComparison.CurrentCultureIgnoreCase);
        }

        if (a.GetType() == b.GetType() && a is IComparable ca)
        {
            return ca.CompareTo(b);
        }

        if (a is IConvertible && b is IConvertible && XGridColumn.IsNumeric(a.GetType()) && XGridColumn.IsNumeric(b.GetType()))
        {
            return Convert.ToDouble(a, CultureInfo.InvariantCulture).CompareTo(Convert.ToDouble(b, CultureInfo.InvariantCulture));
        }

        return string.Compare(a.ToString(), b.ToString(), StringComparison.CurrentCultureIgnoreCase);
    }

    #endregion
    #region View model (filter -> sort -> group -> flatten)

    private void AddDataRow(int i)
    {
        _view.Add(new ViewRow(i, null));
        if (_expandedDetails.Contains(i))
        {
            for (int s = 0; s < _detailRowCount; s++)
            {
                _view.Add(new ViewRow(i, null, s));
            }
        }
    }

    private readonly List<ViewRow> _view = [];
    private int[] _visibleData = [];
    private readonly Dictionary<string, bool> _expanded = [];
    private bool _defaultExpanded = true;
    private string _search = "";
    private bool _summaryDirty = true;
    private readonly Dictionary<XGridColumn, object?> _footer = [];

    /// <summary>
    /// Number of data rows after filtering.
    /// </summary>
    [Browsable(false)]
    public int FilteredRowCount => _visibleData.Length;

    /// <summary>
    /// Data-source indexes of the rows currently shown, in display order (excludes group rows).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<int> VisibleRowIndexes => _visibleData;

    [Category("Behavior"), DefaultValue(""), Description("Text searched in every visible column; matching rows are shown and highlighted.")]
    public string SearchText
    {
        get => _search;
        set
        {
            _search = value ?? "";
            if (_searchBox != null && _searchBox.Text != _search)
            {
                _searchBox.Text = _search;
            }

            RebuildView();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Whether new groups start expanded.")]
    public bool GroupsExpandedByDefault
    {
        get => _defaultExpanded;
        set
        {
            _defaultExpanded = value;
            RebuildView();
        }
    }

    private void RebuildView()
    {
        if (_updateDepth > 0)
        {
            _pendingRebuild = true;
            return;
        }

        int focusedData = FocusedRowIndex;
        int n = RowCount;

        var idx = FilterRows(n, exclude: null);

        // 2. sort (group columns first, then sort columns) using typed keys: no boxing in the comparer
        var groupCols = _virtual ? [] : _columns.Where(c => c.GroupIndex >= 0).OrderBy(c => c.GroupIndex).ToArray();
        var sortCols = _virtual
            ? []
            : _columns.Where(c => c.SortOrder != GridSortOrder.None && c.GroupIndex < 0).OrderBy(c => c.SortIndex).ToArray();
        var keys = new List<SortKey>();
        foreach (var g in groupCols)
        {
            keys.Add(SortKey.Build(idx, n, i => g.GroupKey(GetCellValue(i, g)), g.SortOrder == GridSortOrder.Descending, keepBoxed: true));
        }

        foreach (var s in sortCols)
        {
            keys.Add(SortKey.Build(idx, n, i => GetCellValue(i, s), s.SortOrder == GridSortOrder.Descending, keepBoxed: false));
        }

        if (keys.Count == 1 && keys[0].TrySortFast(idx))
        { /* native primitive sort, stable */
        }
        else if (keys.Count > 0)
        {
            var arr = keys.ToArray();
            Array.Sort(idx, (a, b) =>
            {
                foreach (var k in arr)
                {
                    int r = k.Compare(a, b);
                    if (r != 0)
                    {
                        return r;
                    }
                }

                return a.CompareTo(b); // stable
            });
        }

        _visibleData = idx;

        // 3. group + flatten
        _view.Clear();
        if (groupCols.Length == 0)
        {
            foreach (int i in idx)
            {
                AddDataRow(i);
            }
        }
        else
        {
            var roots = BuildGroups(idx, groupCols, 0, "", keys);
            Flatten(roots);
        }

        _summaryDirty = true;
        OnViewRebuilt();
        RestoreFocus(focusedData);
        LayoutRegions();
        UpdateScrollBars();
        Invalidate();
        SyncDetails();
        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Rows passing all filters (optionally ignoring one column's filters, for Excel-style value lists).
    /// </summary>
    private int[] FilterRows(int n, XGridColumn? exclude)
    {
        var filterCols = _virtual
            ? []
            : _columns
                .Where(c => c != exclude && c.IsFiltered && c.AllowFilter)
                .Select(c => (c, Filter: GridFilter.Parse(c.FilterText, c)))
                .ToArray();
        var valueCols = _virtual ? [] : _columns.Where(c => c != exclude && c.FilterValues != null).ToArray();
        var searchCols = _search.Length > 0 && !_virtual ? _columns.Where(c => c.Visible).ToArray() : [];
        if (filterCols.Length == 0 && valueCols.Length == 0 && searchCols.Length == 0 && CustomRowFilter == null)
        {
            return Enumerable.Range(0, n).ToArray();
        }

        var list = new List<int>(n);
        for (int i = 0; i < n; i++)
        {
            bool ok = true;
            foreach (var (c, f) in filterCols)
            {
                if (!f.Match(GetCellValue(i, c), c))
                {
                    ok = false;
                    break;
                }
            }

            if (ok)
            {
                foreach (var c in valueCols)
                {
                    if (!c.PassesValueFilter(c.FormatValue(GetCellValue(i, c))))
                    {
                        ok = false;
                        break;
                    }
                }
            }

            if (ok && searchCols.Length > 0)
            {
                ok = false;
                foreach (var c in searchCols)
                {
                    if (c.FormatValue(GetCellValue(i, c)).Contains(_search, StringComparison.CurrentCultureIgnoreCase))
                    {
                        ok = true;
                        break;
                    }
                }
            }

            if (ok && CustomRowFilter != null)
            {
                var e = new GridRowFilterEventArgs(i, GetRow(i));
                CustomRowFilter(this, e);
                ok = e.Visible;
            }

            if (ok)
            {
                list.Add(i);
            }
        }

        return list.ToArray();
    }

    /// <summary>
    /// Distinct display texts of a column among rows that pass the other filters (for the filter popup).
    /// </summary>
    public List<(string Text, int Count)> DistinctValues(XGridColumn col, int max = 20000)
    {
        var rows = FilterRows(RowCount, col);
        var counts = new Dictionary<string, int>(StringComparer.CurrentCulture);
        var firstValue = new Dictionary<string, object?>(StringComparer.CurrentCulture);
        foreach (int r in rows)
        {
            var v = GetCellValue(r, col);
            string t = col.FormatValue(v);
            if (t.Length == 0)
            {
                t = XGridColumn.BlanksText;
            }

            if (counts.TryGetValue(t, out var c))
            {
                counts[t] = c + 1;
            }
            else
            {
                if (counts.Count >= max)
                {
                    continue;
                }

                counts[t] = 1;
                firstValue[t] = v;
            }
        }

        return counts.OrderBy(kv => kv.Key == XGridColumn.BlanksText ? 0 : 1)
            .ThenBy(kv => firstValue[kv.Key], Comparer<object?>.Create(CompareValues))
            .Select(kv => (kv.Key, kv.Value)).ToList();
    }

    private List<GroupNode> BuildGroups(IReadOnlyList<int> rows, XGridColumn[] groupCols, int level, string parentPath, List<SortKey> keys)
    {
        var result = new List<GroupNode>();
        var vals = keys[level].Boxed!;
        GroupNode? cur = null;
        foreach (int r in rows)
        {
            var key = vals[r];
            if (cur == null || !Equals(cur.Key, key))
            {
                cur = new GroupNode
                {
                    Column = groupCols[level],
                    Key = key,
                    Level = level,
                    Path = parentPath + "\u001f" + (key?.ToString() ?? "\u0000")
                };
                result.Add(cur);
            }

            cur.Rows.Add(r);
        }

        if (level + 1 < groupCols.Length)
        {
            foreach (var g in result)
            {
                g.Children.AddRange(BuildGroups(g.Rows, groupCols, level + 1, g.Path, keys));
            }
        }

        return result;
    }

    private void Flatten(List<GroupNode> groups)
    {
        foreach (var g in groups)
        {
            _view.Add(new ViewRow(-1, g));
            if (!IsExpanded(g))
            {
                continue;
            }

            if (g.Children.Count > 0)
            {
                Flatten(g.Children);
            }
            else
            {
                foreach (int r in g.Rows)
                {
                    AddDataRow(r);
                }
            }
        }
    }

    private bool IsExpanded(GroupNode g) => _expanded.TryGetValue(g.Path, out var e) ? e : _defaultExpanded;

    internal void SetExpanded(GroupNode g, bool expanded)
    {
        _expanded[g.Path] = expanded;
        RebuildView();
    }

    public void ExpandAllGroups()
    {
        _expanded.Clear();
        _defaultExpanded = true;
        RebuildView();
    }

    public void CollapseAllGroups()
    {
        _expanded.Clear();
        _defaultExpanded = false;
        RebuildView();
    }

    #endregion

    #region Summaries

    private void EnsureSummaries()
    {
        if (!_summaryDirty)
        {
            return;
        }

        _summaryDirty = false;
        _footer.Clear();
        var cols = _columns.Where(c => c.Summary != GridSummaryType.None).ToArray();
        foreach (var c in cols)
        {
            _footer[c] = ComputeSummary(c, _visibleData);
        }

        foreach (var vr in _view)
        {
            if (vr.Group is { } g)
            {
                g.Summaries = [];
                foreach (var c in cols)
                {
                    g.Summaries[c] = ComputeSummary(c, g.Rows);
                }
            }
        }
    }

    private object? ComputeSummary(XGridColumn c, IReadOnlyList<int> rows)
    {
        switch (c.Summary)
        {
            case GridSummaryType.Count:
                return rows.Count;
            case GridSummaryType.Min:
            case GridSummaryType.Max:
                {
                    object? best = null;
                    foreach (int r in rows)
                    {
                        var v = GetCellValue(r, c);
                        if (v == null || v == DBNull.Value)
                        {
                            continue;
                        }

                        if (best == null || (c.Summary == GridSummaryType.Min ? CompareValues(v, best) < 0 : CompareValues(v, best) > 0))
                        {
                            best = v;
                        }
                    }

                    return best;
                }

            default:
                {
                    decimal sum = 0;
                    int count = 0;
                    foreach (int r in rows)
                    {
                        var v = GetCellValue(r, c);
                        if (v is null or DBNull || v is not IConvertible)
                        {
                            continue;
                        }

                        try
                        {
                            sum += Convert.ToDecimal(v, CultureInfo.InvariantCulture);
                            count++;
                        }
                        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
                        {
                        }
                    }

                    return c.Summary == GridSummaryType.Sum ? sum : count == 0 ? null : sum / count;
                }
        }
    }

    /// <summary>
    /// Formats a summary value the way the footer shows it (e.g. "Sum=1,234").
    /// </summary>
    public string SummaryText(XGridColumn c, object? value)
    {
        string label = c.Summary switch
        {
            GridSummaryType.Count => "Count",
            GridSummaryType.Sum => "Sum",
            GridSummaryType.Average => "Avg",
            GridSummaryType.Min => "Min",
            _ => "Max",
        };
        if (c.SummaryFormat.Length > 0)
        {
            try
            {
                return string.Format(CultureInfo.CurrentCulture, c.SummaryFormat, value);
            }
            catch (FormatException)
            {
            }
        }

        string v = c.Summary == GridSummaryType.Count ? Convert.ToString(value, CultureInfo.CurrentCulture) ?? ""
            : value is decimal d && c.FormatString.Length == 0
                ? d.ToString(c.Summary == GridSummaryType.Average ? "N2" : IsIntegral(c.DataType) ? "N0" : "N2", CultureInfo.CurrentCulture)
            : c.FormatValue(value is decimal dd
                && c.DataType != null
                && XGridColumn.IsNumeric(Nullable.GetUnderlyingType(c.DataType) ?? c.DataType)
                ? Convert.ChangeType(dd, Nullable.GetUnderlyingType(c.DataType) ?? c.DataType, CultureInfo.InvariantCulture) : value);
        return $"{label}={v}";
    }

    private static bool IsIntegral(Type? t)
    {
        t = t == null ? null : Nullable.GetUnderlyingType(t) ?? t;
        return t == typeof(int)
            || t == typeof(long)
            || t == typeof(short)
            || t == typeof(byte)
            || t == typeof(uint)
            || t == typeof(ulong)
            || t == typeof(ushort)
            || t == typeof(sbyte);
    }

    /// <summary>
    /// Footer summary value for a column (after filtering).
    /// </summary>
    public object? GetSummaryValue(XGridColumn column)
    {
        EnsureSummaries();
        return _footer.TryGetValue(column, out var v) ? v : null;
    }

    #endregion

    #region Sorting / grouping / filtering API

    public void SortBy(XGridColumn column, GridSortOrder order, bool addToExisting = false)
    {
        BeginUpdateInternal();
        if (!addToExisting)
        {
            foreach (var c in _columns)
            {
                if (c != column && c.GroupIndex < 0)
                {
                    c.SortOrder = GridSortOrder.None;
                }
            }
        }

        column.SortOrder = order;
        EndUpdateInternal();
    }

    public void ClearSorting()
    {
        BeginUpdateInternal();
        foreach (var c in _columns)
        {
            c.SortOrder = GridSortOrder.None;
        }

        EndUpdateInternal();
    }

    public void GroupBy(XGridColumn column, int level = -1)
    {
        BeginUpdateInternal();
        int max = _columns.Max(c => c.GroupIndex);
        column.GroupIndex = level >= 0 ? level : max + 1;
        if (column.SortOrder == GridSortOrder.None)
        {
            column.SortOrder = GridSortOrder.Ascending;
        }

        EndUpdateInternal();
    }

    public void Ungroup(XGridColumn column)
    {
        BeginUpdateInternal();
        int lvl = column.GroupIndex;
        column.GroupIndex = -1;
        foreach (var c in _columns)
        {
            if (c.GroupIndex > lvl)
            {
                c.GroupIndex--;
            }
        }

        EndUpdateInternal();
    }

    public void ClearGrouping()
    {
        BeginUpdateInternal();
        foreach (var c in _columns)
        {
            c.GroupIndex = -1;
        }

        EndUpdateInternal();
    }

    public void ClearFilters()
    {
        BeginUpdateInternal();
        foreach (var c in _columns)
        {
            c.FilterText = "";
            c.FilterValues = null;
        }

        _search = "";
        if (_searchBox != null)
        {
            _searchBox.Text = "";
        }

        EndUpdateInternal();
    }

    #endregion

    #region Export

    /// <summary>
    /// Visible rows and columns as CSV (RFC 4180 quoting).
    /// </summary>
    public string ToCsv(bool includeHeaders = true, bool selectedOnly = false) => ToDelimited(",", includeHeaders, selectedOnly, csv: true);

    public void ExportToCsv(string path, bool includeHeaders = true) => File.WriteAllText(
        path,
        ToCsv(includeHeaders),
        new UTF8Encoding(true));

    private string ToDelimited(string sep, bool headers, bool selectedOnly, bool csv)
    {
        var cols = _visibleColumns.Select(l => l.Column).ToArray();
        var sb = new StringBuilder();
        string Q(string s) => csv && (s.Contains(sep) || s.Contains('"') || s.Contains('\n') || s.Contains('\r'))
            ? "\"" + s.Replace("\"", "\"\"") + "\""
            : s.Replace("\t", " ");
        if (headers)
        {
            sb.AppendLine(string.Join(sep, cols.Select(c => Q(c.DisplayCaption))));
        }

        IEnumerable<int> rows = selectedOnly ? _visibleData.Where(i => _selected.Contains(i)) : _visibleData;
        foreach (int r in rows)
        {
            sb.AppendLine(string.Join(sep, cols.Select(c => Q(c.FormatValue(GetCellValue(r, c))))));
        }

        return sb.ToString();
    }

    /// <summary>
    /// Copies the selected rows (or focused cell in Cell mode) as tab-separated text.
    /// </summary>
    public void CopySelection(bool includeHeaders = false)
    {
        string text;
        if (_selectionMode == GridSelectionMode.Cell && FocusedColumn is { } col && FocusedRowIndex >= 0)
        {
            text = GetCellText(FocusedRowIndex, col);
        }
        else
        {
            text = ToDelimited("\t", includeHeaders, selectedOnly: true, csv: false);
        }

        if (text.Length > 0)
        {
            Clipboard.SetText(text);
        }
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var sf in _styledFonts.Values)
            {
                sf.Dispose();
            }

            _styledFonts.Clear();
        }

        if (disposing)
        {
            Unhook();
        }

        base.Dispose(disposing);
    }
}
