using System.ComponentModel;
using XUI.Design;
using XUI.Icons;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Ribbon;

[ToolboxItem(false)]
[DesignTimeVisible(true)]
[DefaultProperty("Text")]
[DefaultEvent("Click")]
[Designer("XUI.Design.XComponentSmartTagDesigner, XUI")]
[SmartTag(new string[]
{
    "Text", "Style", "Size", "Glyph", "GlyphColor", "Image", "LargeImage", "ToolTipText", "KeyTip", "ShowInQuickAccessToolbar",
    "DropDownMenu", "Enabled"
})]
public class XRibbonItem : Component
{
    internal XRibbonGroup? _group;

    private string _text = "";

    private string _toolTip = "";

    private Image? _image;

    private Image? _largeImage;

    private RibbonItemSize _size = RibbonItemSize.Large;

    private RibbonItemStyle _style;

    private bool _checked;

    private bool _enabled = true;

    private bool _visible = true;

    private bool _qat;

    private ContextMenuStrip? _menu;

    private string _glyph = "";

    private Color _glyphColor = Color.Empty;

    private string _keyTip = "";

    private bool _allowReduce = true;

    [Category("Behavior")]
    [DefaultValue(null)]
    public XRibbonGroup? Group
    {
        get
        {
            return _group;
        }
        set
        {
            if (_group != value)
            {
                _group?.Items.Remove(this);
                value?.Items.Add(this);
            }
        }
    }

    [Category("Appearance")]
    [DefaultValue("")]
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

    [Category("Appearance")]
    [DefaultValue(null)]
    [Description("16x16 image (small items and the Quick Access Toolbar).")]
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
    [DefaultValue(null)]
    [Description("32x32 image for large items. Falls back to Image.")]
    public Image? LargeImage
    {
        get
        {
            return _largeImage;
        }
        set
        {
            _largeImage = value;
            Changed();
        }
    }

    [Category("Appearance")]
    [DefaultValue("")]
    [Description("Icon-font glyph (hex code, icon name or character) drawn when there is no image. Click … to pick from the icon library.")]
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

    [Category("Appearance")]
    [DefaultValue(typeof(Color), "")]
    [Description("Glyph color; empty follows the theme's text color.")]
    public Color GlyphColor
    {
        get
        {
            return _glyphColor;
        }
        set
        {
            _glyphColor = value;
            Changed();
        }
    }

    internal bool HasIcon => _image != null || _largeImage != null || GlyphPainter.Resolve(_glyph).Length > 0;

    [Category("Layout")]
    [DefaultValue(RibbonItemSize.Large)]
    public RibbonItemSize Size
    {
        get
        {
            return _size;
        }
        set
        {
            _size = value;
            Changed();
        }
    }

    [Category("Behavior")]
    [DefaultValue(RibbonItemStyle.Button)]
    public RibbonItemStyle Style
    {
        get
        {
            return _style;
        }
        set
        {
            _style = value;
            Changed();
        }
    }

    [Category("Behavior")]
    [DefaultValue(false)]
    public bool Checked
    {
        get
        {
            return _checked;
        }
        set
        {
            if (_checked != value)
            {
                _checked = value;
                Changed();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    [Category("Behavior")]
    [DefaultValue(true)]
    public bool Enabled
    {
        get
        {
            return _enabled;
        }
        set
        {
            _enabled = value;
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
    [DefaultValue("")]
    [Localizable(true)]
    public string ToolTipText
    {
        get
        {
            return _toolTip;
        }
        set
        {
            _toolTip = value ?? "";
        }
    }

    [Category("Behavior")]
    [DefaultValue(null)]
    [Description("Menu shown for DropDown items.")]
    public ContextMenuStrip? DropDownMenu
    {
        get
        {
            return _menu;
        }
        set
        {
            _menu = value;
        }
    }

    [Category("Behavior")]
    [DefaultValue(false)]
    [Description("Also show this item in the Quick Access Toolbar.")]
    public bool ShowInQuickAccessToolbar
    {
        get
        {
            return _qat;
        }
        set
        {
            _qat = value;
            Changed();
            _group?.Ribbon?.OnQuickAccessChanged();
        }
    }

    [Category("Behavior")]
    [DefaultValue("")]
    [Description("Alt key tip (empty = assigned automatically).")]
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

    [Category("Layout")]
    [DefaultValue(true)]
    [Description("Adaptive layout may show this large item as a small one when space runs out.")]
    public bool AllowReduce
    {
        get
        {
            return _allowReduce;
        }
        set
        {
            _allowReduce = value;
            Changed();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Tag { get; set; }

    [Browsable(false)]
    internal XRibbon? Ribbon => _group?.Ribbon;

    [Category("Behavior")]
    [DefaultValue("")]
    [Description("Stable name for SaveLayout / RestoreLayout (empty = page / group / text path).")]
    public string Key { get; set; } = "";

    public event EventHandler? Click;

    public event EventHandler? CheckedChanged;

    public XRibbonItem()
    {
    }

    public XRibbonItem(string text)
    {
        _text = text;
    }

    internal Image? SmallIcon(int px)
    {
        return _image ?? _largeImage ?? GlyphIcon(px);
    }

    internal Image? LargeIcon(int px)
    {
        return _largeImage ?? _image ?? GlyphIcon(px);
    }

    private Image? GlyphIcon(int px)
    {
        return (GlyphPainter.Resolve(_glyph).Length == 0)
            ? null
            : XIcons.GetImage(_glyph, px, _glyphColor.IsEmpty ? ThemeManager.Current.Text : _glyphColor);
    }

    public void PerformClick()
    {
        if (_enabled && _style != RibbonItemStyle.Separator)
        {
            RibbonItemStyle style = _style;
            if (style == RibbonItemStyle.Toggle || style == RibbonItemStyle.CheckBox)
            {
                Checked = !Checked;
            }

            Click?.Invoke(this, EventArgs.Empty);
            _group?.Ribbon?.RaiseItemClick(this);
        }
    }

    private protected void Changed()
    {
        _group?.Changed();
    }

    internal void ChangedInternal()
    {
        _group?.Changed();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Group = null;
        }

        base.Dispose(disposing);
    }

    public override string ToString()
    {
        return (_style == RibbonItemStyle.Separator) ? "(separator)" : _text;
    }
}
