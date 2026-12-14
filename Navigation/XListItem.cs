using System.ComponentModel;

namespace XUI.Navigation;

/// <summary>
/// An item of <see cref="XListView"/>.
/// </summary>
public partial class XListItem
{
    private string _text;
    private string _description = "";
    private string _glyph;
    private string _group = "";
    private string _toolTip = "";
    private Image? _image;
    private bool _checked;
    private bool _enabled = true;
    private Color _fore;

    public XListItem(string text = "", string glyph = "")
    {
        _text = text;
        _glyph = glyph;
        SubItems = new SubItemList(this);
    }

    internal XListView? Owner
 { get; set; }

    private void Changed(bool layout = false) => Owner?.OnItemChanged(this, layout);

    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Changed(true);
        }
    }

    /// <summary>
    /// Second line in Tiles view (and tooltip).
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
    /// Group header this item appears under (when ShowGroups is on).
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
            Owner?.RaiseItemChecked(this);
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

    public Color ForeColor
    {
        get => _fore;
        set
        {
            _fore = value;
            Changed();
        }
    }

    public string ToolTipText
    {
        get => _toolTip;
        set => _toolTip = value ?? "";
    }

    public object? Tag
 { get; set; }

    /// <summary>
    /// Values for the Details columns after the first (used when the item isn't data-bound).
    /// </summary>
    public SubItemList SubItems
 { get; }

    public override string ToString() => _text;

    /// <summary>
    /// A copy (not in any list) with the same text, look, group, sub-items and Tag.
    /// </summary>
    public XListItem Clone()
    {
        var c = new XListItem(_text, _glyph)
        {
            Description = _description,
            Image = _image,
            Group = _group,
            Checked = _checked,
            Enabled = _enabled,
            ForeColor = _fore,
            ToolTipText = _toolTip,
            Tag = Tag
        };
        c.SubItems.AddRange(SubItems.ToArray());
        return c;
    }
}
