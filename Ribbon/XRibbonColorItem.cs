using System.ComponentModel;
using XUI.Design;

namespace XUI.Ribbon;

[ToolboxItem(false)]
[DesignTimeVisible(true)]
[DefaultEvent("Click")]
[DefaultProperty("SelectedColor")]
[Designer(typeof(XComponentSmartTagDesigner))]
[SmartTag(new string[] { "Text", "SelectedColor", "ShowAutomatic", "AutomaticText", "Size" })]
public class XRibbonColorItem : XRibbonItem
{
    private Color _color = Color.FromArgb(224, 62, 62);

    private bool _automatic = true;

    private string _automaticText = "Automatic";

    [Category("Appearance")]
    [Description("The color the button applies; also drawn as the bar under the icon. Empty = Automatic.")]
    public Color SelectedColor
    {
        get
        {
            return _color;
        }
        set
        {
            if (!(_color == value))
            {
                _color = value;
                ChangedInternal();
                SelectedColorChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    [Category("Behavior")]
    [DefaultValue(true)]
    [Description("Offer an \"Automatic\" (no color) choice at the top of the palette.")]
    public bool ShowAutomatic
    {
        get
        {
            return _automatic;
        }
        set
        {
            _automatic = value;
        }
    }

    [Category("Behavior")]
    [DefaultValue("Automatic")]
    [Localizable(true)]
    public string AutomaticText
    {
        get
        {
            return _automaticText;
        }
        set
        {
            _automaticText = value ?? "";
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new RibbonItemStyle Style
    {
        get
        {
            return base.Style;
        }
        set
        {
            base.Style = RibbonItemStyle.SplitButton;
        }
    }

    public event EventHandler? SelectedColorChanged;

    public XRibbonColorItem()
    {
        Style = RibbonItemStyle.SplitButton;
    }

    private bool ShouldSerializeSelectedColor()
    {
        return _color != Color.FromArgb(224, 62, 62);
    }

    private void ResetSelectedColor()
    {
        SelectedColor = Color.FromArgb(224, 62, 62);
    }
}
