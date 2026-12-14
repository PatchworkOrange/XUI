using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using XUI.Drawing;

namespace XUI.Controls;

/// <summary>
/// A themed tag/chip: a rounded label with optional close (×) button, useful for filter tags, selected items and
/// token input. Auto-sizes to its text; raises <see cref="CloseClicked"/> when the × is pressed. Follows the theme.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Text), nameof(Closable), nameof(Outlined), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Text)), DefaultEvent(nameof(CloseClicked))]
[Description("Themed tag/chip with an optional close button; auto-sizes to its text.")]
public class XChip : XControl
{
    private bool _closable = true;
    private bool _hoverClose;
    private bool _outlined;

    public XChip()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        AnimationDuration = 0;
        Cursor = Cursors.Default;
    }

    protected override Size DefaultSize => new(80, 26);

    public event EventHandler? CloseClicked;

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always)]
    [Category("Appearance"), Localizable(true)]
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            AutoResize();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Show the × close button.")]
    public bool Closable
    {
        get => _closable;
        set
        {
            _closable = value;
            AutoResize();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Outlined (border only) instead of a filled chip.")]
    public bool Outlined
    {
        get => _outlined;
        set
        {
            _outlined = value;
            Invalidate();
        }
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        AutoResize();
    }

    private int CloseSize => S(14);
    private Rectangle CloseRect => _closable
        ? new Rectangle(Width - CloseSize - S(8), (Height - CloseSize) / 2, CloseSize, CloseSize)
        : Rectangle.Empty;

    private void AutoResize()
    {
        if (!IsHandleCreated && !DesignMode)
        {
            return;
        }

        using var g = CreateGraphics();
        var sz = TextRenderer.MeasureText(g, string.IsNullOrEmpty(Text) ? "chip" : Text, Font);
        int w = sz.Width + S(20) + (_closable ? CloseSize + S(6) : 0);
        Size = new Size(w, Math.Max(sz.Height + S(8), S(24)));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool over = _closable && CloseRect.Contains(e.Location);
        if (over != _hoverClose)
        {
            _hoverClose = over;
            Cursor = over ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverClose)
        {
            _hoverClose = false;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_closable && CloseRect.Contains(e.Location))
        {
            CloseClicked?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var r = new RectangleF(0, 0, Width - 1, Height - 1);
        float radius = Height / 2f;
        Color fill = _outlined ? Color.Transparent : t.SurfaceAlt;
        if (!_outlined)
        {
            Painter.FillShape(g, Enabled ? fill : t.Surface, r, radius, CornerShape);
        }

        Painter.DrawShape(g, Enabled ? t.Border : t.InputBorder, S(1f), r, radius, CornerShape);

        var textRect = new Rectangle(S(10), 0, Width - S(10) - (_closable ? CloseSize + S(12) : S(10)), Height);
        TextRenderer.DrawText(g, Text, Font, textRect, Enabled ? t.Text : t.TextDisabled,
            TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPadding);

        if (_closable)
        {
            var cr = CloseRect;
            if (_hoverClose)
            {
                using var hb = new SolidBrush(t.Danger);
                g.FillEllipse(hb, cr);
            }

            Color x = _hoverClose ? Color.White : (Enabled ? t.TextMuted : t.TextDisabled);
            using var pen = new Pen(x, S(1.4f));
            int p = S(4);
            g.DrawLine(pen, cr.Left + p, cr.Top + p, cr.Right - p, cr.Bottom - p);
            g.DrawLine(pen, cr.Right - p, cr.Top + p, cr.Left + p, cr.Bottom - p);
        }
    }
}
