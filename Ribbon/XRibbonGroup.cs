using System.ComponentModel;
using XUI.Design;
using XUI.Icons;

namespace XUI.Ribbon;

[ToolboxItem(false)]
[DesignTimeVisible(true)]
[DefaultProperty("Text")]
[DefaultEvent("DialogLauncherClick")]
[Designer(typeof(XComponentSmartTagDesigner))]
[SmartTag(new string[] { "Text", "Glyph", "Image", "ShowDialogLauncher", "ReducePriority", "AllowCollapse", "KeyTip", "Visible" })]
public class XRibbonGroup : Component
{
    internal XRibbonPage? _page;

    private string _text = "Group";

    private bool _visible = true;

    private bool _launcher;

    private Image? _image;

    private string _glyph = "";

    private int _reducePriority;

    private bool _allowCollapse = true;

    private string _keyTip = "";

    [Category("Behavior")]
    [DefaultValue(null)]
    public XRibbonPage? Page
    {
        get
        {
            return _page;
        }
        set
        {
            if (_page != value)
            {
                _page?.Groups.Remove(this);
                value?.Groups.Add(this);
            }
        }
    }

    [Category("Appearance")]
    [DefaultValue("Group")]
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

    [Category("Behavior")]
    [DefaultValue(false)]
    [Description("Shows the small dialog-launcher arrow in the group caption.")]
    public bool ShowDialogLauncher
    {
        get
        {
            return _launcher;
        }
        set
        {
            _launcher = value;
            Changed();
        }
    }

    [Category("Appearance")]
    [DefaultValue(null)]
    [Description("Icon shown when the group is collapsed into one button (narrow windows). Falls back to the first item's image.")]
    public Image? Image
    {
        get
        {
            return _image;
        }
        set
        {
            _image = value;
            Changed();
        }
    }

    [Category("Appearance")]
    [DefaultValue("")]
    [Description("Glyph for the collapsed group button when there is no Image.")]
    [TypeConverter(typeof(GlyphNameConverter))]
    public string Glyph
    {
        get
        {
            return _glyph;
        }
        set
        {
            _glyph = value ?? "";
            Changed();
        }
    }

    [Category("Layout")]
    [DefaultValue(0)]
    [Description("Adaptive layout: groups with a higher priority shrink first; equal priorities shrink right to left.")]
    public int ReducePriority
    {
        get
        {
            return _reducePriority;
        }
        set
        {
            _reducePriority = value;
            Changed();
        }
    }

    [Category("Layout")]
    [DefaultValue(true)]
    [Description("Adaptive layout may collapse this group into a single button.")]
    public bool AllowCollapse
    {
        get
        {
            return _allowCollapse;
        }
        set
        {
            _allowCollapse = value;
            Changed();
        }
    }

    [Category("Behavior")]
    [DefaultValue("")]
    [Description("Stable name for SaveLayout / RestoreLayout (empty = page / text path).")]
    public string Key { get; set; } = "";

    [Category("Behavior")]
    [DefaultValue("")]
    [Description("Alt key tip for the collapsed group button (empty = automatic).")]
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
    public RibbonCollection<XRibbonItem> Items
 { get; }

    internal XRibbon? Ribbon => _page?._ribbon;

    public event EventHandler? DialogLauncherClick;

    public XRibbonGroup()
    {
        Items = new RibbonCollection<XRibbonItem>((XRibbonItem i) =>
        {
            i._group = this;
        }, (XRibbonItem i) =>
        {
            if (i._group == this)
            {
                i._group = null;
            }
        }, Changed);
    }

    public XRibbonGroup(string text)
        : this()
    {
        _text = text;
    }

    public XRibbonItem AddButton(string text, Image? image = null, RibbonItemSize size = RibbonItemSize.Large, EventHandler? click = null)
    {
        XRibbonItem xRibbonItem = new XRibbonItem(text)
        {
            Image = image,
            Size = size
        };
        if (click != null)
        {
            xRibbonItem.Click += click;
        }

        Items.Add(xRibbonItem);
        return xRibbonItem;
    }

    public XRibbonItem AddSeparator()
    {
        XRibbonItem xRibbonItem = new XRibbonItem
        {
            Style = RibbonItemStyle.Separator
        };
        Items.Add(xRibbonItem);
        return xRibbonItem;
    }

    internal void RaiseDialogLauncher()
    {
        DialogLauncherClick?.Invoke(this, EventArgs.Empty);
    }

    internal void Changed()
    {
        Ribbon?.OnModelChanged();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Page = null;
        }

        base.Dispose(disposing);
    }

    public override string ToString()
    {
        return _text;
    }
}
