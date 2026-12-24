using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Shared base for check box and radio button.
/// </summary>
[ToolboxItem(false)]
public abstract class XCheckControlBase : XControl
{
    private bool _checked;
    private bool _autoSize = true;
    private int _boxSize = 18;
    private int _spacing = 8;
    private CheckPosition _position = CheckPosition.Left;
    private readonly StateColors _box;
    private readonly StateColors _boxBorder;
    private Color _mark;
    private Color _checkedFill;
    protected readonly AnimatedValue CheckProgress;

    protected XCheckControlBase()
    {
        _box = NewColors();
        _boxBorder = NewColors();
        CheckProgress = CreateAnimation();
        CheckProgress.Easing = Easing.EaseOutBack;
        Cursor = Cursors.Hand;
        base.AutoSize = true;
    }

    public event EventHandler? CheckedChanged;

    [Category("Appearance"), DefaultValue(false), Bindable(true)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public virtual bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }

            _checked = value;
            CheckProgress.AnimateTo(value ? 1 : 0, IsHandleCreated ? AnimationDuration + 60 : 0);
            OnCheckedChanged(EventArgs.Empty);
            Invalidate();
        }
    }

    protected virtual void OnCheckedChanged(EventArgs e) => CheckedChanged?.Invoke(this, e);

    [Category("Layout"), DefaultValue(true), Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override bool AutoSize
    {
        get => _autoSize;
        set
        {
            _autoSize = value;
            base.AutoSize = value;
            PerformAutoSize();
        }
    }

    [Category("Appearance"), DefaultValue(18)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int BoxSize
    {
        get => _boxSize;
        set
        {
            _boxSize = Math.Clamp(value, 8, 64);
            PerformAutoSize();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(8)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int TextSpacing
    {
        get => _spacing;
        set
        {
            _spacing = Math.Max(0, value);
            PerformAutoSize();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(CheckPosition.Left)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public CheckPosition CheckAlign
    {
        get => _position;
        set
        {
            _position = value;
            Invalidate();
        }
    }

    [Category("Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Description("Unchecked box fill per state.")]
    public StateColors BoxColors => _box;

    [Category("Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Description("Box border per state.")]
    public StateColors BoxBorderColors => _boxBorder;

    private bool ShouldSerializeBoxColors() => _box.IsCustomized;
    private bool ShouldSerializeBoxBorderColors() => _boxBorder.IsCustomized;
    private void ResetBoxColors() => _box.Reset();
    private void ResetBoxBorderColors() => _boxBorder.Reset();

    [Category("Colors"), Description("Fill when checked. Empty = accent.")]
    public Color CheckedColor
    {
        get => _checkedFill;
        set
        {
            _checkedFill = value;
            Invalidate();
        }
    }

    [Category("Colors"), Description("Check mark / dot color. Empty = accent text.")]
    public Color CheckMarkColor
    {
        get => _mark;
        set
        {
            _mark = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeCheckedColor() => !_checkedFill.IsEmpty;
    private bool ShouldSerializeCheckMarkColor() => !_mark.IsEmpty;
    private void ResetCheckedColor() => CheckedColor = Color.Empty;
    private void ResetCheckMarkColor() => CheckMarkColor = Color.Empty;

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), Localizable(true)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            PerformAutoSize();
        }
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        PerformAutoSize();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        CheckProgress.Snap(_checked ? 1 : 0);
        PerformAutoSize();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var ts = TextRenderer.MeasureText(Text ?? "", Font, Size.Empty, TextFormatFlags.SingleLine);
        int box = S(_boxSize);
        int w = box + (string.IsNullOrEmpty(Text) ? 0 : S(_spacing) + ts.Width) + Padding.Horizontal + 2;
        int h = Math.Max(box, ts.Height) + Padding.Vertical + S(4);
        return new Size(w, h);
    }

    private void PerformAutoSize()
    {
        if (_autoSize && IsHandleCreated)
        {
            Size = GetPreferredSize(Size.Empty);
        }
    }

    protected Color CheckedFill => _checkedFill.Or(Theme.Accent);
    protected Color MarkColor => _mark.Or(Theme.AccentText);

    protected Color BoxFill(VisualState s, float hover)
    {
        var t = Theme;
        var n = _box.Get(VisualState.Normal, t.InputBack, t.SurfaceHover, t.SurfacePressed, t.SurfaceAlt);
        if (s == VisualState.Disabled)
        {
            return _box.Get(s, t.InputBack, t.SurfaceHover, t.SurfacePressed, t.SurfaceAlt);
        }

        if (s == VisualState.Pressed)
        {
            return _box.Get(s, t.InputBack, t.SurfaceHover, t.SurfacePressed, t.SurfaceAlt);
        }

        return ColorUtil.Blend(n, _box.Get(VisualState.Hover, t.InputBack, t.SurfaceHover, t.SurfacePressed, t.SurfaceAlt), hover);
    }

    protected Color BoxBorder(VisualState s, float hover)
    {
        var t = Theme;
        if (s == VisualState.Disabled)
        {
            return _boxBorder.Get(s, t.Border, t.BorderHover, t.BorderHover, t.Border);
        }

        var n = _boxBorder.Get(VisualState.Normal, t.TextMuted, t.Text, t.Text, t.Border);
        return ColorUtil.Blend(n, _boxBorder.Get(VisualState.Hover, t.TextMuted, t.Text, t.Text, t.Border), hover);
    }

    protected (Rectangle box, Rectangle text) LayoutParts()
    {
        int box = S(_boxSize);
        var c = Rectangle.FromLTRB(Padding.Left, Padding.Top, Width - Padding.Right, Height - Padding.Bottom);
        int by = c.Top + (c.Height - box) / 2;
        if (_position == CheckPosition.Left)
        {
            return (new Rectangle(c.Left + 1, by, box, box), Rectangle.FromLTRB(c.Left + box + S(_spacing), c.Top, c.Right, c.Bottom));
        }

        return (new Rectangle(c.Right - box - 1, by, box, box), Rectangle.FromLTRB(c.Left, c.Top, c.Right - box - S(_spacing), c.Bottom));
    }

    protected void PaintText(Graphics g, Rectangle r)
    {
        if (string.IsNullOrEmpty(Text))
        {
            return;
        }

        var color = Enabled ? ForeColor.Or(Theme.Text) : Theme.TextDisabled;
        TextRenderer.DrawText(
            g,
            Text,
            Font,
            r,
            color,
            TextFormatFlags.VerticalCenter
                | TextFormatFlags.Left
                | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.HidePrefix);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }
    }

    protected override bool ProcessMnemonic(char charCode)
    {
        if (CanSelect && IsMnemonic(charCode, Text))
        {
            Focus();
            OnClick(EventArgs.Empty);
            return true;
        }

        return base.ProcessMnemonic(charCode);
    }
}
