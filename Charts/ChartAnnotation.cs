using System.ComponentModel;
using System.Globalization;

namespace XUI.Charts;

/// <summary>
/// Context drawn on an <see cref="XChart"/>: reference lines, bands and point labels. Lines and labels sit above
/// the data, bands behind it. Text always uses the theme's text colors; Color tints only the mark.
/// </summary>
[ToolboxItem(false), DesignTimeVisible(false)]
[DefaultProperty(nameof(Text))]
[Designer(typeof(XUI.Design.XComponentSmartTagDesigner))]
[XUI.Design.SmartTag("Kind", "Text", "Value", "Value2", "ArgumentText", "Argument2Text", "Color", "Dashed")]
public class ChartAnnotation : Component
{
    private ChartAnnotationKind _kind = ChartAnnotationKind.ValueLine;
    private string _text = "";
    private string _argText = "";
    private string _arg2Text = "";
    private object? _arg;
    private object? _arg2;
    private double _value = double.NaN;
    private double _value2 = double.NaN;
    private Color _color = Color.Empty;
    private bool _dashed = true;

    public ChartAnnotation()
    {
    }

    public ChartAnnotation(ChartAnnotationKind kind, string text)
    {
        _kind = kind;
        _text = text;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal XChart? Chart
 { get; set; }

    private void Changed() => Chart?.OnSeriesChanged(null, false);

    [Category("Annotation"), DefaultValue(ChartAnnotationKind.ValueLine)]
    public ChartAnnotationKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Changed();
        }
    }

    [Category("Annotation"), DefaultValue(""), Localizable(true)]
    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Changed();
        }
    }

    [Category("Annotation"), Description("The value (lines, labels) or the start of a value band.")]
    public double Value
    {
        get => _value;
        set
        {
            _value = value;
            Changed();
        }
    }

    [Category("Annotation"), Description("The end of a value band.")]
    public double Value2
    {
        get => _value2;
        set
        {
            _value2 = value;
            Changed();
        }
    }

    private bool ShouldSerializeValue() => !double.IsNaN(_value);
    private void ResetValue() => Value = double.NaN;
    private bool ShouldSerializeValue2() => !double.IsNaN(_value2);
    private void ResetValue2() => Value2 = double.NaN;

    /// <summary>
    /// The argument (category, number or date) of an argument line, a label, or the start of an argument band.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Argument
    {
        get => _arg;
        set
        {
            _arg = value;
            _argText = value is DateTime d
                ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            Changed();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Argument2
    {
        get => _arg2;
        set
        {
            _arg2 = value;
            _arg2Text = value is DateTime d
                ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            Changed();
        }
    }

    /// <summary>
    /// Designer form of <see cref="Argument"/>: a category, a number, or a date (yyyy-MM-dd).
    /// </summary>
    [Category("Annotation"), DefaultValue(""), DisplayName("Argument"), Description("A category, a number or a date (yyyy-MM-dd).")]
    public string ArgumentText
    {
        get => _argText;
        set
        {
            _argText = value ?? "";
            _arg = _argText.Length > 0 ? XChartSeries.ParseArgument(_argText) : null;
            Changed();
        }
    }

    [Category("Annotation"), DefaultValue(""), DisplayName("Argument 2"), Description("The end of an argument band.")]
    public string Argument2Text
    {
        get => _arg2Text;
        set
        {
            _arg2Text = value ?? "";
            _arg2 = _arg2Text.Length > 0 ? XChartSeries.ParseArgument(_arg2Text) : null;
            Changed();
        }
    }

    [Category("Appearance"), Description("Tint of the line, band or marker. Empty = a neutral ink.")]
    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            Changed();
        }
    }

    private bool ShouldSerializeColor() => !_color.IsEmpty;
    private void ResetColor() => Color = Color.Empty;

    [Category("Appearance"), DefaultValue(true), Description("Dashed reference lines (solid when false).")]
    public bool Dashed
    {
        get => _dashed;
        set
        {
            _dashed = value;
            Changed();
        }
    }

    public override string ToString() => _text.Length > 0 ? $"{_kind}: {_text}" : _kind.ToString();
}
