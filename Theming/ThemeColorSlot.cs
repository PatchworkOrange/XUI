namespace XUI.Theming;

/// <summary>
/// One editable color of a theme: a theme property, or a code-editor syntax token.
/// </summary>
public sealed class ThemeColorSlot
{
    internal ThemeColorSlot(
        string key,
        string group,
        string display,
        string description,
        Func<XTheme, Color> get,
        Action<XTheme, Color> set,
        bool optional,
        bool alpha)
    {
        Key = key;
        Group = group;
        Display = display;
        Description = description;
        _get = get;
        _set = set;
        Optional = optional;
        AllowsAlpha = alpha;
    }

    private readonly Func<XTheme, Color> _get;
    private readonly Action<XTheme, Color> _set;

    /// <summary>
    /// "Accent", "TitleBarBack", or "Syntax.Keyword".
    /// </summary>
    public string Key
 { get; }

    public string Group
 { get; }

    public string Display
 { get; }

    public string Description
 { get; }

    /// <summary>
    /// May be empty (the feature is off, e.g. no gradient).
    /// </summary>
    public bool Optional
 { get; }

    /// <summary>
    /// Usually drawn semi-transparent over another color.
    /// </summary>
    public bool AllowsAlpha
 { get; }

    public bool IsSyntax => Key.StartsWith("Syntax.", StringComparison.Ordinal);

    public Color Get(XTheme t) => _get(t);

    /// <summary>
    /// Sets the color (for syntax tokens the theme gets its own palette copy first).
    /// </summary>
    public void Set(XTheme t, Color c) => _set(t, c);

    public override string ToString() => Key;
}
