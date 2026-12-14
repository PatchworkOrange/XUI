using System.ComponentModel;
using System.Globalization;

namespace XUI.Pivot;

/// <summary>
/// One field of the pivot: a property of the source rows placed in an area (rows, columns, data, filter) with its
/// grouping, sorting, filter, summary and display options.
/// </summary>
[ToolboxItem(false), DesignTimeVisible(false)]
[DefaultProperty(nameof(FieldName))]
[Designer(typeof(XUI.Design.XComponentSmartTagDesigner))]
[XUI.Design.SmartTag("Caption", "FieldName", "Area", "AreaIndex", "SummaryType", "GroupInterval", "SortOrder", "TopCount", "ShowAs", "Format", "Visualization")]
public class PivotField : Component
{
    internal XPivotGrid? _owner;
    internal PropertyDescriptor? _prop;
    private string _field = "";
    private string _caption = "";
    private string _format = "";
    private string _sortBySummary = "";
    private PivotArea _area = PivotArea.Hidden;
    private int _areaIndex = -1;
    private int _topCount;
    private PivotSummaryType _summary = PivotSummaryType.Sum;
    private PivotGroupInterval _group = PivotGroupInterval.None;
    private double _rangeSize = 10;
    private PivotSortOrder _sort = PivotSortOrder.Ascending;
    private PivotShowAs _showAs = PivotShowAs.Value;
    private PivotVisualization _visual = PivotVisualization.None;
    private HashSet<string>? _filter;
    private bool _visibleInFieldList = true;
    private bool _allowDrag = true;
    private bool _allowFilter = true;
    private bool _allowSort = true;

    public PivotField()
    {
    }

    public PivotField(string fieldName, PivotArea area = PivotArea.Hidden, string? caption = null)
    {
        _field = fieldName ?? "";
        _area = area;
        _caption = caption ?? "";
    }

    private void Changed(bool data = true) => _owner?.OnFieldChanged(this, data);

    [Category("Data"), DefaultValue(""), Description("The property (or DataTable column) of the source rows.")]
    public string FieldName
    {
        get => _field;
        set
        {
            _field = value ?? "";
            _owner?.OnFieldsStructureChanged();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Text on the field's header; empty shows the field name split into words.")]
    public string Caption
    {
        get => _caption;
        set
        {
            _caption = value ?? "";
            Changed(false);
        }
    }

    [Browsable(false)]
    public string DisplayCaption => _caption.Length > 0
        ? _caption
        : _prop?.DisplayName is { } d && d != _field ? d : Grid.XGridColumn.SplitWords(_field);

    /// <summary>
    /// The caption a data field shows in headers ("Sum of Revenue" when the summary isn't obvious, otherwise the caption).
    /// </summary>
    [Browsable(false)]
    public string DataCaption => _caption.Length > 0
        ? _caption
        : _summary == PivotSummaryType.Sum ? DisplayCaption : $"{SplitSummary(_summary)} of {DisplayCaption}";

    internal static string SplitSummary(PivotSummaryType t) => t switch
    {
        PivotSummaryType.CountDistinct => "Distinct count",
        _ => t.ToString()
    };

    [Category("Layout"), DefaultValue(PivotArea.Hidden), Description("Rows, columns, data (values), filter, or hidden.")]
    public PivotArea Area
    {
        get => _area;
        set
        {
            if (_area == value)
            {
                return;
            }

            _area = value;
            _areaIndex = -1;
            Changed();
        }
    }

    [Category("Layout"), DefaultValue(-1), Description("Order inside the area (outermost first); -1 = after the others.")]
    public int AreaIndex
    {
        get => _areaIndex;
        set
        {
            _areaIndex = value;
            Changed();
        }
    }

    [Category("Data"), DefaultValue(PivotSummaryType.Sum), Description("How a data field combines the values of a cell.")]
    public PivotSummaryType SummaryType
    {
        get => _summary;
        set
        {
            _summary = value;
            Changed();
        }
    }

    internal void SetSummarySilently(PivotSummaryType t) => _summary = t;

    [Category("Data"), DefaultValue(PivotGroupInterval.None), Description("Group dates by year, quarter, month…, text by first letter, numbers into ranges of RangeSize.")]
    public PivotGroupInterval GroupInterval
    {
        get => _group;
        set
        {
            _group = value;
            _filter = null;
            Changed();
        }
    }

    [Category("Data"), DefaultValue(10d), Description("Width of each range when GroupInterval is Range (0–9, 10–19, …).")]
    public double RangeSize
    {
        get => _rangeSize;
        set
        {
            _rangeSize = value > 0 ? value : 10;
            Changed();
        }
    }

    [Category("Data"), DefaultValue(PivotSortOrder.Ascending)]
    public PivotSortOrder SortOrder
    {
        get => _sort;
        set
        {
            _sort = value;
            Changed();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Sort this row / column field's values by a data field's totals (its FieldName) instead of by the values themselves.")]
    public string SortBySummary
    {
        get => _sortBySummary;
        set
        {
            _sortBySummary = value ?? "";
            Changed();
        }
    }

    [Category("Data"), DefaultValue(0), Description("Show only the first N values (after sorting); 0 shows all. Totals still include every row.")]
    public int TopCount
    {
        get => _topCount;
        set
        {
            _topCount = Math.Max(0, value);
            Changed();
        }
    }

    [Category("Data"), DefaultValue(PivotShowAs.Value), Description("Show a data field's value as itself, a percentage, a running total, a difference or a rank.")]
    public PivotShowAs ShowAs
    {
        get => _showAs;
        set
        {
            _showAs = value;
            Changed(false);
        }
    }

    [Category("Appearance"), DefaultValue(""), Description(".NET format for data values (N0, C2, 0.0%…) or row / column values; empty picks one.")]
    public string Format
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Changed(false);
        }
    }

    [Category("Appearance"), DefaultValue(PivotVisualization.None), Description("Data bars or a color scale over the field's cells (not totals).")]
    public PivotVisualization Visualization
    {
        get => _visual;
        set
        {
            _visual = value;
            Changed(false);
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowDrag
    {
        get => _allowDrag;
        set
        {
            _allowDrag = value;
            Changed(false);
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowFilter
    {
        get => _allowFilter;
        set
        {
            _allowFilter = value;
            Changed(false);
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowSort
    {
        get => _allowSort;
        set
        {
            _allowSort = value;
            Changed(false);
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("List the field in the field list (a hidden helper field can stay out of it).")]
    public bool VisibleInFieldList
    {
        get => _visibleInFieldList;
        set
        {
            _visibleInFieldList = value;
            Changed(false);
        }
    }

    /// <summary>
    /// The filter values as an editable list (the designer's way to set <see cref="FilterValues"/>).
    /// </summary>
    [Category("Data"), DefaultValue(null), Editor("System.Windows.Forms.Design.StringArrayEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [Description("Values that pass the filter, one per line, as they are shown; empty shows everything.")]
    public string[]? FilterValueList
    {
        get => FilterValues?.ToArray();
        set => FilterValues = value is { Length: > 0 } ? value : null;
    }

    /// <summary>
    /// The values (as shown) that pass the filter; null shows everything.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyCollection<string>? FilterValues
    {
        get => _filter;
        set
        {
            _filter = value == null ? null : new HashSet<string>(value, StringComparer.CurrentCultureIgnoreCase);
            Changed();
        }
    }

    [Browsable(false)]
    public bool IsFiltered => _filter != null;

    internal bool PassesFilter(string text) => _filter == null || _filter.Contains(text);

    [Browsable(false)]
    public Type DataType => Nullable.GetUnderlyingType(_prop?.PropertyType ?? typeof(object)) ?? _prop?.PropertyType ?? typeof(object);

    [Browsable(false)]
    public bool IsDate => DataType == typeof(DateTime) || DataType == typeof(DateOnly) || DataType == typeof(DateTimeOffset);

    [Browsable(false)]
    public bool IsNumeric => Type.GetTypeCode(DataType) is >= TypeCode.SByte and <= TypeCode.Decimal;

    internal object? RawValue(object row) => _prop?.GetValue(row) is { } v && v != DBNull.Value ? v : null;

    /// <summary>
    /// The value this field groups a row by (after GroupInterval).
    /// </summary>
    public object? GroupValue(object? raw)
    {
        if (raw == null)
        {
            return null;
        }

        if (raw is DateOnly d0)
        {
            raw = d0.ToDateTime(TimeOnly.MinValue);
        }

        if (raw is DateTimeOffset dto)
        {
            raw = dto.DateTime;
        }

        switch (_group)
        {
            case PivotGroupInterval.Year when raw is DateTime d:
                return d.Year;
            case PivotGroupInterval.Quarter when raw is DateTime d:
                return (d.Month - 1) / 3 + 1;
            case PivotGroupInterval.Month when raw is DateTime d:
                return d.Month;
            case PivotGroupInterval.YearMonth when raw is DateTime d:
                return new DateTime(d.Year, d.Month, 1);
            case PivotGroupInterval.DayOfWeek when raw is DateTime d:
                return ((int)d.DayOfWeek + 6) % 7 + 1; // Monday = 1
            case PivotGroupInterval.Date when raw is DateTime d:
                return d.Date;
            case PivotGroupInterval.Alphabetical:
                {
                    var s = Convert.ToString(raw, CultureInfo.CurrentCulture) ?? "";
                    return s.Length == 0 ? null : char.ToUpper(s[0], CultureInfo.CurrentCulture).ToString();
                }

            case PivotGroupInterval.Range when PivotMath.ToDouble(raw) is double x:
                return Math.Floor(x / _rangeSize) * _rangeSize;
        }

        return raw;
    }

    /// <summary>
    /// How a group value is shown in headers and filters.
    /// </summary>
    public string FormatValue(object? v)
    {
        if (v == null)
        {
            return "(blank)";
        }

        var c = CultureInfo.CurrentCulture;
        switch (_group)
        {
            case PivotGroupInterval.Quarter:
                return "Q" + v;
            case PivotGroupInterval.Month when v is int m:
                return c.DateTimeFormat.GetMonthName(m);
            case PivotGroupInterval.YearMonth when v is DateTime d:
                return d.ToString(_format.Length > 0 ? _format : "MMM yyyy", c);
            case PivotGroupInterval.DayOfWeek when v is int w:
                return c.DateTimeFormat.GetDayName((DayOfWeek)(w % 7));
            case PivotGroupInterval.Range when v is double lo:
                return $"{lo.ToString("G", c)} – {(lo + _rangeSize - (IsWholeRange ? 1 : 0)).ToString("G", c)}";
            case PivotGroupInterval.Year:
                return Convert.ToString(v, c) ?? "";
        }

        if (_format.Length > 0 && v is IFormattable f)
        {
            return f.ToString(_format, c);
        }

        if (v is DateTime dt)
        {
            return dt.TimeOfDay == TimeSpan.Zero ? dt.ToString("d", c) : dt.ToString("g", c);
        }

        if (v is bool b)
        {
            return b ? "Yes" : "No";
        }

        return Convert.ToString(v, c) ?? "";
    }

    private bool IsWholeRange => Type.GetTypeCode(DataType) is >= TypeCode.SByte and <= TypeCode.UInt64
        && _rangeSize == Math.Floor(_rangeSize);

    /// <summary>
    /// How a data value (after ShowAs) is written in a cell.
    /// </summary>
    public string FormatData(double? v)
    {
        if (v is not double d)
        {
            return "";
        }

        if (double.IsNaN(d) || double.IsInfinity(d))
        {
            return "";
        }

        var c = CultureInfo.CurrentCulture;
        if (_showAs is PivotShowAs.PercentOfGrandTotal
            or PivotShowAs.PercentOfRowTotal
            or PivotShowAs.PercentOfColumnTotal
            or PivotShowAs.PercentDifferenceFromPrevious)
        {
            return d.ToString("0.0%", c);
        }

        if (_showAs == PivotShowAs.Rank)
        {
            return d.ToString("0", c);
        }

        if (_format.Length > 0)
        {
            return d.ToString(_format, c);
        }

        bool whole = _summary is PivotSummaryType.Count or PivotSummaryType.CountDistinct
            || _summary != PivotSummaryType.Average && Type.GetTypeCode(DataType) is >= TypeCode.SByte and <= TypeCode.UInt64;
        return d.ToString(whole ? "N0" : "N2", c);
    }

    public override string ToString() => DisplayCaption;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _owner?.Fields.Remove(this);
        }

        base.Dispose(disposing);
    }
}
