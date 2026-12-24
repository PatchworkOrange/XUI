using XUI.Theming;

namespace XUI.Controls;

internal sealed class XColorTable : ProfessionalColorTable
{
    private static XTheme T => ThemeManager.Current;

    public XColorTable()
    {
        UseSystemColors = false;
    }

    public override Color MenuItemSelected => T.MenuHover;
    public override Color MenuItemBorder => Color.Transparent;
    public override Color MenuBorder => T.MenuBorder;
    public override Color ToolStripDropDownBackground => T.MenuBack;
    public override Color ImageMarginGradientBegin => T.MenuBack;
    public override Color ImageMarginGradientMiddle => T.MenuBack;
    public override Color ImageMarginGradientEnd => T.MenuBack;
    public override Color SeparatorDark => T.MenuSeparator;
    public override Color SeparatorLight => Color.Transparent;
    public override Color ToolStripBorder => Color.Transparent;
    public override Color MenuStripGradientBegin => T.Window;
    public override Color MenuStripGradientEnd => T.Window;
    public override Color ToolStripGradientBegin => T.Window;
    public override Color ToolStripGradientMiddle => T.Window;
    public override Color ToolStripGradientEnd => T.Window;
    public override Color StatusStripGradientBegin => T.TitleBarBack;
    public override Color StatusStripGradientEnd => T.TitleBarBack;
    public override Color ButtonSelectedHighlight => T.MenuHover;
    public override Color ButtonSelectedGradientBegin => T.MenuHover;
    public override Color ButtonSelectedGradientMiddle => T.MenuHover;
    public override Color ButtonSelectedGradientEnd => T.MenuHover;
    public override Color ButtonPressedGradientBegin => T.SurfacePressed;
    public override Color ButtonPressedGradientMiddle => T.SurfacePressed;
    public override Color ButtonPressedGradientEnd => T.SurfacePressed;
    public override Color CheckBackground => ColorUtil.WithAlpha(T.Accent, 60);
    public override Color CheckSelectedBackground => ColorUtil.WithAlpha(T.Accent, 90);
    public override Color MenuItemPressedGradientBegin => T.MenuBack;
    public override Color MenuItemPressedGradientEnd => T.MenuBack;
}
