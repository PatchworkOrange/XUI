using System.ComponentModel;

namespace XUI.Forms;

/// <summary>
/// A button, toggle, drop-down or separator shown in an <see cref="XForm"/> title bar.
/// Drop it on a form; it attaches itself to that form. Works on every XForm type.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(Click)), DefaultProperty(nameof(Text))]
[Designer(typeof(XUI.Design.XTitleBarItemDesigner))]
[XUI.Design.SmartTag(nameof(Text), nameof(Image), nameof(Alignment), nameof(Style), nameof(Enabled), nameof(Visible), nameof(ForeColor))]
[Description("A button shown in the title bar of an XForm.")]
public class XTitleBarItem : Component
{
    private XForm? _form;
    private string _text = "";
    private string _toolTip = "";
    private Image? _image;
    private TitleBarItemAlignment _alignment;
    private TitleBarItemStyle _style;
    private TitleBarItemDisplay _display = TitleBarItemDisplay.ImageAndText;
    private bool _checked;
    private bool _enabled = true;
    private bool _visible = true;
    private ContextMenuStrip? _menu;
    private int _width;
    private Color _foreColor;

    public XTitleBarItem()
    {
    }

    public XTitleBarItem(IContainer container) : this() => container.Add(this);

    public event EventHandler? Click;
    public event EventHandler? CheckedChanged;

    [Category("Behavior"), DefaultValue(null), Description("The form whose title bar shows this item.")]
    public XForm? Form
    {
        get => _form;
        set
        {
            if (_form == value)
            {
                return;
            }

            _form?.RemoveTitleBarItem(this);
            _form = value;
            _form?.AddTitleBarItem(this);
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(null)]
    public Image? Image
    {
        get => _image;
        set
        {
            _image = value;
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Icon-font glyph (hex code, icon name or character) drawn in the title bar's text colour when there is no Image.")]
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

    private string _glyph = "";

    [Category("Layout"), DefaultValue(0), Description("Position among the items on the same side (lower comes first; ties keep the order they were added).")]
    public int Order
    {
        get => _order;
        set
        {
            _order = value;
            Changed();
        }
    }

    private int _order;

    [Category("Behavior"), DefaultValue(""), Localizable(true)]
    public string ToolTipText
    {
        get => _toolTip;
        set => _toolTip = value ?? "";
    }

    [Category("Layout"), DefaultValue(TitleBarItemAlignment.Left)]
    public TitleBarItemAlignment Alignment
    {
        get => _alignment;
        set
        {
            _alignment = value;
            Changed();
        }
    }

    [Category("Behavior"), DefaultValue(TitleBarItemStyle.Button)]
    public TitleBarItemStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(TitleBarItemDisplay.ImageAndText)]
    public TitleBarItemDisplay DisplayStyle
    {
        get => _display;
        set
        {
            _display = value;
            Changed();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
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
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            Changed();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool Visible
    {
        get => _visible;
        set
        {
            _visible = value;
            Changed();
        }
    }

    [Category("Behavior"), DefaultValue(null), Description("Menu shown when Style is DropDown.")]
    public ContextMenuStrip? DropDownMenu
    {
        get => _menu;
        set => _menu = value;
    }

    [Category("Layout"), DefaultValue(0), Description("Fixed width in 96-DPI pixels. 0 = auto.")]
    public int Width
    {
        get => _width;
        set
        {
            _width = Math.Max(0, value);
            Changed();
        }
    }

    [Category("Appearance"), Description("Text/glyph color. Empty = title bar color.")]
    public Color ForeColor
    {
        get => _foreColor;
        set
        {
            _foreColor = value;
            Changed();
        }
    }

    private bool ShouldSerializeForeColor() => !_foreColor.IsEmpty;
    private void ResetForeColor() => ForeColor = Color.Empty;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Tag
 { get; set; }

    public void PerformClick()
    {
        if (!_enabled)
        {
            return;
        }

        if (_style == TitleBarItemStyle.Toggle)
        {
            Checked = !Checked;
        }

        Click?.Invoke(this, EventArgs.Empty);
    }

    internal TitleBarButtonInfo CreateInfo(XForm owner) => new()
    {
        Text = _text,
        Image = _image ?? (Navigation.GlyphPainter.Resolve(_glyph).Length > 0
            ? Icons.XIcons.GetImage(_glyph, owner.LogicalToDeviceUnits(16), owner.TitleForeColorForItems)
            : null),
        ToolTip = string.IsNullOrEmpty(_toolTip) ? null : _toolTip,
        Enabled = _enabled,
        Checked = _checked,
        Style = _style,
        Display = _display,
        Alignment = _alignment,
        FixedWidth = _width,
        ForeColor = _foreColor,
        Source = this,
        Click = bounds =>
        {
            if (_style == TitleBarItemStyle.DropDown && _menu != null)
            {
                _menu.Show(owner, new Point(bounds.Left, bounds.Bottom));
            }

            PerformClick();
        },
    };

    private void Changed() => _form?.OnTitleBarItemsChanged();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Form = null;
        }

        base.Dispose(disposing);
    }
}
