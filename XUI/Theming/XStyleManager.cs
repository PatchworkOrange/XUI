using System.ComponentModel;

namespace XUI.Theming;

/// <summary>
/// Drop on a form to choose the application theme at design time and run time.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Theme))]
[Description("Sets the application-wide theme.")]
[Designer("XUI.Design.XStyleManagerDesigner, XUI")]
public class XStyleManager : Component
{
    private XThemeKind _theme = XThemeKind.VisualStudio2026Dark;
    private Color _accent = Color.Empty;

    public XStyleManager()
    {
    }

    public XStyleManager(IContainer container) : this() => container.Add(this);

    [Category("Appearance"), DefaultValue(XThemeKind.VisualStudio2026Dark)]
    [Description("The theme applied to all XUI controls and forms.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public XThemeKind Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            Apply();
        }
    }

    [Category("Appearance")]
    [Description("Optional accent color override. Leave empty to use the theme's accent.")]
    public Color AccentColor
    {
        get => _accent;
        set
        {
            _accent = value;
            Apply();
        }
    }

    private bool ShouldSerializeAccentColor() => !_accent.IsEmpty;
    private void ResetAccentColor() => AccentColor = Color.Empty;

    private void Apply()
    {
        if (_theme == XThemeKind.Custom)
        {
            return;
        }

        var t = XThemes.Get(_theme);
        ThemeManager.Current = _accent.IsEmpty ? t : t.WithAccent(_accent);
    }
}
