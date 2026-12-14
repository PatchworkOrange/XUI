using System.ComponentModel;

namespace XUI.Theming;

/// <summary>
/// A complete color/typography palette. Every control reads its defaults from the current theme;
/// any color set explicitly on a control overrides the theme for that control only.
/// Create custom themes with <see cref="Clone"/> and register them with <see cref="ThemeManager.Register"/>.
/// </summary>
[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class XTheme
{
    public string Name { get; set; } = "Custom";

    public bool IsDark
 { get; set; }

    public string FontFamily { get; set; } = "Segoe UI";
    public float FontSize { get; set; } = 9f;

    // Surfaces
    public Color Window
 { get; set; }

    public Color Surface
 { get; set; }

    public Color SurfaceHover
 { get; set; }

    public Color SurfacePressed
 { get; set; }

    public Color SurfaceAlt
 { get; set; }

    // Borders
    public Color Border
 { get; set; }

    public Color BorderHover
 { get; set; }

    public Color BorderFocused
 { get; set; }

    // Text
    public Color Text
 { get; set; }

    public Color TextMuted
 { get; set; }

    public Color TextDisabled
 { get; set; }

    // Accent
    public Color Accent
 { get; set; }

    public Color AccentHover
 { get; set; }

    public Color AccentPressed
 { get; set; }

    public Color AccentText
 { get; set; }

    /// <summary>
    /// Optional second accent color; when set, accent fills render as a gradient.
    /// </summary>
    public Color AccentGradientEnd { get; set; } = Color.Empty;

    // Semantic
    public Color Danger
 { get; set; }

    public Color Success
 { get; set; }

    public Color Warning
 { get; set; }

    // Inputs
    public Color InputBack
 { get; set; }

    public Color InputBorder
 { get; set; }

    public Color Selection
 { get; set; }

    public Color SelectionText
 { get; set; }

    // Window chrome
    public Color TitleBarBack
 { get; set; }

    public Color TitleBarBackEnd { get; set; } = Color.Empty;

    public Color TitleBarBackInactive
 { get; set; }

    public Color TitleBarText
 { get; set; }

    public Color TitleBarTextInactive
 { get; set; }

    public Color CaptionButtonHover
 { get; set; }

    public Color CaptionButtonPressed
 { get; set; }

    public Color CloseButtonHover { get; set; } = Color.FromArgb(196, 43, 28);
    public Color CloseButtonHoverText { get; set; } = Color.White;

    public Color FormBorder
 { get; set; }

    public Color FormBorderInactive
 { get; set; }

    // Menus / tool strips
    public Color MenuBack
 { get; set; }

    public Color MenuHover
 { get; set; }

    public Color MenuBorder
 { get; set; }

    public Color MenuSeparator
 { get; set; }

    // Tabs
    public Color TabStripBack
 { get; set; }

    public Color TabHover
 { get; set; }

    public Color TabSelected
 { get; set; }

    public Color TabSelectedText
 { get; set; }

    // Ribbon
    public Color RibbonTabStripBack
 { get; set; }

    public Color RibbonBack
 { get; set; }

    public Color RibbonGroupSeparator
 { get; set; }

    public Color RibbonGroupCaption
 { get; set; }

    public Color RibbonAppButton
 { get; set; }

    public Color RibbonAppButtonText { get; set; } = Color.White;

    // Scroll/track
    public Color Track
 { get; set; }

    /// <summary>
    /// Code editor syntax colors. Null = Visual Studio dark/light palette by brightness.
    /// </summary>
    public XUI.Syntax.SyntaxPalette? Syntax
 { get; set; }

    public Font CreateFont(float? size = null, FontStyle style = FontStyle.Regular)
    {
        try
        {
            return new Font(FontFamily, size ?? FontSize, style);
        }
        catch (ArgumentException)
        {
            return new Font("Segoe UI", size ?? FontSize, style);
        }
    }

    public XTheme Clone(string? newName = null)
    {
        var t = (XTheme)MemberwiseClone();
        if (newName != null)
        {
            t.Name = newName;
        }

        return t;
    }

    /// <summary>
    /// Returns a copy with the accent family re-derived from <paramref name="accent"/>.
    /// </summary>
    public XTheme WithAccent(Color accent, string? newName = null)
    {
        var t = Clone(newName ?? Name);
        t.Accent = accent;
        t.AccentHover = IsDark ? ColorUtil.Lighten(accent, 0.12f) : ColorUtil.Darken(accent, 0.08f);
        t.AccentPressed = IsDark ? ColorUtil.Darken(accent, 0.12f) : ColorUtil.Darken(accent, 0.18f);
        t.AccentText = ColorUtil.Luminance(accent) > 0.55 ? Color.Black : Color.White;
        t.BorderFocused = accent;
        t.Selection = accent;
        t.RibbonAppButton = accent;
        return t;
    }

    public override string ToString() => Name;
}
