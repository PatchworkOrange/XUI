using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using XUI.Drawing;
using XUI.Native;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed text box: rounded border that changes color on hover/focus, placeholder text,
/// optional leading icon and clear button. Wraps a native TextBox for full editing behaviour.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(TextChanged)), DefaultProperty(nameof(Text))]
[Designer("XUI.Design.XTextBoxDesigner, XUI")]
// OOP-designer: use default designer so the control is addable in VS 2026
[Description("Themed text box with placeholder, icon, clear button and focus-colored border.")]
public class XTextBox : XControl, Editors.ISpellCheckTarget
{
    private readonly TextBox _box;
    private int _borderWidth = 1;
    private InputBorderStyle _borderStyle = InputBorderStyle.Box;
    private readonly StateColors _borderColors;
    private Color _fill;
    private Color _textColor;
    private Color _placeholderColor;
    private Image? _icon;
    private bool _clearButton;
    private bool _hoverClear;
    private string _placeholder = "";

    public XTextBox()
    {
        _borderColors = NewColors();
        _box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Location = new Point(8, 8)
        };
        _box.TextChanged += (_, _) =>
        {
            OnTextChanged(EventArgs.Empty);
            Invalidate();
        };
        _box.GotFocus += (_, _) => Invalidate();
        _box.LostFocus += (_, _) => Invalidate();
        _box.MouseEnter += (_, _) => OnMouseEnter(EventArgs.Empty);
        _box.MouseLeave += (_, _) =>
        {
            if (!ClientRectangle.Contains(PointToClient(MousePosition)))
            {
                OnMouseLeave(EventArgs.Empty);
            }
        };
        _box.KeyDown += (_, e) => OnKeyDown(e);
        _box.KeyPress += (_, e) => OnKeyPress(e);
        _box.KeyUp += (_, e) => OnKeyUp(e);
        Controls.Add(_box);
        ThemedScrollBars.Attach(_box); // multiline: themed bars instead of the native gray ones
        Cursor = Cursors.IBeam;
        SetStyle(ControlStyles.Selectable, true);
        ApplyColors();
    }

    protected override Size DefaultSize => new(200, 34);

    /// <summary>
    /// The inner native TextBox, for anything not surfaced here.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextBox InnerTextBox => _box;

    TextBoxBase Editors.ISpellCheckTarget.SpellCheckBox => _box;

    #region Properties

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), Localizable(true), Bindable(true)]
    [AllowNull]
    public override string Text
    {
        get => _box.Text;
        set => _box.Text = value;
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Hint shown when empty.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string PlaceholderText
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? "";
            _box.PlaceholderText = _placeholder;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool Multiline
    {
        get => _box.Multiline;
        set
        {
            _box.Multiline = value;
            _box.AcceptsReturn = value;
            LayoutBox();
        }
    }

    /// <summary>Multiline word wrap (passthrough to the inner box).</summary>
    [Category("Appearance"), DefaultValue(true)]
    public bool WordWrap { get => _box.WordWrap; set => _box.WordWrap = value; }

    /// <summary>Multiline lines (passthrough to the inner box).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string[] Lines { get => _box.Lines; set => _box.Lines = value; }

    [Category("Behavior"), DefaultValue(false)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool ReadOnly
    {
        get => _box.ReadOnly;
        set
        {
            _box.ReadOnly = value;
            ApplyColors();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool UseSystemPasswordChar
    {
        get => _box.UseSystemPasswordChar;
        set => _box.UseSystemPasswordChar = value;
    }

    [Category("Behavior"), DefaultValue('\0')]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public char PasswordChar
    {
        get => _box.PasswordChar;
        set => _box.PasswordChar = value;
    }

    [Category("Behavior"), DefaultValue(32767)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int MaxLength
    {
        get => _box.MaxLength;
        set => _box.MaxLength = value;
    }

    [Category("Appearance"), DefaultValue(HorizontalAlignment.Left)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public HorizontalAlignment TextAlign
    {
        get => _box.TextAlign;
        set => _box.TextAlign = value;
    }

    [Category("Behavior"), DefaultValue(ScrollBars.None)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public ScrollBars ScrollBars
    {
        get => _box.ScrollBars;
        set => _box.ScrollBars = value;
    }

    [Category("Behavior"), DefaultValue(CharacterCasing.Normal)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public CharacterCasing CharacterCasing
    {
        get => _box.CharacterCasing;
        set => _box.CharacterCasing = value;
    }

    [Category("Appearance"), DefaultValue(4)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override int CornerRadius
    {
        get => base.CornerRadius;
        set => base.CornerRadius = value;
    }

    [Category("Appearance"), DefaultValue(1)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int BorderWidth
    {
        get => _borderWidth;
        set
        {
            _borderWidth = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(InputBorderStyle.Box)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public InputBorderStyle BorderMode
    {
        get => _borderStyle;
        set
        {
            _borderStyle = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(null), Description("16px icon at the left.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Image? Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            LayoutBox();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Shows an × button that clears the text.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool ShowClearButton
    {
        get => _clearButton;
        set
        {
            _clearButton = value;
            LayoutBox();
            Invalidate();
        }
    }

    [Category("Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Description("Border color per state (Focused used while editing).")]
    public StateColors BorderColors => _borderColors;

    private bool ShouldSerializeBorderColors() => _borderColors.IsCustomized;
    private void ResetBorderColors() => _borderColors.Reset();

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

    [Category("Colors")]
    public Color PlaceholderColor
    {
        get => _placeholderColor;
        set
        {
            _placeholderColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeFillColor() => !_fill.IsEmpty;
    private bool ShouldSerializeTextColor() => !_textColor.IsEmpty;
    private bool ShouldSerializePlaceholderColor() => !_placeholderColor.IsEmpty;
    private void ResetFillColor() => FillColor = Color.Empty;
    private void ResetTextColor() => TextColor = Color.Empty;
    private void ResetPlaceholderColor() => PlaceholderColor = Color.Empty;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionStart
    {
        get => _box.SelectionStart;
        set => _box.SelectionStart = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionLength
    {
        get => _box.SelectionLength;
        set => _box.SelectionLength = value;
    }

    public void SelectAll() => _box.SelectAll();
    public void Clear() => _box.Clear();
    public void AppendText(string text) => _box.AppendText(text);

    #endregion

    private Color EffectiveFill => _fill.Or(Theme.InputBack);

    private void ApplyColors()
    {
        _box.BackColor = EffectiveFill;
        _box.ForeColor = Enabled ? _textColor.Or(Theme.Text) : Theme.TextDisabled;
        if (_box.IsHandleCreated)
        {
            NativeMethods.SetWindowTheme(_box.Handle, Theme.IsDark ? "DarkMode_Explorer" : "Explorer", null);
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
        _box.Font = Font;
        LayoutBox();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutBox();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyColors();
        LayoutBox();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _box.Focus();
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        _box.Focus();
    }

    private Rectangle ClearRect => _clearButton ? new Rectangle(Width - S(28), (Height - S(20)) / 2, S(20), S(20)) : Rectangle.Empty;

    private void LayoutBox()
    {
        int pad = S(8) + S(_borderWidth);
        int left = pad + (_icon != null ? S(22) : 0);
        int right = pad + (_clearButton ? S(24) : 0);
        if (_box.Multiline)
        {
            _box.Bounds = Rectangle.FromLTRB(left, pad, Math.Max(left + 1, Width - right), Math.Max(pad + 1, Height - pad));
        }
        else
        {
            int h = _box.PreferredHeight;
            _box.Bounds = new Rectangle(left, (Height - h) / 2, Math.Max(1, Width - left - right), h);
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        bool focus = _box.Focused;
        float h = HoverProgress.Value;
        var normal = _borderColors.Get(VisualState.Normal, t.InputBorder, t.BorderHover, t.BorderFocused, t.Border);
        var hover = _borderColors.Get(VisualState.Hover, t.InputBorder, t.BorderHover, t.BorderFocused, t.Border);
        var border = !Enabled ? _borderColors.Get(VisualState.Disabled, t.InputBorder, t.BorderHover, t.BorderFocused, t.Border)
            : focus ? _borderColors.Get(VisualState.Focused, t.InputBorder, t.BorderHover, t.BorderFocused, t.Border, t.BorderFocused)
            : ColorUtil.Blend(normal, hover, h);
        var r = new RectangleF(0, 0, Width, Height);
        float radius = S((float)CornerRadius);
        Painter.FillShape(g, EffectiveFill, r, radius, CornerShape);
        switch (_borderStyle)
        {
            case InputBorderStyle.Box:
                Painter.DrawShape(g, border, S((float)_borderWidth), r, radius, CornerShape);
                break;
            case InputBorderStyle.Underline:
                Painter.FillShape(
                    g,
                    border,
                    new RectangleF(0, Height - Painter.BorderPixel, Width, Painter.BorderPixel),
                    0,
                    CornerShape.Rectangle);
                break;
        }

        if (_icon != null)
        {
            int s = S(16);
            Painter.DrawImage(g, _icon, new Rectangle(S(8) + S(_borderWidth), (Height - s) / 2, s, s), Enabled);
        }

        // Placeholder: the native TextBox cue banner (drawn by the child control itself, so it is never covered).
        if (_clearButton && _box.TextLength > 0)
        {
            var cr = ClearRect;
            if (_hoverClear)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 30), cr, cr.Width / 2f, CornerShape.Rounded);
            }

            Painter.CloseGlyph(g, t.TextMuted, cr, S(8f), S(1.2f));
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool hc = _clearButton && ClearRect.Contains(e.Location);
        Cursor = hc ? Cursors.Hand : Cursors.IBeam;
        if (hc != _hoverClear)
        {
            _hoverClear = hc;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_clearButton && ClearRect.Contains(e.Location) && _box.TextLength > 0)
        {
            _box.Clear();
            _box.Focus();
        }
    }
}
