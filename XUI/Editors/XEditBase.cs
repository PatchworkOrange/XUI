using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Editors;

/// <summary>
/// Base for text-style editors: themed rounded frame (1px border that changes color on focus), an inner native text box,
/// and an optional button area on the right (drop-down, spin, clear...). Derived editors draw their buttons.
/// </summary>
[ToolboxItem(false)]
public abstract partial class XEditBase : XControl
{
    protected readonly TextBoxBase Box;
    private int _radius = 4;
    private int _borderWidth = 1;
    private readonly StateColors _borderColors;
    private Color _fill;
    private Color _textColor;
    private Color _buttonColor;
    private bool _readOnly;
    private int _hotButton = -1;
    private int _pressedButton = -1;

    protected XEditBase()
    {
        _borderColors = NewColors();
        Box = CreateBox();
        Box.BorderStyle = BorderStyle.None;
        Box.Visible = UsesTextBox;
        Box.GotFocus += (_, _) =>
        {
            Invalidate();
            OnBoxFocusChanged(true);
        };
        Box.LostFocus += (_, _) =>
        {
            Invalidate();
            OnBoxFocusChanged(false);
        };
        Box.KeyDown += (_, e) => OnBoxKeyDown(e);
        Box.KeyPress += (_, e) => OnBoxKeyPress(e);
        Box.MouseWheel += (_, e) => OnBoxWheel(e);
        Box.TextChanged += (_, _) => OnBoxTextChanged();
        Box.MouseEnter += (_, _) => OnMouseEnter(EventArgs.Empty);
        Box.MouseLeave += (_, _) =>
        {
            if (!ClientRectangle.Contains(PointToClient(MousePosition)))
            {
                OnMouseLeave(EventArgs.Empty);
            }
        };
        Controls.Add(Box);
        SetStyle(ControlStyles.Selectable, true);
        Cursor = Cursors.IBeam;
        AnimationDuration = 120;
        ApplyColors();
    }

    protected override Size DefaultSize => new(180, 34);

    /// <summary>
    /// The inner text box (TextBox or MaskedTextBox).
    /// </summary>
    protected virtual TextBoxBase CreateBox() => new TextBox();

    #region Properties

    [Category("Appearance"), DefaultValue(4)]
    public override int CornerRadius
    {
        get => _radius;
        set
        {
            _radius = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(1)]
    public int BorderWidth
    {
        get => _borderWidth;
        set
        {
            _borderWidth = Math.Max(0, value);
            LayoutBox();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public virtual bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            Box.ReadOnly = value || !AllowTextEdit;
            ApplyColors();
        }
    }

    [Category("Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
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

    [Category("Colors"), Description("Glyph color of the editor buttons.")]
    public Color ButtonColor
    {
        get => _buttonColor;
        set
        {
            _buttonColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeFillColor() => !_fill.IsEmpty;
    private bool ShouldSerializeTextColor() => !_textColor.IsEmpty;
    private bool ShouldSerializeButtonColor() => !_buttonColor.IsEmpty;
    private void ResetFillColor() => FillColor = Color.Empty;
    private void ResetTextColor() => TextColor = Color.Empty;
    private void ResetButtonColor() => ButtonColor = Color.Empty;

    /// <summary>
    /// The displayed text (the inner box). Editors with a typed value override this to parse on set.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => Box.Text;
        set => Box.Text = value;
    }

    /// <summary>
    /// Whether the user may type into the text area (false = pick-only editor).
    /// </summary>
    protected virtual bool AllowTextEdit => true;

    #endregion

    #region Buttons (derived editors describe them)

    /// <summary>
    /// Number of buttons on the right side.
    /// </summary>
    protected virtual int ButtonCount => 0;

    protected virtual int ButtonWidth => S(26);

    protected virtual void PaintButton(Graphics g, int index, Rectangle bounds, Color glyph, bool hot, bool pressed)
    {
    }

    protected virtual void OnButtonClick(int index)
    {
    }

    /// <summary>
    /// Mouse down on a button (before click). Return true to start a vertical drag (spin scrubbing).
    /// </summary>
    protected virtual bool OnButtonDown(int index, Point p) => false;

    protected virtual void OnButtonDrag(int index, int deltaY)
    {
    }

    protected Rectangle ButtonBounds(int index)
    {
        int bw = ButtonWidth;
        int b = S(_borderWidth);
        int right = Width - b - S(2);
        return new Rectangle(right - (ButtonCount - index) * bw, b + S(2), bw, Height - b * 2 - S(4));
    }

    private int HitButton(Point p)
    {
        for (int i = 0; i < ButtonCount; i++)
        {
            if (ButtonBounds(i).Contains(p))
            {
                return i;
            }
        }

        return -1;
    }

    #endregion

    #region Layout & colors

    protected Color EffectiveFill => _fill.Or(Theme.InputBack);

    protected Color EffectiveText => Enabled ? _textColor.Or(Theme.Text) : Theme.TextDisabled;
    protected Color GlyphColor => Enabled ? _buttonColor.Or(Theme.TextMuted) : Theme.TextDisabled;

    /// <summary>
    /// Space reserved at the left of the text (icons, swatches).
    /// </summary>
    protected virtual int LeadingWidth => 0;

    protected void ApplyColors()
    {
        Box.BackColor = EffectiveFill;
        Box.ForeColor = EffectiveText;
        Box.ReadOnly = _readOnly || !AllowTextEdit;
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
        Box.Font = Font;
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
        LayoutBox();
    }

    protected void LayoutBox()
    {
        int pad = S(8) + S(_borderWidth);
        int left = pad + LeadingWidth;
        int right = pad + ButtonCount * ButtonWidth;
        int h = Box is TextBox tb ? tb.PreferredHeight : Font.Height + S(4);
        Box.Bounds = new Rectangle(left, (Height - h) / 2, Math.Max(1, Width - left - right), h);
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        bool focus = Box.Focused || ContainsFocus || IsDropDownOpen;
        float h = HoverProgress.Value;
        var normal = _borderColors.Get(VisualState.Normal, t.InputBorder, t.BorderHover, t.BorderFocused, t.Border);
        var hover = _borderColors.Get(VisualState.Hover, t.InputBorder, t.BorderHover, t.BorderFocused, t.Border);
        var border = !Enabled ? _borderColors.Get(VisualState.Disabled, t.InputBorder, t.BorderHover, t.BorderFocused, t.Border)
            : focus ? _borderColors.Get(VisualState.Focused, t.InputBorder, t.BorderHover, t.BorderFocused, t.Border, t.BorderFocused)
            : ColorUtil.Blend(normal, hover, h);
        var r = new RectangleF(0, 0, Width, Height);
        float radius = S((float)_radius);
        Painter.FillShape(g, EffectiveFill, r, radius, CornerShape);
        Painter.DrawShape(g, border, S((float)_borderWidth), r, radius, CornerShape);

        PaintLeading(g, new Rectangle(S(8) + S(_borderWidth), 0, LeadingWidth, Height));
        for (int i = 0; i < ButtonCount; i++)
        {
            var br = ButtonBounds(i);
            bool hot = i == _hotButton && Enabled;
            bool pressed = i == _pressedButton && hot;
            if (hot || pressed)
            {
                Painter.FillShape(g, pressed ? t.SurfacePressed : ColorUtil.WithAlpha(t.Text, 22), br, S(3f), CornerShape);
            }

            PaintButton(g, i, br, hot ? t.Text : GlyphColor, hot, pressed);
        }

        PaintOverlay(g);
    }

    protected virtual void PaintLeading(Graphics g, Rectangle r)
    {
    }

    protected virtual void PaintOverlay(Graphics g)
    {
    }

    #endregion

    #region Input

    private Point _dragStart;

    private bool _dragging;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_pressedButton >= 0 && _dragging)
        {
            OnButtonDrag(_pressedButton, e.Y - _dragStart.Y);
            return;
        }

        int hit = HitButton(e.Location);
        Cursor = hit >= 0 ? Cursors.Default : AllowTextEdit && !_readOnly ? Cursors.IBeam : Cursors.Default;
        if (hit != _hotButton)
        {
            _hotButton = hit;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hotButton != -1)
        {
            _hotButton = -1;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        int hit = HitButton(e.Location);
        if (hit >= 0 && Enabled && !_readOnly)
        {
            _pressedButton = hit;
            _dragStart = e.Location;
            _dragging = OnButtonDown(hit, e.Location);
            Invalidate();
            return;
        }

        if (!UsesTextBox)
        {
            Focus();
            OnBodyClick(e.Location);
        }
        else if (!AllowTextEdit || _readOnly)
        {
            OnBodyClick(e.Location);
        }
        else
        {
            Box.Focus();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int pressed = _pressedButton;
        bool dragged = _dragging && Math.Abs(e.Y - _dragStart.Y) > SystemInformation.DragSize.Height;
        _pressedButton = -1;
        _dragging = false;
        Invalidate();
        if (pressed >= 0 && !dragged && ButtonBounds(pressed).Contains(e.Location))
        {
            OnButtonClick(pressed);
        }
    }

    /// <summary>
    /// Click on the body of a non-editable editor (e.g. open the drop-down).
    /// </summary>
    protected virtual void OnBodyClick(Point p)
    {
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        if (UsesTextBox)
        {
            Box.Focus();
        }
        else
        {
            Invalidate();
        }
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    /// <summary>
    /// False for editors that paint their own content (time picker, rating) instead of a text box.
    /// </summary>
    protected virtual bool UsesTextBox => true;

    protected virtual void OnBoxFocusChanged(bool focused)
    {
    }

    protected virtual void OnBoxKeyDown(KeyEventArgs e) => OnKeyDown(e);
    protected virtual void OnBoxKeyPress(KeyPressEventArgs e) => OnKeyPress(e);

    protected virtual void OnBoxWheel(MouseEventArgs e)
    {
    }

    protected virtual void OnBoxTextChanged()
    {
    }

    /// <summary>
    /// Sets the inner text without raising the editor's text-parsing logic.
    /// </summary>
    protected void SetBoxText(string text)
    {
        _settingText = true;
        try
        {
            Box.Text = text;
        }
        finally
        {
            _settingText = false;
        }
    }

    protected bool IsSettingText => _settingText;

    private bool _settingText;

    #endregion

    #region Popup

    private PopupHost? _popup;

    [Browsable(false)]
    public bool IsDropDownOpen => _popup is { Visible: true };

    /// <summary>
    /// Content of the drop-down. Return null for editors without one.
    /// </summary>
    protected virtual Control? CreatePopupContent() => null;

    protected virtual void OnPopupClosed()
    {
    }

    public void ShowDropDown()
    {
        if (IsDropDownOpen || !Enabled || _readOnly)
        {
            return;
        }

        var content = CreatePopupContent();
        if (content == null)
        {
            return;
        }

        _popup = new PopupHost(content);
        _popup.Closed += (_, _) =>
        {
            var p = _popup;
            _popup = null;
            Invalidate();
            OnPopupClosed();
            BeginInvoke(() =>
            {
                p?.Dispose();
                if (Visible && Enabled)
                {
                    Box.Focus();
                }
            });
        };
        var screen = Screen.FromControl(this).WorkingArea;
        var below = PointToScreen(new Point(0, Height + S(2)));
        var loc = below.Y + content.Height > screen.Bottom ? new Point(0, -content.Height - S(2)) : new Point(0, Height + S(2));
        _popup.Show(this, loc);
        Invalidate();
    }

    public void CloseDropDown() => _popup?.Close(ToolStripDropDownCloseReason.CloseCalled);

    protected void ToggleDropDown()
    {
        if (IsDropDownOpen)
        {
            CloseDropDown();
        }
        else
        {
            ShowDropDown();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if ((keyData == (Keys.Alt | Keys.Down) || keyData == Keys.F4) && CreatesPopup)
        {
            ToggleDropDown();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected virtual bool CreatesPopup => false;

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _popup?.Dispose();
        }

        base.Dispose(disposing);
    }
}
