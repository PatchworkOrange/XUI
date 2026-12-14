using System.ComponentModel;
using XUI.Design;

namespace XUI.Ribbon;

[ToolboxItem(false)]
[DesignTimeVisible(true)]
[DefaultProperty("Text")]
[Designer(typeof(XComponentSmartTagDesigner))]
[SmartTag(new string[] { "Text", "ContextColor", "KeyTip", "Visible" })]
public class XRibbonPage : Component
{
    internal XRibbon? _ribbon;

    private string _text = "Page";

    private bool _visible = true;

    private Color _contextColor;

    private string _keyTip = "";

    [Category("Behavior")]
    [DefaultValue(null)]
    [Description("The ribbon that shows this page.")]
    public XRibbon? Ribbon
    {
        get
        {
            return _ribbon;
        }
        set
        {
            if (_ribbon != value)
            {
                _ribbon?.Pages.Remove(this);
                value?.Pages.Add(this);
            }
        }
    }

    [Category("Appearance")]
    [DefaultValue("Page")]
    [Localizable(true)]
    public string Text
    {
        get
        {
            return _text;
        }
        set
        {
            _text = value ?? "";
            Changed();
        }
    }

    [Category("Behavior")]
    [DefaultValue(true)]
    public bool Visible
    {
        get
        {
            return _visible;
        }
        set
        {
            _visible = value;
            Changed();
        }
    }

    [Category("Appearance")]
    [Description("When set, the page is drawn as a contextual tab in this color.")]
    public Color ContextColor
    {
        get
        {
            return _contextColor;
        }
        set
        {
            _contextColor = value;
            Changed();
        }
    }

    [Category("Behavior")]
    [DefaultValue("")]
    [Description("Stable name for SaveLayout / RestoreLayout (empty = the text).")]
    public string Key { get; set; } = "";

    [Category("Behavior")]
    [DefaultValue("")]
    [Description("Alt key tip for this tab (empty = assigned automatically).")]
    public string KeyTip
    {
        get
        {
            return _keyTip;
        }
        set
        {
            _keyTip = (value ?? "").ToUpperInvariant();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonCollection<XRibbonGroup> Groups
 { get; }

    public XRibbonPage()
    {
        Groups = new RibbonCollection<XRibbonGroup>((XRibbonGroup g) =>
        {
            g._page = this;
        }, (XRibbonGroup g) =>
        {
            if (g._page == this)
            {
                g._page = null;
            }
        }, Changed);
    }

    public XRibbonPage(string text)
        : this()
    {
        _text = text;
    }

    private bool ShouldSerializeContextColor()
    {
        return !_contextColor.IsEmpty;
    }

    private void ResetContextColor()
    {
        ContextColor = Color.Empty;
    }

    public XRibbonGroup AddGroup(string text)
    {
        XRibbonGroup xRibbonGroup = new XRibbonGroup(text);
        Groups.Add(xRibbonGroup);
        return xRibbonGroup;
    }

    internal void Changed()
    {
        _ribbon?.OnModelChanged();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Ribbon = null;
        }

        base.Dispose(disposing);
    }

    public override string ToString()
    {
        return _text;
    }
}
