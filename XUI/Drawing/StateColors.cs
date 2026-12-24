using System.ComponentModel;

namespace XUI.Drawing;

/// <summary>
/// A set of per-state colors shown as one expandable property. Any color left empty falls back
/// to the theme, so a control can override just "Hover" and keep the rest themed.
/// </summary>
[TypeConverter(typeof(StateColorsConverter))]
public sealed class StateColors
{
    private Color _normal;
    private Color _hover;
    private Color _pressed;
    private Color _disabled;
    private Color _focused;
    internal Action? Changed;

    public StateColors()
    {
    }

    internal StateColors(Action changed) => Changed = changed;

    [NotifyParentProperty(true), Description("Color in the normal state. Empty = theme.")]
    public Color Normal
    {
        get => _normal;
        set => Set(ref _normal, value);
    }

    [NotifyParentProperty(true), Description("Color while the mouse is over the control. Empty = theme.")]
    public Color Hover
    {
        get => _hover;
        set => Set(ref _hover, value);
    }

    [NotifyParentProperty(true), Description("Color while pressed or checked. Empty = theme.")]
    public Color Pressed
    {
        get => _pressed;
        set => Set(ref _pressed, value);
    }

    [NotifyParentProperty(true), Description("Color when disabled. Empty = theme.")]
    public Color Disabled
    {
        get => _disabled;
        set => Set(ref _disabled, value);
    }

    [NotifyParentProperty(true), Description("Color when the control has keyboard focus (inputs only). Empty = theme.")]
    public Color Focused
    {
        get => _focused;
        set => Set(ref _focused, value);
    }

    private bool ShouldSerializeNormal() => !_normal.IsEmpty;
    private bool ShouldSerializeHover() => !_hover.IsEmpty;
    private bool ShouldSerializePressed() => !_pressed.IsEmpty;
    private bool ShouldSerializeDisabled() => !_disabled.IsEmpty;
    private bool ShouldSerializeFocused() => !_focused.IsEmpty;
    private void ResetNormal() => Normal = Color.Empty;
    private void ResetHover() => Hover = Color.Empty;
    private void ResetPressed() => Pressed = Color.Empty;
    private void ResetDisabled() => Disabled = Color.Empty;
    private void ResetFocused() => Focused = Color.Empty;

    [Browsable(false)]
    public bool IsCustomized => !(_normal.IsEmpty && _hover.IsEmpty && _pressed.IsEmpty && _disabled.IsEmpty && _focused.IsEmpty);

    public void Reset()
    {
        _normal = _hover = _pressed = _disabled = _focused = Color.Empty;
        Changed?.Invoke();
    }

    internal bool ShouldSerialize() => IsCustomized;

    /// <summary>
    /// Resolves a state's color, falling back to the supplied theme colors.
    /// </summary>
    public Color Get(
        VisualState s,
        Color themeNormal,
        Color themeHover,
        Color themePressed,
        Color themeDisabled,
        Color? themeFocused = null) => s switch
        {
            VisualState.Hover => _hover.IsEmpty ? themeHover : _hover,
            VisualState.Pressed => _pressed.IsEmpty ? themePressed : _pressed,
            VisualState.Disabled => _disabled.IsEmpty ? themeDisabled : _disabled,
            VisualState.Focused => _focused.IsEmpty ? (themeFocused ?? (_normal.IsEmpty ? themeNormal : _normal)) : _focused,
            _ => _normal.IsEmpty ? themeNormal : _normal,
        };

    private void Set(ref Color field, Color value)
    {
        if (field == value)
        {
            return;
        }

        field = value;
        Changed?.Invoke();
    }

    public override string ToString() => IsCustomized ? "(Custom)" : "(Theme)";
}
