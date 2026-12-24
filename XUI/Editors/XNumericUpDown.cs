using System.ComponentModel;
using System.Globalization;
using XUI.Drawing;

namespace XUI.Editors;

/// <summary>
/// Numeric editor: min/max/increment/decimals, thousands separator, prefix and suffix ("$", " kg"),
/// ↑/↓, PageUp/PageDown, mouse wheel, spin buttons, and drag on the spin buttons to scrub the value.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Minimum), nameof(Maximum), nameof(Increment), nameof(DecimalPlaces), nameof(ThousandsSeparator), nameof(Prefix), nameof(Suffix))]
[Description("Numeric editor with prefix/suffix, wheel, spin and drag-to-scrub.")]
public class XNumericUpDown : XEditBase
{
    private decimal _value;
    private decimal _min;
    private decimal _max = 100;
    private decimal _inc = 1;
    private decimal _dragStart;
    private int _decimals;
    private bool _thousands;
    private string _prefix = "";
    private string _suffix = "";

    public XNumericUpDown()
    {
        ((TextBox)Box).TextAlign = HorizontalAlignment.Right;
        RefreshText();
    }

    protected override Size DefaultSize => new(140, 34);
    protected override int ButtonCount => 2;

    public event EventHandler? ValueChanged;

    [Category("Behavior"), DefaultValue(typeof(decimal), "0"), Bindable(true)]
    public decimal Value
    {
        get => _value;
        set
        {
            var v = Math.Round(Math.Clamp(value, _min, _max), _decimals, MidpointRounding.AwayFromZero);
            if (v == _value)
            {
                RefreshText();
                return;
            }

            _value = v;
            RefreshText();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Behavior"), DefaultValue(typeof(decimal), "0")]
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

            Value = _value;
        }
    }

    [Category("Behavior"), DefaultValue(typeof(decimal), "100")]
    public decimal Maximum
    {
        get => _max;
        set
        {
            _max = Math.Max(value, _min);
            Value = _value;
        }
    }

    [Category("Behavior"), DefaultValue(typeof(decimal), "1")]
    public decimal Increment
    {
        get => _inc;
        set => _inc = value <= 0 ? 1 : value;
    }

    [Category("Appearance"), DefaultValue(0)]
    public int DecimalPlaces
    {
        get => _decimals;
        set
        {
            _decimals = Math.Clamp(value, 0, 10);
            Value = _value;
            RefreshText();
        }
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool ThousandsSeparator
    {
        get => _thousands;
        set
        {
            _thousands = value;
            RefreshText();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string Prefix
    {
        get => _prefix;
        set
        {
            _prefix = value ?? "";
            RefreshText();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string Suffix
    {
        get => _suffix;
        set
        {
            _suffix = value ?? "";
            RefreshText();
        }
    }

    [Category("Appearance"), DefaultValue(HorizontalAlignment.Right)]
    public HorizontalAlignment TextAlign
    {
        get => ((TextBox)Box).TextAlign;
        set => ((TextBox)Box).TextAlign = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => Box.Text;
        set => Commit(value);
    }

    private string Formatted => _prefix + _value.ToString((_thousands ? "N" : "F") + _decimals, CultureInfo.CurrentCulture) + _suffix;

    private void RefreshText() => SetBoxText(Formatted);

    /// <summary>
    /// Parses user text (prefix/suffix/group separators allowed); invalid text reverts.
    /// </summary>
    private void Commit(string? text)
    {
        var s = (text ?? "").Trim();
        if (_prefix.Length > 0 && s.StartsWith(_prefix, StringComparison.CurrentCulture))
        {
            s = s[_prefix.Length..];
        }

        if (_suffix.Length > 0 && s.EndsWith(_suffix, StringComparison.CurrentCulture))
        {
            s = s[..^_suffix.Length];
        }

        if (decimal.TryParse(s.Trim(), NumberStyles.Number | NumberStyles.AllowCurrencySymbol, CultureInfo.CurrentCulture, out var v))
        {
            Value = v;
        }

        RefreshText();
    }

    public void UpButton() => Value += _inc;
    public void DownButton() => Value -= _inc;

    protected override void PaintButton(Graphics g, int index, Rectangle b, Color glyph, bool hot, bool pressed)
    {
        bool up = index == 1;
        bool atLimit = up ? _value >= _max : _value <= _min;
        Painter.Chevron(g, atLimit ? Theme.TextDisabled : glyph, b, S(8f), up ? ArrowDirection.Up : ArrowDirection.Down, S(1.4f));
    }

    protected override void OnButtonClick(int index)
    {
        Commit(Box.Text);
        if (index == 1)
        {
            UpButton();
        }
        else
        {
            DownButton();
        }
    }

    protected override bool OnButtonDown(int index, Point p)
    {
        Commit(Box.Text);
        _dragStart = _value;
        return true;
    }

    protected override void OnButtonDrag(int index, int deltaY) => Value = _dragStart - Math.Round(deltaY / (decimal)S(4)) * _inc;

    protected override void OnBoxFocusChanged(bool focused)
    {
        if (!focused)
        {
            Commit(Box.Text);
        }
        else
        {
            BeginInvoke(() => Box.SelectAll());
        }
    }

    protected override void OnBoxKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Enter:
                Commit(Box.Text);
                Box.SelectAll();
                e.SuppressKeyPress = true;
                return;
            case Keys.Escape:
                RefreshText();
                e.SuppressKeyPress = true;
                return;
            case Keys.Up:
                Commit(Box.Text);
                UpButton();
                break;
            case Keys.Down:
                Commit(Box.Text);
                DownButton();
                break;
            case Keys.PageUp:
                Commit(Box.Text);
                Value += _inc * 10;
                break;
            case Keys.PageDown:
                Commit(Box.Text);
                Value -= _inc * 10;
                break;
            default:
                base.OnBoxKeyDown(e);
                return;
        }

        Box.SelectAll();
        e.Handled = e.SuppressKeyPress = true;
    }

    protected override void OnBoxWheel(MouseEventArgs e)
    {
        if (!Box.Focused)
        {
            return;
        }

        Commit(Box.Text);
        Value += Math.Sign(e.Delta) * _inc;
        Box.SelectAll();
    }
}
