using System.ComponentModel;

namespace XUI.Controls;

/// <summary>
/// An icon button: a square, icon-only <see cref="XButton"/> that shows a glyph (or image) with an embedded
/// tooltip. Pick the glyph from the drop-down in the property grid. Great for toolbars and title-bar actions.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Glyph))]
[Description("Square icon button showing an icon-font glyph (or image), with an embedded tooltip.")]
public class XGlyphButton : XButton
{
    public XGlyphButton()
    {
        Size = new Size(36, 36);
        Style = ButtonStyle.Subtle;
        CornerRadius = 6;
        ImageSize = new Size(18, 18);
    }

    protected override Size DefaultSize => new(36, 36);

    [Category("Appearance"), DefaultValue(false), Description("Draw as a circle (corner radius follows the height).")]
    public bool Circular
    {
        get => _circular;
        set
        {
            _circular = value;
            CornerRadius = value ? Math.Max(Width, Height) : 6;
            Invalidate();
        }
    }

    private bool _circular;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_circular)
        {
            CornerRadius = Math.Max(Width, Height);
        }
    }
}
