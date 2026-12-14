using System.ComponentModel;
using XUI.Design;
using XUI.Icons;

namespace XUI.Ribbon;

[TypeConverter(typeof(NewObjectConverter<RibbonGalleryItem>))]
public class RibbonGalleryItem
{
    private string _caption = "";

    private string _description = "";

    private string _glyph = "";

    private string _group = "";

    private string _toolTip = "";

    private Image? _image;

    private bool _enabled = true;

    private bool _visible = true;

    internal XRibbonGallery? Owner
 { get; set; }

    [DefaultValue("")]
    [Localizable(true)]
    public string Caption
    {
        get
        {
            return _caption;
        }
        set
        {
            _caption = value ?? "";
            Changed();
        }
    }

    [DefaultValue("")]
    [Localizable(true)]
    public string Description
    {
        get
        {
            return _description;
        }
        set
        {
            _description = value ?? "";
            Changed();
        }
    }

    [DefaultValue(null)]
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

    [TypeConverter(typeof(GlyphNameConverter))]
    [DefaultValue("")]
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

    [DefaultValue("")]
    [Localizable(true)]
    public string Group
    {
        get
        {
            return _group;
        }
        set
        {
            _group = value ?? "";
            Changed();
        }
    }

    [DefaultValue("")]
    [Localizable(true)]
    public string ToolTip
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

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Tag
 { get; set; }

    public RibbonGalleryItem()
    {
    }

    public RibbonGalleryItem(string caption, Image? image = null, string group = "")
    {
        _caption = caption ?? "";
        _image = image;
        _group = group ?? "";
    }

    private void Changed()
    {
        Owner?.OnItemsChanged();
    }

    public override string ToString()
    {
        return _caption;
    }
}
