using XUI.Syntax;

namespace XUI.Theming;

/// <summary>
/// Builds a complete theme from a few colors: a background, an accent, and optionally a text color and a second
/// accent (gradient). Every derived color is contrast-checked, and the syntax palette is spread around the accent's
/// hue at a readable lightness.
/// </summary>
public static class ThemeGenerator
{
    public static XTheme Generate(
        string name,
        Color background,
        Color accent,
        Color? text = null,
        Color? accentEnd = null,
        bool accentTitleBar = false)
    {
        background = Color.FromArgb(255, background);
        accent = Color.FromArgb(255, accent);
        bool dark = ThemeContrast.RelativeLuminance(background) < 0.18;
        Color Mix(Color a, Color b, float t) => ColorUtil.Blend(a, b, t);
        var fg = text.HasValue
            ? Color.FromArgb(255, text.Value)
            : dark ? Mix(Color.White, background, 0.08f) : Mix(Color.Black, background, 0.12f);
        var surface = dark ? Mix(background, fg, 0.05f) : Mix(background, Color.White, 0.6f);
        var border = Mix(surface, fg, 0.18f);
        var accentText = ThemeContrast.BestTextOn(accent);
        var titleBack = accentTitleBar ? accent : dark ? Mix(background, Color.Black, 0.3f) : Mix(background, fg, 0.05f);
        var titleText = accentTitleBar ? accentText : fg;
        var tabStrip = dark ? Mix(background, Color.Black, 0.3f) : Mix(background, fg, 0.05f);
        var t = new XTheme
        {
            Name = name,
            IsDark = dark,
            Window = background,
            Surface = surface,
            SurfaceHover = Mix(surface, fg, 0.06f),
            SurfacePressed = dark ? Mix(background, Color.Black, 0.15f) : Mix(surface, fg, 0.1f),
            SurfaceAlt = Mix(background, surface, 0.5f),
            Border = border,
            BorderHover = Mix(surface, fg, 0.30f),
            BorderFocused = accent,
            Text = fg,
            TextMuted = Mix(fg, surface, 0.35f),
            TextDisabled = Mix(fg, surface, 0.6f),
            Accent = accent,
            AccentHover = dark ? ColorUtil.Lighten(accent, 0.12f) : ColorUtil.Darken(accent, 0.08f),
            AccentPressed = ColorUtil.Darken(accent, 0.15f),
            AccentText = accentText,
            AccentGradientEnd = accentEnd.HasValue ? Color.FromArgb(255, accentEnd.Value) : Color.Empty,
            Danger = dark ? ColorUtil.Hex("FF6B6B") : ColorUtil.Hex("C42B1C"),
            Success = dark ? ColorUtil.Hex("4ADE80") : ColorUtil.Hex("0F7B0F"),
            Warning = dark ? ColorUtil.Hex("FBBF24") : ColorUtil.Hex("9D5D00"),
            InputBack = dark ? Mix(background, Color.Black, 0.2f) : Color.White,
            InputBorder = Mix(dark ? Mix(background, Color.Black, 0.2f) : Color.White, fg, 0.22f),
            Selection = accent,
            SelectionText = accentText,
            TitleBarBack = titleBack,
            TitleBarBackEnd = accentTitleBar && accentEnd.HasValue ? Color.FromArgb(255, accentEnd.Value) : Color.Empty,
            TitleBarBackInactive = background,
            TitleBarText = titleText,
            TitleBarTextInactive = Mix(fg, background, 0.45f),
            CaptionButtonHover = Color.FromArgb(40, titleText),
            CaptionButtonPressed = Color.FromArgb(70, titleText),
            CloseButtonHover = ColorUtil.Hex("C42B1C"),
            CloseButtonHoverText = Color.White,
            FormBorder = accentTitleBar ? accent : Mix(background, fg, 0.2f),
            FormBorderInactive = border,
            MenuBack = surface,
            MenuHover = Mix(surface, accent, 0.18f),
            MenuBorder = border,
            MenuSeparator = Mix(surface, fg, 0.1f),
            TabStripBack = tabStrip,
            TabHover = Mix(tabStrip, fg, 0.06f),
            TabSelected = background,
            TabSelectedText = fg,
            RibbonTabStripBack = tabStrip,
            RibbonBack = surface,
            RibbonGroupSeparator = border,
            RibbonGroupCaption = Mix(fg, surface, 0.35f),
            RibbonAppButton = accent,
            RibbonAppButtonText = accentText,
            Track = border,
        };
        t.Syntax = GenerateSyntax(t);
        ThemeContrast.AutoFix(t);
        return t;
    }

    /// <summary>
    /// A syntax palette spread around the accent's hue: keywords on the accent, types / strings / numbers at fixed offsets.
    /// </summary>
    public static SyntaxPalette GenerateSyntax(XTheme t)
    {
        double hue = ThemeContrast.HueOf(t.Accent);
        double L = t.IsDark ? 0.80 : 0.46;
        double C = Math.Clamp(ThemeContrast.ChromaOf(t.Accent), 0.09, 0.16);
        Color H(double offset, double l = 0, double c = 1) => ThemeContrast.FromOklch(L + l, C * c, hue + offset);
        var muted = ColorUtil.Blend(t.Text, ThemeContrast.EditorBackground(t), 0.45f);
        var p = new SyntaxPalette
        {
            Keyword = H(0),
            ControlKeyword = H(35),
            Type = H(150),
            String = H(75),
            Char = H(75),
            Number = H(-55, 0.02, 1.1),
            Comment = muted,
            DocComment = ColorUtil.Blend(muted, t.Text, 0.15f),
            Preprocessor = t.TextMuted,
            Operator = t.Text,
            Punctuation = t.TextMuted,
            Function = H(205, 0.03, 0.8),
            Literal = H(0, 0.03),
            Builtin = H(150, 0.03),
            Variable = t.Text,
            Decorator = H(35, 0.02),
            Label = t.Text,
            Tag = H(0),
            Attribute = H(150),
            AttributeValue = H(75),
            Heading = H(0),
            Emphasis = H(-55, 0.02),
            Link = H(205),
            Inserted = t.Success,
            Deleted = t.Danger,
            Error = t.Danger,
        };
        return p;
    }
}
