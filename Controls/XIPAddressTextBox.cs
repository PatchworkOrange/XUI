using System.ComponentModel;
using System.Net;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A themed IPv4 entry control: four octet fields separated by dots, with digit-only input, 0–255 clamping,
/// auto-advance and backspace-to-previous. Themed rounded border like <see cref="XTextBox"/>; timer-free.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Address))]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[Design.SmartTag(nameof(Address), nameof(AddressMode), nameof(BorderMode), nameof(CornerRadius), nameof(ReadOnly))]
[Description("Themed IPv4 address entry: four octets with dots, digit-only, 0–255, auto-advance.")]
public class XIPAddressTextBox : XControl
{
    private readonly TextBox[] _octets = new TextBox[4];
    private readonly TextBox _single;
    private IpAddressMode _mode = IpAddressMode.IPv4;

    private InputBorderStyle _borderStyle = InputBorderStyle.Box;
    private Color _fill;
    private Color _textColor;

    public XIPAddressTextBox()
    {
        SetStyle(ControlStyles.Selectable, true);
        Cursor = Cursors.IBeam;
        AnimationDuration = 0;
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                MaxLength = 3,
                TextAlign = HorizontalAlignment.Center,
                Text = ""
            };
            box.KeyPress += (_, e) => OnOctetKeyPress(idx, e);
            box.KeyDown += (_, e) => OnOctetKeyDown(idx, e);
            box.TextChanged += (_, _) => OnOctetTextChanged(idx);
            box.GotFocus += (_, _) => Invalidate();
            box.LostFocus += (_, _) =>
            {
                ClampOctet(idx);
                Invalidate();
            };
            box.MouseEnter += (_, _) => OnMouseEnter(EventArgs.Empty);
            _octets[i] = box;
            Controls.Add(box);
        }

        _single = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Visible = false
        };
        _single.KeyPress += (_, e) => OnSingleKeyPress(e);
        _single.TextChanged += (_, _) =>
        {
            if (_mode != IpAddressMode.IPv4)
            {
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        };
        _single.GotFocus += (_, _) => Invalidate();
        _single.LostFocus += (_, _) => Invalidate();
        _single.MouseEnter += (_, _) => OnMouseEnter(EventArgs.Empty);
        Controls.Add(_single);
        ApplyColors();
    }

    protected override Size DefaultSize => new(160, 34);

    public event EventHandler? ValueChanged;

    #region Properties

    [Category("Appearance"), DefaultValue(4)]
    public override int CornerRadius
    {
        get => base.CornerRadius;
        set => base.CornerRadius = value;
    }

    [Category("Appearance"), DefaultValue(InputBorderStyle.Box)]
    public InputBorderStyle BorderMode
    {
        get => _borderStyle;
        set
        {
            _borderStyle = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _octets[0].ReadOnly;
        set
        {
            foreach (var b in _octets)
            {
                b.ReadOnly = value;
            }

            _single.ReadOnly = value;
        }
    }

    [Category("Behavior"), DefaultValue(IpAddressMode.IPv4), Description("Which address family to accept: IPv4 (four octets with dots), IPv6, or Any (a single validated field).")]
    public IpAddressMode AddressMode
    {
        get => _mode;
        set
        {
            if (_mode == value)
            {
                return;
            }

            _mode = value;
            bool v4 = value == IpAddressMode.IPv4;
            foreach (var b in _octets)
            {
                b.Visible = v4;
            }

            _single.Visible = !v4;
            ApplyColors();
            LayoutOctets();
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color FillColor
    {
        get => _fill;
        set
        {
            _fill = value;
            ApplyColors();
        }
    }

    [Category("Colors")]
    public Color TextColor
    {
        get => _textColor;
        set
        {
            _textColor = value;
            ApplyColors();
        }
    }

    private bool ShouldSerializeFillColor() => !_fill.IsEmpty;
    private bool ShouldSerializeTextColor() => !_textColor.IsEmpty;
    private void ResetFillColor() => FillColor = Color.Empty;
    private void ResetTextColor() => TextColor = Color.Empty;

    /// <summary>
    /// The address as "a.b.c.d" (empty octets read as 0). Blank when nothing is entered.
    /// </summary>
    [Category("Data"), DefaultValue(""), Description("The IPv4 address, e.g. 192.168.1.1.")]
    public string Address
    {
        get => _mode != IpAddressMode.IPv4
            ? _single.Text.Trim()
            : (_octets.All(b => b.Text.Length == 0) ? "" : string.Join('.', _octets.Select(b => b.Text.Length == 0 ? "0" : b.Text)));
        set
        {
            if (_mode != IpAddressMode.IPv4)
            {
                _single.Text = (value ?? "").Trim();
                Invalidate();
                return;
            }

            var parts = (value ?? "").Split('.');
            for (int i = 0; i < 4; i++)
            {
                _octets[i].Text = i < parts.Length && int.TryParse(parts[i].Trim(), out int n) ? Math.Clamp(n, 0, 255).ToString() : "";
            }

            Invalidate();
        }
    }

    /// <summary>
    /// The parsed <see cref="IPAddress"/>, or null when the entry is blank or invalid.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IPAddress? Value
    {
        get => IPAddress.TryParse(Address, out var ip) ? ip : null;
        set => Address = value?.ToString() ?? "";
    }

    /// <summary>
    /// True when the current entry parses as a valid address for the selected <see cref="AddressMode"/>.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsValid => IPAddress.TryParse(Address, out var ip) && _mode switch
    {
        IpAddressMode.IPv4 => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork,
        IpAddressMode.IPv6 => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6,
        _ => true,
    };

    #endregion

    #region Input behaviour

    private void OnOctetKeyPress(int idx, KeyPressEventArgs e)
    {
        if (e.KeyChar == '.')
        {
            e.Handled = true;
            FocusOctet(idx + 1, selectAll: true);
            return;
        }

        if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
        {
            e.Handled = true;
        }
    }

    // IPv6 / Any single-field input: hex digits, ':' and '.' (for embedded IPv4 and Any mode)
    private void OnSingleKeyPress(KeyPressEventArgs e)
    {
        if (char.IsControl(e.KeyChar))
        {
            return;
        }

        if (!(Uri.IsHexDigit(e.KeyChar) || e.KeyChar == ':' || e.KeyChar == '.'))
        {
            e.Handled = true;
        }
    }

    private void OnOctetKeyDown(int idx, KeyEventArgs e)
    {
        var box = _octets[idx];
        if (e.KeyCode == Keys.Back && box.SelectionStart == 0 && box.SelectionLength == 0)
        {
            FocusOctet(idx - 1, toEnd: true);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Left && box.SelectionStart == 0)
        {
            FocusOctet(idx - 1, toEnd: true);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Right && box.SelectionStart >= box.TextLength)
        {
            FocusOctet(idx + 1);
            e.Handled = true;
        }
    }

    private void OnOctetTextChanged(int idx)
    {
        var box = _octets[idx];
        if (int.TryParse(box.Text, out int n) && n > 255)
        {
            box.Text = "255";
            box.SelectionStart = 3;
        }

        if (box.TextLength == 3 && box.SelectionStart >= 3)
        {
            FocusOctet(idx + 1, selectAll: true);
        }

        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ClampOctet(int idx)
    {
        var box = _octets[idx];
        if (box.Text.Length > 0 && int.TryParse(box.Text, out int n))
        {
            box.Text = Math.Clamp(n, 0, 255).ToString();
        }
    }

    private void FocusOctet(int idx, bool selectAll = false, bool toEnd = false)
    {
        if (idx < 0 || idx > 3)
        {
            return;
        }

        var box = _octets[idx];
        box.Focus();
        if (selectAll)
        {
            box.SelectAll();
        }
        else if (toEnd)
        {
            box.SelectionStart = box.TextLength;
        }
    }

    #endregion

    #region Theming / layout / paint

    private Color EffectiveFill => _fill.Or(Theme.InputBack);

    private bool AnyFocused => _octets.Any(b => b.Focused);

    private void ApplyColors()
    {
        foreach (var b in _octets)
        {
            b.BackColor = EffectiveFill;
            b.ForeColor = Enabled ? _textColor.Or(Theme.Text) : Theme.TextDisabled;
            b.Font = Font;
        }

        if (_single is not null)
        {
            _single.BackColor = EffectiveFill;
            _single.ForeColor = Enabled ? _textColor.Or(Theme.Text) : Theme.TextDisabled;
            _single.Font = Font;
        }

        Invalidate();
    }

    protected override void OnThemeChanged()
    {
        ApplyColors();
        base.OnThemeChanged();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        ApplyColors();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ApplyColors();
        LayoutOctets();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutOctets();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyColors();
        LayoutOctets();
    }

    private void LayoutOctets()
    {
        if (_mode != IpAddressMode.IPv4)
        {
            if (_single is null)
            {
                return;
            }

            int h2 = _single.PreferredHeight;
            int pad = S(8);
            _single.SetBounds(pad, (Height - h2) / 2, Math.Max(0, Width - pad * 2), h2);
            return;
        }

        int inset = S(8);
        int dotW = S(7);
        int avail = Width - inset * 2 - dotW * 3;
        if (avail <= 0)
        {
            return;
        }

        int octetW = avail / 4;
        int h = _octets[0].PreferredHeight;
        int y = (Height - h) / 2;
        int x = inset;
        for (int i = 0; i < 4; i++)
        {
            _octets[i].SetBounds(x, y, octetW, h);
            x += octetW + dotW;
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        if (_mode == IpAddressMode.IPv4)
        {
            _octets[0].Focus();
        }
        else
        {
            _single.Focus();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var rect = new RectangleF(0, 0, Width, Height);
        float r = S((float)CornerRadius);
        Painter.FillShape(g, EffectiveFill, rect, r, CornerShape);

        Color border = !Enabled ? t.InputBorder
            : AnyFocused ? t.BorderFocused.Or(t.Accent)
            : IsHovered ? t.BorderHover : t.InputBorder;
        if (_borderStyle == InputBorderStyle.Box)
        {
            Painter.DrawShape(g, border, S(1f), rect, r, CornerShape);
        }
        else if (_borderStyle == InputBorderStyle.Underline)
        {
            using (var p = new Pen(border, 1f))
            {
                g.DrawLine(p, 0, Height - 1, Width, Height - 1);
            }
        }

        // dots between octets (IPv4 only)
        if (_mode != IpAddressMode.IPv4)
        {
            return;
        }

        int inset = S(8);
        int dotW = S(7);
        int avail = Width - inset * 2 - dotW * 3;
        if (avail <= 0)
        {
            return;
        }

        int octetW = avail / 4;
        int x = inset + octetW;
        using var dot = new SolidBrush(Enabled ? t.TextMuted : t.TextDisabled);
        for (int i = 0; i < 3; i++)
        {
            float cx = x + dotW / 2f - S(1);
            g.FillEllipse(dot, cx, Height / 2f + Font.Height / 3f, S(2), S(2));
            x += octetW + dotW;
        }
    }

    #endregion
}
