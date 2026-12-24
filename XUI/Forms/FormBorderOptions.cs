using System.ComponentModel;

namespace XUI.Forms;

/// <summary>
/// Form border and resize behaviour.
/// </summary>
[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class FormBorderOptions
{
    private readonly XForm _owner;
    private int _width = 1;
    private int _resizeThickness = 6;
    private Color _color;
    private Color _inactiveColor;

    internal FormBorderOptions(XForm owner) => _owner = owner;

    [DefaultValue(1), NotifyParentProperty(true)]
    [Description("0 hides the painted border; any other value shows it. The border is always exactly 1 pixel.")]
    public int Width
    {
        get => _width;
        set
        {
            _width = Math.Clamp(value, 0, 20);
            _owner.OnChromeOptionsChanged(true);
        }
    }

    [DefaultValue(6), NotifyParentProperty(true)]
    [Description("Size of the invisible resize grip at the window edges (96-DPI pixels).")]
    public int ResizeThickness
    {
        get => _resizeThickness;
        set => _resizeThickness = Math.Clamp(value, 1, 32);
    }

    [NotifyParentProperty(true), Description("Border color when active. Empty = theme.")]
    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            _owner.OnChromeOptionsChanged(false);
        }
    }

    [NotifyParentProperty(true), Description("Border color when inactive. Empty = theme.")]
    public Color InactiveColor
    {
        get => _inactiveColor;
        set
        {
            _inactiveColor = value;
            _owner.OnChromeOptionsChanged(false);
        }
    }

    private bool ShouldSerializeColor() => !_color.IsEmpty;
    private bool ShouldSerializeInactiveColor() => !_inactiveColor.IsEmpty;
    private void ResetColor() => Color = Color.Empty;
    private void ResetInactiveColor() => InactiveColor = Color.Empty;

    public override string ToString() => $"{_width}px";
}
