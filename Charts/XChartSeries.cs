using System.Collections;
using System.ComponentModel;
using System.Globalization;

namespace XUI.Charts;

/// <summary>
/// A series of <see cref="XChart"/>. Add points in code, bind a DataSource, or type PointsText in the designer.
/// </summary>
[ToolboxItem(false), DesignTimeVisible(false)]
[DefaultProperty(nameof(Name))]
[Designer(typeof(XUI.Design.XComponentSmartTagDesigner))]
[XUI.Design.SmartTag("Name", "Kind", "ColorSlot", "Visible", "ShowMarkers", "Labels", "ValueFormat", "PointsText", "DataSource", "ArgumentMember", "ValueMember")]
public class XChartSeries : Component
{
    private string _name = "Series";
    private string _argumentMember = "";
    private string _valueMember = "";
    private string _valueFormat = "";
    private string _pointsText = "";
    private string _openMember = "";
    private string _highMember = "";
    private string _lowMember = "";
    private ChartSeriesKind _kind = ChartSeriesKind.Line;
    private int _slot = -1;
    private bool _visible = true;
    private bool _showMarkers;
    private ChartLabelMode _labels = ChartLabelMode.Auto;
    private object? _dataSource;

    public XChartSeries()
    {
        Points = new ChartPointCollection(this);
    }

    public XChartSeries(string name, ChartSeriesKind kind = ChartSeriesKind.Line) : this()
    {
        _name = name;
        _kind = kind;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal XChart? Chart
 { get; set; }

    internal void Changed(bool data = true) => Chart?.OnSeriesChanged(this, data);

    [Category("Appearance"), DefaultValue("Series"), Localizable(true), Description("Shown in the legend and tooltip.")]
    public string Name
    {
        get => _name;
        set
        {
            _name = value ?? "";
            Changed(false);
        }
    }

    [Category("Appearance"), DefaultValue(ChartSeriesKind.Line)]
    public ChartSeriesKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(-1), Description("Palette slot 0-7. -1 = the series' position (color follows the series, not its rank).")]
    public int ColorSlot
    {
        get => _slot;
        set
        {
            _slot = Math.Clamp(value, -1, ChartPalette.SlotCount - 1);
            Changed(false);
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Click the legend entry to toggle at run time.")]
    public bool Visible
    {
        get => _visible;
        set
        {
            if (_visible == value)
            {
                return;
            }

            _visible = value;
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Markers on every point (lines always show them under the crosshair).")]
    public bool ShowMarkers
    {
        get => _showMarkers;
        set
        {
            _showMarkers = value;
            Changed(false);
        }
    }

    [Category("Appearance"), DefaultValue(ChartLabelMode.Auto)]
    public ChartLabelMode Labels
    {
        get => _labels;
        set
        {
            _labels = value;
            Changed(false);
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Value format (e.g. C0, N1, 0.0%). Empty = compact numbers.")]
    public string ValueFormat
    {
        get => _valueFormat;
        set
        {
            _valueFormat = value ?? "";
            Changed(false);
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ChartPointCollection Points
 { get; }

    /// <summary>
    /// Designer-friendly points: "Jan=12; Feb=18; Mar=9" (arguments may be numbers or dates). Financial points: "Jan=10/14/9/12" (open/high/low/close).
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true), Description("Points as \"Argument=Value; ...\", e.g. Jan=12; Feb=18. Financial: Jan=10/14/9/12 (open/high/low/close).")]
    public string PointsText
    {
        get => _pointsText;
        set
        {
            _pointsText = value ?? "";
            var list = new List<ChartPoint>();
            foreach (var part in _pointsText.Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=', 2);
                if (kv.Length != 2)
                {
                    continue;
                }

                var nums = kv[1].Split('/');
                var parsed = nums
                    .Select(n => double.TryParse(n.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : double.NaN)
                    .ToArray();
                if (parsed.Any(double.IsNaN))
                {
                    continue;
                }

                var arg = ParseArgument(kv[0].Trim());
                if (parsed.Length == 4)
                {
                    list.Add(ChartPoint.Ohlc(arg, parsed[0], parsed[1], parsed[2], parsed[3]));
                }
                else if (parsed.Length == 1)
                {
                    list.Add(new ChartPoint(arg, parsed[0]));
                }
            }

            Points.SetAll(list);
        }
    }

    internal static object ParseArgument(string s)
    {
        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
        {
            return d;
        }

        if (s.Length >= 8 && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            return dt;
        }

        return s;
    }

    #region Data binding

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

    [Category("Data"), DefaultValue(""), Description("Property for the argument (X).")]
    public string ArgumentMember
    {
        get => _argumentMember;
        set
        {
            _argumentMember = value ?? "";
            Rebind();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Property for the value (Y); the close for financial series.")]
    public string ValueMember
    {
        get => _valueMember;
        set
        {
            _valueMember = value ?? "";
            Rebind();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Financial series: property for the open.")]
    public string OpenMember
    {
        get => _openMember;
        set
        {
            _openMember = value ?? "";
            Rebind();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Financial series: property for the high.")]
    public string HighMember
    {
        get => _highMember;
        set
        {
            _highMember = value ?? "";
            Rebind();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Financial series: property for the low.")]
    public string LowMember
    {
        get => _lowMember;
        set
        {
            _lowMember = value ?? "";
            Rebind();
        }
    }

    /// <summary>
    /// Re-reads the points from DataSource.
    /// </summary>
    public void Rebind()
    {
        if (_dataSource == null || _valueMember.Length == 0)
        {
            return;
        }

        if (ListBindingHelper.GetList(_dataSource, "") is not IEnumerable list)
        {
            return;
        }

        var props = ListBindingHelper.GetListItemProperties(list);
        var arg = _argumentMember.Length > 0 ? props.Find(_argumentMember, true) : null;
        var val = props.Find(_valueMember, true);
        if (val == null)
        {
            return;
        }

        var open = _openMember.Length > 0 ? props.Find(_openMember, true) : null;
        var high = _highMember.Length > 0 ? props.Find(_highMember, true) : null;
        var low = _lowMember.Length > 0 ? props.Find(_lowMember, true) : null;
        static double D(object? x) => x == null || x == DBNull.Value ? double.NaN : Convert.ToDouble(x, CultureInfo.InvariantCulture);
        var pts = new List<ChartPoint>();
        int i = 0;
        foreach (var o in list)
        {
            var v = val.GetValue(o);
            if (v == null || v == DBNull.Value)
            {
                i++;
                continue;
            }

            var a = arg?.GetValue(o) ?? (object)(i + 1);
            double close = Convert.ToDouble(v, CultureInfo.InvariantCulture);
            if (open != null && high != null && low != null)
            {
                pts.Add(ChartPoint.Ohlc(a, D(open.GetValue(o)), D(high.GetValue(o)), D(low.GetValue(o)), close));
            }
            else
            {
                pts.Add(new ChartPoint(a, close));
            }

            i++;
        }

        Points.SetAll(pts);
    }

    #endregion

    public override string ToString() => _name;
}
