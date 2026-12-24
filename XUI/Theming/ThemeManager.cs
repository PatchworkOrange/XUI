namespace XUI.Theming;

/// <summary>
/// Application-wide theme. Changing <see cref="Current"/> repaints every XUI control and form.
/// </summary>
public static partial class ThemeManager
{
    /// <summary>Default for controls, menus and shape-aware renderers.</summary>
    public const XUI.Drawing.CornerShape DefaultShape = XUI.Drawing.CornerShape.Rectangle;

    private static XTheme _current = XThemes.VisualStudio2026Dark;

    private static readonly List<XTheme> _themes =
    [
        XThemes.Light,
        XThemes.Dark,
        XThemes.BlueSteel,
        XThemes.VisualStudio2026Dark,
        XThemes.VisualStudio2026Light,
        XThemes.Midnight,
        XThemes.SisterChristian,
        XThemes.WorldPaintedBlood,
        XThemes.RustInPeace,
        XThemes.Matrix,
        XThemes.Electronic,
        XThemes.Paper,
        XThemes.HighContrast,
        XThemes.PrettyInPink,
        XThemes.RideTheLightning,
        XThemes.Emerald,
        XThemes.StrangerThings,
        XThemes.NineteenEightyFour
    ];

    public static event EventHandler? ThemeChanged;

    [ThreadStatic]
    private static XTheme? _renderOverride;

    /// <summary>
    /// For off-screen rendering (printing, exports): every XUI paint on this thread uses <paramref name="theme"/> until
    /// the returned scope is disposed. Nothing is notified and visible controls are not repainted.
    /// </summary>
    public static IDisposable RenderWith(XTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var previous = _renderOverride;
        _renderOverride = theme;
        return new RenderScope(previous);
    }

    public static XTheme Current
    {
        get => _renderOverride ?? _current;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(_current, value))
            {
                return;
            }

            _current = value;
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    public static IReadOnlyList<XTheme> Themes => _themes;

    public static void Register(XTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        int index = _themes.FindIndex(t => string.Equals(t.Name, theme.Name, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            _themes.Add(theme);
        }
        else
        {
            _themes[index] = theme;
        }
    }

    public static XTheme? Find(string name) => _themes.Find(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));

    public static void Apply(XThemeKind kind) => Current = XThemes.Get(kind);
}
