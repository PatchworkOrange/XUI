using System.Reflection;
using System.Text;
using XUI.Syntax;

namespace XUI.Theming;

/// <summary>
/// The list of every editable theme color, grouped the way the theme editor shows them.
/// </summary>
public static class ThemeSlots
{
    private static readonly (string Group, string Key, string Description)[] s_props =
    [
        ("Surfaces", "Window", "Form and page background."),
        ("Surfaces", "Surface", "Cards, buttons, lists, panels."),
        ("Surfaces", "SurfaceHover", "Surface under the mouse."),
        ("Surfaces", "SurfacePressed", "Surface while pressed."),
        ("Surfaces", "SurfaceAlt", "Alternate rows and secondary panels."),
        ("Borders", "Border", "Control borders and dividers."),
        ("Borders", "BorderHover", "Border under the mouse."),
        ("Borders", "BorderFocused", "Focus outline (keyboard focus)."),
        ("Text", "Text", "Body text."),
        ("Text", "TextMuted", "Secondary text, captions, placeholders."),
        ("Text", "TextDisabled", "Disabled text."),
        ("Accent", "Accent", "Primary buttons, checks, toggles, selection pills, links."),
        ("Accent", "AccentHover", "Accent under the mouse."),
        ("Accent", "AccentPressed", "Accent while pressed."),
        ("Accent", "AccentText", "Text and glyphs drawn on accent fills."),
        ("Accent", "AccentGradientEnd", "Optional: accent fills become a gradient into this color."),
        ("Status", "Danger", "Errors and destructive actions."),
        ("Status", "Success", "Success states."),
        ("Status", "Warning", "Warnings."),
        ("Inputs", "InputBack", "Text box and editor background."),
        ("Inputs", "InputBorder", "Text box border."),
        ("Inputs", "Selection", "Selected text and selected rows."),
        ("Inputs", "SelectionText", "Text on the selection."),
        ("Title bar", "TitleBarBack", "Title bar (and status bar) background."),
        ("Title bar", "TitleBarBackEnd", "Optional: the title bar becomes a gradient into this color."),
        ("Title bar", "TitleBarBackInactive", "Title bar of an inactive window."),
        ("Title bar", "TitleBarText", "Title and status bar text."),
        ("Title bar", "TitleBarTextInactive", "Title text of an inactive window."),
        ("Title bar", "CaptionButtonHover", "Minimize / maximize under the mouse (may be translucent)."),
        ("Title bar", "CaptionButtonPressed", "Minimize / maximize while pressed (may be translucent)."),
        ("Title bar", "CloseButtonHover", "Close button under the mouse."),
        ("Title bar", "CloseButtonHoverText", "Close glyph on its hover color."),
        ("Title bar", "FormBorder", "Window border."),
        ("Title bar", "FormBorderInactive", "Border of an inactive window."),
        ("Menus", "MenuBack", "Menus and drop-downs."),
        ("Menus", "MenuHover", "Highlighted menu item."),
        ("Menus", "MenuBorder", "Menu border."),
        ("Menus", "MenuSeparator", "Menu separator lines."),
        ("Tabs", "TabStripBack", "Tab strip background."),
        ("Tabs", "TabHover", "Tab under the mouse."),
        ("Tabs", "TabSelected", "Selected tab."),
        ("Tabs", "TabSelectedText", "Selected tab text."),
        ("Ribbon", "RibbonTabStripBack", "Ribbon tab row."),
        ("Ribbon", "RibbonBack", "Ribbon body."),
        ("Ribbon", "RibbonGroupSeparator", "Lines between ribbon groups."),
        ("Ribbon", "RibbonGroupCaption", "Ribbon group captions."),
        ("Ribbon", "RibbonAppButton", "The File / application button."),
        ("Ribbon", "RibbonAppButtonText", "Text on the application button."),
        ("Other", "Track", "Scroll bar, slider and progress tracks."),
    ];

    private static readonly string[] s_optional = ["AccentGradientEnd", "TitleBarBackEnd"];
    private static readonly string[] s_alpha = ["CaptionButtonHover", "CaptionButtonPressed"];

    /// <summary>
    /// Every slot: theme colors, then the syntax tokens.
    /// </summary>
    public static IReadOnlyList<ThemeColorSlot> All { get; } = Build();

    public static ThemeColorSlot? Find(string key) => All.FirstOrDefault(s => s.Key == key);

    private static List<ThemeColorSlot> Build()
    {
        var list = new List<ThemeColorSlot>();
        foreach (var (group, key, desc) in s_props)
        {
            var p = typeof(XTheme).GetProperty(key)!;
            list.Add(new ThemeColorSlot(
                key,
                group,
                Words(key),
                desc,
                t => (Color)p.GetValue(t)!,
                (t, c) => p.SetValue(t, c),
                s_optional.Contains(key),
                s_alpha.Contains(key)));
        }

        foreach (var k in Enum.GetValues<TokenKind>())
        {
            var kind = k;
            list.Add(new ThemeColorSlot("Syntax." + k, "Code", Words(k.ToString()), $"Code editor: {Words(k.ToString()).ToLowerInvariant()} tokens.",
                t => SyntaxPalette.ForTheme(t)[kind],
                (t, c) =>
                {
                    if (t.Syntax == null || ReferenceEquals(t.Syntax, BuiltInPalette(t.Syntax)))
                    {
                        t.Syntax = SyntaxPalette.ForTheme(t).Clone();
                    }

                    t.Syntax[kind] = c;
                },
                false, false));
        }

        return list;
    }

    /// <summary>
    /// Returns the palette if it is one of the shared built-ins (editing it would change every theme using it).
    /// </summary>
    private static SyntaxPalette? BuiltInPalette(SyntaxPalette p)
    {
        foreach (var prop in typeof(SyntaxPalette).GetProperties(BindingFlags.Public | BindingFlags.Static))
        {
            if (prop.PropertyType == typeof(SyntaxPalette) && ReferenceEquals(prop.GetValue(null), p))
            {
                return p;
            }
        }

        return null;
    }

    /// <summary>
    /// "TitleBarBackEnd" → "Title bar back end".
    /// </summary>
    internal static string Words(string pascal)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < pascal.Length; i++)
        {
            char c = pascal[i];
            if (i > 0 && char.IsUpper(c) && !char.IsUpper(pascal[i - 1]))
            {
                sb.Append(' ').Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// A deep copy (its own syntax palette) so editing never touches the original or a built-in.
    /// </summary>
    public static XTheme DeepClone(XTheme t, string? name = null)
    {
        var c = t.Clone(name);
        if (t.Syntax != null)
        {
            c.Syntax = t.Syntax.Clone();
        }

        return c;
    }
}
