using System.ComponentModel;
using System.Globalization;

namespace XUI.Navigation;

public class XListColumn : Component
{
    private string _text = "Column";
    private string _field = "";
    private string _format = "";
    private int _width = 120;
    private int _minWidth = 40;
    private HorizontalAlignment _align = HorizontalAlignment.Left;
    private bool _visible = true;
    private bool _allowSort = true;
    private bool _allowResize = true;
    private bool _fill;

    public XListColumn()
    {
    }

    public XListColumn(string text, string fieldName = "", int width = 120)
    {
        _text = text;
        _field = fieldName;
        _width = width;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal IColumnHost? Host
 { get; set; }

    private void Changed() => Host?.OnColumnsChanged();

    [Category("Appearance"), DefaultValue("Column"), Localizable(true)]
    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Changed();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Property of the bound item (or of the node's / item's Tag). Empty = the item text for the first column, else SubItems by position.")]
    public string FieldName
    {
        get => _field;
        set
        {
            _field = value ?? "";
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Format for IFormattable values, e.g. N0, C2, d, yyyy-MM-dd.")]
    public string FormatString
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Changed();
        }
    }

    [Category("Layout"), DefaultValue(120)]
    public int Width
    {
        get => _width;
        set
        {
            _width = Math.Max(_minWidth, value);
            Changed();
        }
    }

    [Category("Layout"), DefaultValue(40)]
    public int MinWidth
    {
        get => _minWidth;
        set
        {
            _minWidth = Math.Max(10, value);
            if (_width < _minWidth)
            {
                _width = _minWidth;
            }

            Changed();
        }
    }

    [Category("Layout"), DefaultValue(false), Description("Stretches to fill the remaining width.")]
    public bool FillWidth
    {
        get => _fill;
        set
        {
            _fill = value;
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(HorizontalAlignment.Left)]
    public HorizontalAlignment Alignment
    {
        get => _align;
        set
        {
            _align = value;
            Changed();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool Visible
    {
        get => _visible;
        set
        {
            _visible = value;
            Changed();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowSort
    {
        get => _allowSort;
        set => _allowSort = value;
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowResize
    {
        get => _allowResize;
        set => _allowResize = value;
    }

    /// <summary>
    /// Tree-list cell editing (AllowCellEdit) skips read-only columns.
    /// </summary>
    [Category("Behavior"), DefaultValue(false), Description("Tree-list cell editing skips this column.")]
    public bool ReadOnly
 { get; set; }

    private string[] _lookupItems = [];
    private object? _lookupSource;
    private decimal _min = decimal.MinValue / 10;
    private decimal _max = decimal.MaxValue / 10;

    /// <summary>
    /// The editor a tree-list cell of this column opens (Auto picks one from the value's type).
    /// </summary>
    [Category("Editing"), DefaultValue(Navigation.CellEditorKind.Auto), Description("Editor for tree-list cell editing: Auto, TextBox, Number, Date, Time, Color, Lookup or CheckBox.")]
    public CellEditorKind EditorKind
 { get; set; }

    /// <summary>
    /// Choices for a Lookup editor (the values written are these strings).
    /// </summary>
    [Category("Editing"), Description("Choices for the Lookup editor (one per line).")]
    [Editor("System.Windows.Forms.Design.StringArrayEditor, System.Design, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", typeof(System.Drawing.Design.UITypeEditor))]
    public string[] LookupItems
    {
        get => _lookupItems;
        set
        {
            _lookupItems = value ?? [];
            Changed();
        }
    }

    private bool ShouldSerializeLookupItems() => _lookupItems.Length > 0;
    private void ResetLookupItems() => LookupItems = [];

    /// <summary>
    /// A list (objects, a DataTable…) for the Lookup editor; LookupValueMember is written, LookupDisplayMember shown.
    /// </summary>
    [Category("Editing"), DefaultValue(null), AttributeProvider(typeof(IListSource)), Description("List for the Lookup editor (takes precedence over LookupItems).")]
    public object? LookupDataSource
    {
        get => _lookupSource;
        set
        {
            _lookupSource = value;
            Changed();
        }
    }

    [Category("Editing"), DefaultValue(""), Description("Property of LookupDataSource items shown in the cell and the list.")]
    public string LookupDisplayMember { get; set; } = "";

    [Category("Editing"), DefaultValue(""), Description("Property of LookupDataSource items written to the cell. Empty = the item itself.")]
    public string LookupValueMember { get; set; } = "";

    [Category("Editing"), Description("Smallest value the Number editor allows.")]
    public decimal Minimum
    {
        get => _min;
        set
        {
            _min = value;
            if (_max < _min)
            {
                _max = _min;
            }
        }
    }

    [Category("Editing"), Description("Largest value the Number editor allows.")]
    public decimal Maximum
    {
        get => _max;
        set
        {
            _max = Math.Max(value, _min);
        }
    }

    private bool ShouldSerializeMinimum() => _min != decimal.MinValue / 10;
    private bool ShouldSerializeMaximum() => _max != decimal.MaxValue / 10;
    private void ResetMinimum() => Minimum = decimal.MinValue / 10;
    private void ResetMaximum() => Maximum = decimal.MaxValue / 10;

    [Category("Editing"), DefaultValue(0), Description("Decimal places in the Number editor.")]
    public int DecimalPlaces
 { get; set; }

    /// <summary>
    /// True when the column has lookup choices.
    /// </summary>
    [Browsable(false)]
    public bool HasLookup => _lookupSource != null || _lookupItems.Length > 0;

    /// <summary>
    /// The lookup list (LookupDataSource, else LookupItems).
    /// </summary>
    [Browsable(false)]
    public object? LookupSource => _lookupSource ?? (_lookupItems.Length > 0 ? _lookupItems : null);

    /// <summary>
    /// Current sort direction of this column.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SortOrder SortOrder
 { get; internal set; }

    /// <summary>
    /// Formats a raw value the way this column displays it.
    /// </summary>
    public string Format(object? value)
    {
        if (value == null || value == DBNull.Value)
        {
            return "";
        }

        if (_format.Length > 0 && value is IFormattable f)
        {
            return f.ToString(_format, CultureInfo.CurrentCulture);
        }

        if (value is DateTime dt && dt.TimeOfDay == TimeSpan.Zero)
        {
            return dt.ToString("d", CultureInfo.CurrentCulture); // a date, not midnight
        }

        return Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";
    }

    public override string ToString() => _text;
}
