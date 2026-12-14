using System.ComponentModel;
using XUI.Design;
using XUI.Editors;

namespace XUI.Ribbon;

[ToolboxItem(false)]
[DesignTimeVisible(true)]
[DefaultEvent("ValueChanged")]
[DefaultProperty("Value")]
[Designer(typeof(XComponentSmartTagDesigner))]
[SmartTag(new string[] { "Text", "Value", "Minimum", "Maximum", "Increment", "DecimalPlaces", "EditWidth" })]
public class XRibbonSpinner : XRibbonEditItem
{
    private decimal _value;

    private decimal _min;

    private decimal _max = 100m;

    private decimal _inc = 1m;

    private int _decimals;

    private bool _syncing;

    protected override int DefaultEditWidth => 90;

    [Category("Data")]
    [DefaultValue(typeof(decimal), "0")]
    public decimal Value
    {
        get
        {
            return _value;
        }
        set
        {
            value = Math.Clamp(Math.Round(value, _decimals), _min, _max);
            if (!(_value == value))
            {
                _value = value;
                if (_editor is XNumericUpDown xNumericUpDown && !_syncing)
                {
                    xNumericUpDown.Value = value;
                }

                ChangedPublic();
            }
        }
    }

    [Category("Behavior")]
    [DefaultValue(typeof(decimal), "0")]
    public decimal Minimum
    {
        get
        {
            return _min;
        }
        set
        {
            _min = value;
            if (_max < _min)
            {
                _max = _min;
            }

            Value = _value;
            if (_editor is XNumericUpDown xNumericUpDown)
            {
                xNumericUpDown.Minimum = _min;
            }
        }
    }

    [Category("Behavior")]
    [DefaultValue(typeof(decimal), "100")]
    public decimal Maximum
    {
        get
        {
            return _max;
        }
        set
        {
            _max = Math.Max(value, _min);
            Value = _value;
            if (_editor is XNumericUpDown xNumericUpDown)
            {
                xNumericUpDown.Maximum = _max;
            }
        }
    }

    [Category("Behavior")]
    [DefaultValue(typeof(decimal), "1")]
    public decimal Increment
    {
        get
        {
            return _inc;
        }
        set
        {
            _inc = ((value <= 0m) ? 1m : value);
            if (_editor is XNumericUpDown xNumericUpDown)
            {
                xNumericUpDown.Increment = _inc;
            }
        }
    }

    [Category("Appearance")]
    [DefaultValue(0)]
    public int DecimalPlaces
    {
        get
        {
            return _decimals;
        }
        set
        {
            _decimals = Math.Clamp(value, 0, 6);
            if (_editor is XNumericUpDown xNumericUpDown)
            {
                xNumericUpDown.DecimalPlaces = _decimals;
            }

            ChangedPublic();
        }
    }

    public override string DisplayValue => _value.ToString("N" + _decimals);

    public XRibbonSpinner()
    {
        EditWidth = 90;
    }

    internal override Control CreateEditor()
    {
        XNumericUpDown n = new XNumericUpDown
        {
            Minimum = _min,
            Maximum = _max,
            Increment = _inc,
            DecimalPlaces = _decimals
        };
        n.Value = _value;
        n.ValueChanged += (object? _, EventArgs _) =>
        {
            if (!(n.Value == _value))
            {
                _syncing = true;
                _value = n.Value;
                _syncing = false;
                RaiseValueChanged();
            }
        };
        return n;
    }
}
