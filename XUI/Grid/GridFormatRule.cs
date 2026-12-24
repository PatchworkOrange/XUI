using System.ComponentModel;

namespace XUI.Grid;

/// <summary>
/// An Excel-style conditional formatting rule. Rules are evaluated in order against the visible rows (so Top 10 and
/// averages follow the filter). Style rules set back / fore color and font; data bars, color scales and icon sets
/// draw in the cell. <see cref="ApplyToRow"/> styles the whole row from one column's value.
/// </summary>
[ToolboxItem(false), DesignTimeVisible(false)]
[DefaultProperty(nameof(FieldName))]
[Designer("XUI.Design.XComponentSmartTagDesigner, XUI")]
[XUI.Design.SmartTag("FieldName", "Kind", "Operator", "Value1", "Value2", "ApplyToRow", "BackColor", "ForeColor", "BarColor", "IconSet", "Enabled")]
public partial class GridFormatRule : Component
{
    private string _field = "";
    private string _value1 = "";
    private string _value2 = "";
    private string _text = "";
    private GridFormatRuleKind _kind = GridFormatRuleKind.CellValue;
    private GridFormatOperator _op = GridFormatOperator.Greater;
    private int _count = 10;
    private bool _percent;
    private bool _row;
    private bool _enabled = true;
    private bool _stop;
    private bool _showValue = true;
    private bool _reverse;
    private Color _back = Color.Empty;
    private Color _fore = Color.Empty;
    private Color _bar = Color.Empty;
    private Color _min = Color.Empty;
    private Color _mid = Color.Empty;
    private Color _max = Color.Empty;
    private FontStyle _font = FontStyle.Regular;
    private GridIconSet _icons = GridIconSet.Arrows;
    private GridColorScaleStyle _scale = GridColorScaleStyle.Sequential;
    private double _midpoint = double.NaN;
    private Func<object?, bool>? _condition;

    public GridFormatRule()
    {
    }

    public GridFormatRule(string fieldName, GridFormatRuleKind kind)
    {
        _field = fieldName;
        _kind = kind;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal XGrid? Grid { get; set; }

    private void Changed() => Grid?.OnRulesChanged();

    [Category("Rule"), DefaultValue(""), Description("The column whose values the rule tests.")]
    public string FieldName
    {
        get => _field;
        set
        {
            _field = value ?? "";
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(GridFormatRuleKind.CellValue)]
    public GridFormatRuleKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(GridFormatOperator.Greater)]
    public GridFormatOperator Operator
    {
        get => _op;
        set
        {
            _op = value;
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(""), Description("Compared value (a number, a date yyyy-MM-dd, or text).")]
    public string Value1
    {
        get => _value1;
        set
        {
            _value1 = value ?? "";
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(""), Description("Upper bound for Between / NotBetween.")]
    public string Value2
    {
        get => _value2;
        set
        {
            _value2 = value ?? "";
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(10), Description("TopN / BottomN: how many (or what percent).")]
    public int Count
    {
        get => _count;
        set
        {
            _count = Math.Max(1, value);
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(false), Description("TopN / BottomN: Count is a percent of the rows.")]
    public bool Percent
    {
        get => _percent;
        set
        {
            _percent = value;
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(""), Description("ContainsText: the text to look for.")]
    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(false), Description("Style the whole row, not just the cell.")]
    public bool ApplyToRow
    {
        get => _row;
        set
        {
            _row = value;
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(true)]
    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            Changed();
        }
    }

    [Category("Rule"), DefaultValue(false), Description("When this rule matches, later rules don't style the cell.")]
    public bool StopIfTrue
    {
        get => _stop;
        set
        {
            _stop = value;
            Changed();
        }
    }

    /// <summary>
    /// Custom rules: return true to apply the style (the argument is the cell value).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object?, bool>? Condition
    {
        get => _condition;
        set
        {
            _condition = value;
            Changed();
        }
    }

    [Category("Style")]
    public Color BackColor
    {
        get => _back;
        set
        {
            _back = value;
            Changed();
        }
    }

    [Category("Style")]
    public Color ForeColor
    {
        get => _fore;
        set
        {
            _fore = value;
            Changed();
        }
    }

    [Category("Style"), DefaultValue(FontStyle.Regular), Description("Added to the cell font (Bold, Italic, Strikeout).")]
    public FontStyle FontStyle
    {
        get => _font;
        set
        {
            _font = value;
            Changed();
        }
    }

    private bool ShouldSerializeBackColor() => !_back.IsEmpty;
    private bool ShouldSerializeForeColor() => !_fore.IsEmpty;
    private void ResetBackColor() => BackColor = Color.Empty;
    private void ResetForeColor() => ForeColor = Color.Empty;

    [Category("Data bar"), Description("Empty = the palette's first color (negatives use the second).")]
    public Color BarColor
    {
        get => _bar;
        set
        {
            _bar = value;
            Changed();
        }
    }

    private bool ShouldSerializeBarColor() => !_bar.IsEmpty;
    private void ResetBarColor() => BarColor = Color.Empty;

    [Category("Data bar"), DefaultValue(true), Description("Data bars and icons: keep the value text.")]
    public bool ShowValue
    {
        get => _showValue;
        set
        {
            _showValue = value;
            Changed();
        }
    }

    [Category("Color scale"), DefaultValue(GridColorScaleStyle.Sequential)]
    public GridColorScaleStyle ScaleStyle
    {
        get => _scale;
        set
        {
            _scale = value;
            Changed();
        }
    }

    [Category("Color scale"), Description("Diverging / three-color scales: the value at the middle (NaN = the median).")]
    public double Midpoint
    {
        get => _midpoint;
        set
        {
            _midpoint = value;
            Changed();
        }
    }

    private bool ShouldSerializeMidpoint() => !double.IsNaN(_midpoint);
    private void ResetMidpoint() => Midpoint = double.NaN;

    [Category("Color scale")]
    public Color MinColor
    {
        get => _min;
        set
        {
            _min = value;
            Changed();
        }
    }

    [Category("Color scale"), Description("Empty = a two-color scale.")]
    public Color MidColor
    {
        get => _mid;
        set
        {
            _mid = value;
            Changed();
        }
    }

    [Category("Color scale")]
    public Color MaxColor
    {
        get => _max;
        set
        {
            _max = value;
            Changed();
        }
    }

    private bool ShouldSerializeMinColor() => !_min.IsEmpty;
    private bool ShouldSerializeMidColor() => !_mid.IsEmpty;
    private bool ShouldSerializeMaxColor() => !_max.IsEmpty;
    private void ResetMinColor() => MinColor = Color.Empty;
    private void ResetMidColor() => MidColor = Color.Empty;
    private void ResetMaxColor() => MaxColor = Color.Empty;

    [Category("Icon set"), DefaultValue(GridIconSet.Arrows)]
    public GridIconSet IconSet
    {
        get => _icons;
        set
        {
            _icons = value;
            Changed();
        }
    }

    [Category("Icon set"), DefaultValue(false), Description("Low values get the 'best' icon (e.g. for costs or latency).")]
    public bool ReverseIcons
    {
        get => _reverse;
        set
        {
            _reverse = value;
            Changed();
        }
    }

    public override string ToString() => $"{(_field.Length > 0 ? _field : "(no column)")}: {_kind}";
}
