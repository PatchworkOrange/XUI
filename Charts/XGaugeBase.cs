using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// Shared value / range / format handling for gauges.
/// </summary>
[ToolboxItem(false)]
public abstract class XGaugeBase : XControl
{
    private double _min;
    private double _max = 100;
    private double _value;
    private double _target = double.NaN;
    private string _rangesText = "";
    private string _format = "0";
    private string _unit = "";
    private string _label = "";
    private List<GaugeRange> _ranges = [];
    private Color _barColor;
    private bool _animateValue = true;
    protected readonly AnimatedValue Shown;

    protected XGaugeBase()
    {
        Shown = CreateAnimation(0);
        AnimationDuration = 0;
    }

    public event EventHandler? ValueChanged;

    [Category("Value"), DefaultValue(0d)]
    public double Minimum
    {
        get => _min;
        set
        {
            _min = value;
            if (_max <= _min)
            {
                _max = _min + 1;
            }

            Value = _value;
            Invalidate();
        }
    }

    [Category("Value"), DefaultValue(100d)]
    public double Maximum
    {
        get => _max;
        set
        {
            _max = Math.Max(value, _min + 1e-9);
            Value = _value;
            Invalidate();
        }
    }

    [Category("Value"), DefaultValue(0d), Bindable(true)]
    public double Value
    {
        get => _value;
        set
        {
            double v = Math.Clamp(value, _min, _max);
            if (v == _value && Shown.Target == v)
            {
                return;
            }

            _value = v;
            Shown.AnimateTo((float)v, _animateValue && IsHandleCreated && !DesignMode ? 600 : 0);
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Value"), Description("Target marker (NaN = none).")]
    public double Target
    {
        get => _target;
        set
        {
            _target = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeTarget() => !double.IsNaN(_target);
    private void ResetTarget() => Target = double.NaN;

    [Category("Value"), DefaultValue(""), Description("Bands: \"0-60:Good; 60-85:Warning; 85-100:Critical\" (Good, Warning, Serious, Critical, Accent or #RRGGBB). The fill takes the color of the band the value is in.")]
    public string RangesText
    {
        get => _rangesText;
        set
        {
            _rangesText = value ?? "";
            _ranges = GaugeRanges.Parse(_rangesText);
            Invalidate();
        }
    }

    [Browsable(false)]
    public IReadOnlyList<GaugeRange> Ranges => _ranges;

    [Category("Appearance"), DefaultValue("0"), Description("Value format (e.g. 0, 0.0, N0, P0).")]
    public string ValueFormat
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Unit after the value (%, °C, rpm).")]
    public string Unit
    {
        get => _unit;
        set
        {
            _unit = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("What the gauge measures.")]
    public string Label
    {
        get => _label;
        set
        {
            _label = value ?? "";
            Invalidate();
        }
    }

    [Category("Colors"), Description("Fill color when no band applies. Empty = the first chart color.")]
    public Color BarColor
    {
        get => _barColor;
        set
        {
            _barColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeBarColor() => !_barColor.IsEmpty;
    private void ResetBarColor() => BarColor = Color.Empty;

    [Category("Behavior"), DefaultValue(true)]
    public bool AnimateValue
    {
        get => _animateValue;
        set => _animateValue = value;
    }

    protected double Fraction(double v) => Math.Clamp((v - _min) / (_max - _min), 0, 1);

    protected string FormatValue(double v)
    {
        try
        {
            return v.ToString(_format.Length > 0 ? _format : "0", CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return v.ToString(CultureInfo.CurrentCulture);
        }
    }

    /// <summary>
    /// The fill color for a value: its band's color, else BarColor / the first palette color.
    /// </summary>
    protected Color FillFor(double v) => GaugeRanges.At(_ranges, v) ?? _barColor.Or(ChartPalette.Series(0, Theme.IsDark));

    /// <summary>
    /// The unfilled track: a lighter step of the fill's own color (so the state reads across the whole bar).
    /// </summary>
    protected Color TrackFor(Color fill) => ColorUtil.Blend(ChartPalette.Surface(Theme), fill, Theme.IsDark ? 0.24f : 0.18f);

    protected List<double> Ticks(int target)
    {
        var (lo, hi, step) = ChartMath.NiceRange(_min, _max, target);
        var list = new List<double>();
        for (double v = lo; v <= hi + step * 0.01; v += step)
        {
            if (v >= _min - step * 0.01 && v <= _max + step * 0.01)
            {
                list.Add(Math.Round(v / step) * step);
            }
        }

        return list;
    }

    protected Color SurfaceColor => ChartPalette.Surface(Theme);
}
