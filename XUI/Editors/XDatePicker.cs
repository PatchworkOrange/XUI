using System.ComponentModel;
using System.Globalization;
using XUI.Controls;
using XUI.Drawing;

namespace XUI.Editors;

/// <summary>
/// Date (and optionally time) picker: editable text with culture parsing, ↑/↓ and wheel to step days,
/// a themed calendar drop-down, optional time section, nullable with a clear button, min/max.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Format), nameof(ShowTime), nameof(AllowNull), nameof(MinDate), nameof(MaxDate), nameof(PlaceholderText))]
[Description("Date picker with themed calendar drop-down, optional time and nullable value.")]
public class XDatePicker : XEditBase
{
    private DateTime? _value = DateTime.Today;
    private string _format = "d";
    private bool _allowNull;
    private bool _showTime;
    private DateTime _min = new(1753, 1, 1);
    private DateTime _max = new(9998, 12, 31);

    public XDatePicker()
    {
        RefreshText();
    }

    protected override Size DefaultSize => new(190, 34);
    protected override bool CreatesPopup => true;

    public event EventHandler? ValueChanged;

    [Category("Behavior"), Bindable(true)]
    public DateTime? Value
    {
        get => _value;
        set
        {
            if (value.HasValue)
            {
                value = value < _min ? _min : value > _max ? _max : value;
            }

            if (!_showTime && value.HasValue)
            {
                value = value.Value.Date;
            }

            if (value == null && !_allowNull)
            {
                value = _value ?? DateTime.Today;
            }

            if (value == _value)
            {
                RefreshText();
                return;
            }

            _value = value;
            RefreshText();
            LayoutBox();
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool ShouldSerializeValue() => false;

    [Category("Appearance"), DefaultValue("d"), Description("Display format: d, D, g, yyyy-MM-dd, dd MMM yyyy HH:mm ...")]
    public string Format
    {
        get => _format;
        set
        {
            _format = string.IsNullOrEmpty(value) ? "d" : value;
            RefreshText();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Adds a time section to the drop-down and keeps the time part.")]
    public bool ShowTime
    {
        get => _showTime;
        set
        {
            _showTime = value;
            if (value && _format == "d")
            {
                _format = "g";
            }
            else if (!value && _format == "g")
            {
                _format = "d";
            }

            RefreshText();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Allows an empty value (clear button, empty text).")]
    public bool AllowNull
    {
        get => _allowNull;
        set
        {
            _allowNull = value;
            LayoutBox();
            Invalidate();
        }
    }

    [Category("Behavior")]
    public DateTime MinDate
    {
        get => _min;
        set
        {
            _min = value;
            Value = _value;
        }
    }

    [Category("Behavior")]
    public DateTime MaxDate
    {
        get => _max;
        set
        {
            _max = value;
            Value = _value;
        }
    }

    private bool ShouldSerializeMinDate() => _min != new DateTime(1753, 1, 1);
    private bool ShouldSerializeMaxDate() => _max != new DateTime(9998, 12, 31);
    private void ResetMinDate() => MinDate = new DateTime(1753, 1, 1);
    private void ResetMaxDate() => MaxDate = new DateTime(9998, 12, 31);

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string PlaceholderText
    {
        get => ((TextBox)Box).PlaceholderText;
        set => ((TextBox)Box).PlaceholderText = value ?? "";
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => Box.Text;
        set => CommitText(value);
    }

    private void RefreshText() => SetBoxText(_value?.ToString(_format, CultureInfo.CurrentCulture) ?? "");

    private void CommitText(string? text)
    {
        text = text?.Trim() ?? "";
        if (text.Length == 0)
        {
            Value = _allowNull ? null : _value;
            RefreshText();
            return;
        }

        if (DateTime.TryParseExact(text, _format, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out var d) ||
            DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out d))
        {
            Value = _showTime ? d : d.Date + (_value?.TimeOfDay ?? TimeSpan.Zero);
        }

        RefreshText();
    }

    private bool HasClear => _allowNull && _value.HasValue;
    protected override int ButtonCount => HasClear ? 2 : 1;

    protected override void PaintButton(Graphics g, int index, Rectangle b, Color glyph, bool hot, bool pressed)
    {
        if (HasClear && index == 0)
        {
            Painter.CloseGlyph(g, glyph, b, S(8f), S(1.3f));
            return;
        }

        // calendar glyph
        var r = new RectangleF(b.X + (b.Width - S(14f)) / 2, b.Y + (b.Height - S(13f)) / 2 + S(1f), S(14f), S(13f));
        Painter.DrawShape(g, glyph, S(1.2f), r, S(2f), CornerShape);
        using var p = new Pen(glyph, S(1.2f));
        g.DrawLine(p, r.Left, r.Top + S(4f), r.Right, r.Top + S(4f));
        g.DrawLine(p, r.Left + S(4f), r.Top - S(2f), r.Left + S(4f), r.Top + S(1f));
        g.DrawLine(p, r.Right - S(4f), r.Top - S(2f), r.Right - S(4f), r.Top + S(1f));
    }

    protected override void OnButtonClick(int index)
    {
        if (HasClear && index == 0)
        {
            Value = null;
        }
        else
        {
            ToggleDropDown();
        }
    }

    protected override void OnBoxFocusChanged(bool focused)
    {
        if (!focused)
        {
            CommitText(Box.Text);
        }
    }

    protected override void OnBoxKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Enter:
                CommitText(Box.Text);
                Box.SelectAll();
                e.SuppressKeyPress = true;
                break;
            case Keys.Escape:
                RefreshText();
                e.SuppressKeyPress = true;
                break;
            case Keys.Up:
                Step(e.Control ? 0 : 1, e.Control ? 1 : 0);
                e.Handled = true;
                break;
            case Keys.Down:
                Step(e.Control ? 0 : -1, e.Control ? -1 : 0);
                e.Handled = true;
                break;
            default:
                base.OnBoxKeyDown(e);
                break;
        }
    }

    protected override void OnBoxWheel(MouseEventArgs e)
    {
        if (Box.Focused)
        {
            Step(Math.Sign(e.Delta), 0);
        }
    }

    private void Step(int days, int months)
    {
        var baseValue = _value ?? DateTime.Today;
        try
        {
            Value = baseValue.AddDays(days).AddMonths(months);
        }
        catch (ArgumentOutOfRangeException)
        {
        }

        Box.SelectAll();
    }

    protected override Control? CreatePopupContent()
    {
        CommitText(Box.Text);
        int S2(int v) => S(v);
        var t = Theme;
        int h = S2(310) + (_showTime ? S2(50) : 0);
        var panel = new XPanel
        {
            Size = new Size(S2(290), h),
            CornerRadius = 0,
            Padding = new Padding(0),
            BorderColor = t.MenuBorder,
            FillColor = t.Surface
        };
        var cal = new XCalendar
        {
            Bounds = new Rectangle(1, 1, S2(288), S2(308)),
            MinDate = _min.Date,
            MaxDate = _max.Date
        };
        if (_value.HasValue)
        {
            cal.SelectedDate = _value.Value.Date;
        }

        panel.Controls.Add(cal);
        XTimePicker? time = null;
        if (_showTime)
        {
            time = new XTimePicker
            {
                Bounds = new Rectangle(S2(10), S2(312), S2(150), S2(34)),
                Value = _value?.TimeOfDay ?? TimeSpan.Zero
            };
            var ok = new XButton
            {
                Text = "OK",
                Style = ButtonStyle.Primary,
                Bounds = new Rectangle(S2(200), S2(312), S2(80), S2(34))
            };
            ok.Click += (_, _) =>
            {
                Value = (cal.SelectedDate ?? DateTime.Today) + time.Value;
                CloseDropDown();
            };
            panel.Controls.Add(time);
            panel.Controls.Add(ok);
        }

        cal.DateClicked += (_, d) =>
        {
            if (_showTime)
            {
                return;
            }

            Value = d;
            CloseDropDown();
        };
        return panel;
    }
}
