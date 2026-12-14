using System.ComponentModel;

namespace XUI.Navigation;

/// <summary>
/// An item of <see cref="XGallery"/>.
/// </summary>
public class XGalleryItem
{
    private string _caption;
    private string _description = "";
    private string _glyph;
    private string _group = "";
    private string _toolTip = "";
    private Image? _image;
    private bool _checked;
    private bool _enabled = true;
    private bool _visible = true;

    public XGalleryItem(string caption = "", string glyph = "")
    {
        _caption = caption;
        _glyph = glyph;
    }

    internal XGallery? Owner
 { get; set; }

    private void Changed(bool layout = false) => Owner?.OnItemChanged(layout);

    public string Caption
    {
        get => _caption;
        set
        {
            _caption = value ?? "";
            Changed(true);
        }
    }

    /// <summary>
    /// Smaller second line under the caption (when ShowDescriptions is on) and tooltip text.
    /// </summary>
    public string Description
    {
        get => _description;
        set
        {
            _description = value ?? "";
            Changed();
        }
    }

    /// <summary>
    /// Image drawn to fit the item's image area (any size; alpha respected).
    /// </summary>
    public Image? Image
    {
        get => _image;
        set
        {
            _image = value;
            Changed();
        }
    }

    /// <summary>
    /// Segoe Fluent Icons glyph shown when there is no image.
    /// </summary>
    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            Changed();
        }
    }

    /// <summary>
    /// Group header this item appears under.
    /// </summary>
    public string Group
    {
        get => _group;
        set
        {
            _group = value ?? "";
            Changed(true);
        }
    }

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }

            _checked = value;
            Changed();
            Owner?.OnItemCheckedChanged(this);
        }
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            Changed();
        }
    }

    public bool Visible
    {
        get => _visible;
        set
        {
            _visible = value;
            Changed(true);
        }
    }

    public string ToolTip
    {
        get => _toolTip;
        set => _toolTip = value ?? "";
    }

    public object? Tag
 { get; set; }

    public override string ToString() => _caption;
}
