using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A small themed pill for counts or status labels (e.g. "3", "NEW", "LIVE"). Auto-sizes to its text and follows the
/// active theme. Set <see cref="Pill"/> for fully rounded ends or square-ish corners.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Text), nameof(Kind), nameof(Pill), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Text))]
[Description("Small themed status/count pill that auto-sizes to its text.")]
public class XBadge : XControl
{
    private BadgeKind _kind = BadgeKind.Accent;
    private bool _pill = true;

    public XBadge()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(44, 20);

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

    [Category("Appearance"), DefaultValue(BadgeKind.Accent)]
    public BadgeKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Fully rounded ends (pill) versus lightly rounded corners.")]
    public bool Pill
    {
        get => _pill;
        set
        {
            _pill = value;
            Invalidate();
        }
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        AutoResize();
    }

    private void AutoResize()
    {
        if (!IsHandleCreated && !DesignMode)
        {
            return;
        }

        using var g = CreateGraphics();
        var sz = TextRenderer.MeasureText(g, string.IsNullOrEmpty(Text) ? "0" : Text, Font);
        Size = new Size(sz.Width + S(14), sz.Height + S(6));
    }

    private (Color back, Color fore) Colors()
    {
        var t = Theme;
        return _kind switch
        {
            BadgeKind.Neutral => (t.SurfaceAlt, t.Text),
            BadgeKind.Success => (t.Success, Color.White),
            BadgeKind.Warning => (t.Warning, Color.Black),
            BadgeKind.Danger => (t.Danger, Color.White),
            _ => (t.Accent, t.AccentText.Or(Color.White)),
        };
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (back, fore) = Colors();
        var r = new RectangleF(0, 0, Width, Height);
        float radius = _pill ? Height / 2f : S(4f);
        Painter.FillShape(g, Enabled ? back : Theme.SurfaceAlt, r, radius, CornerShape);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), Enabled ? fore : Theme.TextDisabled,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }
}
