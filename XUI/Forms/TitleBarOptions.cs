using System.ComponentModel;

namespace XUI.Forms;

/// <summary>
/// Every visual aspect of the title bar. Empty colors fall back to the theme.
/// </summary>
[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class TitleBarOptions
{
    private readonly XForm _owner;
    private bool _visible = true;
    private bool _showIcon = true;
    private bool _showText = true;
    private bool _doubleClickMaximize = true;
    private bool _showSeparator;
    private int? _height;
    private int _iconSize = 16;
    private int _buttonWidth = 46;
    private int _textPadding = 10;
    private int _itemSpacing = 2;
    private float _gradientAngle;
    private float _glyphThickness = 1f;
    private Font? _font;
    private TitleTextAlignment _textAlign = TitleTextAlignment.Left;
    private Color _back;
    private Color _backEnd;
    private Color _inactiveBack;
    private Color _fore;
    private Color _inactiveFore;
    private Color _buttonHover;
    private Color _buttonPressed;
    private Color _glyph;
    private Color _closeHover;
    private Color _closeHoverGlyph;
    private Color _separator;
    private Color _itemHover;
    private Color _itemChecked;
    private Image? _backgroundImage;
    private ImageLayout _backgroundImageLayout = ImageLayout.Stretch;

    internal TitleBarOptions(XForm owner) => _owner = owner;

    private void Changed(bool layout = false) => _owner.OnChromeOptionsChanged(layout);

    [Category("Layout"), DefaultValue(true), NotifyParentProperty(true), RefreshProperties(RefreshProperties.Repaint)]
    [Description("Shows the title bar. When false the form is a frameless (but still resizable) window.")]
    public bool Visible
    {
        get => _visible;
        set
        {
            _visible = value;
            Changed(true);
        }
    }

    [Category("Layout"), NotifyParentProperty(true)]
    [Description("Title bar height in 96-DPI pixels. Scales automatically with DPI.")]
    public int Height
    {
        get => _height ?? _owner.DefaultTitleBarHeightInternal;
        set
        {
            _height = Math.Clamp(value, 16, 200);
            Changed(true);
        }
    }

    private bool ShouldSerializeHeight() => _height.HasValue && _height != _owner.DefaultTitleBarHeightInternal;

    private void ResetHeight()
    {
        _height = null;
        Changed(true);
    }

    [Category("Appearance"), NotifyParentProperty(true), Description("Caption font. Empty = form font.")]
    public Font Font
    {
        get => _font ?? _owner.Font;
        set
        {
            _font = value;
            Changed(true);
        }
    }

    private bool ShouldSerializeFont() => _font != null;

    private void ResetFont()
    {
        _font = null;
        Changed(true);
    }

    [Category("Appearance"), DefaultValue(TitleTextAlignment.Left), NotifyParentProperty(true)]
    public TitleTextAlignment TextAlign
    {
        get => _textAlign;
        set
        {
            _textAlign = value;
            Changed(true);
        }
    }

    [Category("Appearance"), DefaultValue(true), NotifyParentProperty(true), Description("Shows the caption text.")]
    public bool ShowText
    {
        get => _showText;
        set
        {
            _showText = value;
            Changed(true);
        }
    }

    [Category("Appearance"), DefaultValue(true), NotifyParentProperty(true), Description("Shows the form icon (also requires Form.ShowIcon).")]
    public bool ShowIcon
    {
        get => _showIcon;
        set
        {
            _showIcon = value;
            Changed(true);
        }
    }

    [Category("Layout"), DefaultValue(16), NotifyParentProperty(true)]
    public int IconSize
    {
        get => _iconSize;
        set
        {
            _iconSize = Math.Clamp(value, 8, 64);
            Changed(true);
        }
    }

    [Category("Layout"), DefaultValue(10), NotifyParentProperty(true), Description("Left/right padding around icon and caption.")]
    public int TextPadding
    {
        get => _textPadding;
        set
        {
            _textPadding = Math.Max(0, value);
            Changed(true);
        }
    }

    [Category("Layout"), DefaultValue(46), NotifyParentProperty(true), Description("Width of minimize/maximize/close buttons.")]
    public int ButtonWidth
    {
        get => _buttonWidth;
        set
        {
            _buttonWidth = Math.Clamp(value, 16, 120);
            Changed(true);
        }
    }

    [Category("Layout"), DefaultValue(2), NotifyParentProperty(true), Description("Space between title bar items.")]
    public int ItemSpacing
    {
        get => _itemSpacing;
        set
        {
            _itemSpacing = Math.Max(0, value);
            Changed(true);
        }
    }

    [Category("Appearance"), DefaultValue(1f), NotifyParentProperty(true), Description("Stroke width of caption button glyphs.")]
    public float GlyphThickness
    {
        get => _glyphThickness;
        set
        {
            _glyphThickness = Math.Clamp(value, 0.5f, 4f);
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(0f), NotifyParentProperty(true), Description("Angle of the background gradient when BackColorEnd is set.")]
    public float GradientAngle
    {
        get => _gradientAngle;
        set
        {
            _gradientAngle = value;
            Changed();
        }
    }

    [Category("Behavior"), DefaultValue(true), NotifyParentProperty(true)]
    public bool DoubleClickMaximize
    {
        get => _doubleClickMaximize;
        set => _doubleClickMaximize = value;
    }

    [Category("Appearance"), DefaultValue(false), NotifyParentProperty(true), Description("Draws a line under the title bar.")]
    public bool ShowSeparator
    {
        get => _showSeparator;
        set
        {
            _showSeparator = value;
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(null), NotifyParentProperty(true)]
    public Image? BackgroundImage
    {
        get => _backgroundImage;
        set
        {
            _backgroundImage = value;
            Changed();
        }
    }

    [Category("Appearance"), DefaultValue(ImageLayout.Stretch), NotifyParentProperty(true)]
    public ImageLayout BackgroundImageLayout
    {
        get => _backgroundImageLayout;
        set
        {
            _backgroundImageLayout = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color BackColor
    {
        get => _back;
        set
        {
            _back = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true), Description("Second gradient color. Empty = solid.")]
    public Color BackColorEnd
    {
        get => _backEnd;
        set
        {
            _backEnd = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color InactiveBackColor
    {
        get => _inactiveBack;
        set
        {
            _inactiveBack = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color ForeColor
    {
        get => _fore;
        set
        {
            _fore = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color InactiveForeColor
    {
        get => _inactiveFore;
        set
        {
            _inactiveFore = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color ButtonHoverColor
    {
        get => _buttonHover;
        set
        {
            _buttonHover = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color ButtonPressedColor
    {
        get => _buttonPressed;
        set
        {
            _buttonPressed = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color ButtonGlyphColor
    {
        get => _glyph;
        set
        {
            _glyph = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color CloseHoverColor
    {
        get => _closeHover;
        set
        {
            _closeHover = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color CloseHoverGlyphColor
    {
        get => _closeHoverGlyph;
        set
        {
            _closeHoverGlyph = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color SeparatorColor
    {
        get => _separator;
        set
        {
            _separator = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color ItemHoverColor
    {
        get => _itemHover;
        set
        {
            _itemHover = value;
            Changed();
        }
    }

    [Category("Colors"), NotifyParentProperty(true)]
    public Color ItemCheckedColor
    {
        get => _itemChecked;
        set
        {
            _itemChecked = value;
            Changed();
        }
    }

    private bool ShouldSerializeBackColor() => !_back.IsEmpty;
    private bool ShouldSerializeBackColorEnd() => !_backEnd.IsEmpty;
    private bool ShouldSerializeInactiveBackColor() => !_inactiveBack.IsEmpty;
    private bool ShouldSerializeForeColor() => !_fore.IsEmpty;
    private bool ShouldSerializeInactiveForeColor() => !_inactiveFore.IsEmpty;
    private bool ShouldSerializeButtonHoverColor() => !_buttonHover.IsEmpty;
    private bool ShouldSerializeButtonPressedColor() => !_buttonPressed.IsEmpty;
    private bool ShouldSerializeButtonGlyphColor() => !_glyph.IsEmpty;
    private bool ShouldSerializeCloseHoverColor() => !_closeHover.IsEmpty;
    private bool ShouldSerializeCloseHoverGlyphColor() => !_closeHoverGlyph.IsEmpty;
    private bool ShouldSerializeSeparatorColor() => !_separator.IsEmpty;
    private bool ShouldSerializeItemHoverColor() => !_itemHover.IsEmpty;
    private bool ShouldSerializeItemCheckedColor() => !_itemChecked.IsEmpty;
    private void ResetBackColor() => BackColor = Color.Empty;
    private void ResetBackColorEnd() => BackColorEnd = Color.Empty;
    private void ResetInactiveBackColor() => InactiveBackColor = Color.Empty;
    private void ResetForeColor() => ForeColor = Color.Empty;
    private void ResetInactiveForeColor() => InactiveForeColor = Color.Empty;
    private void ResetButtonHoverColor() => ButtonHoverColor = Color.Empty;
    private void ResetButtonPressedColor() => ButtonPressedColor = Color.Empty;
    private void ResetButtonGlyphColor() => ButtonGlyphColor = Color.Empty;
    private void ResetCloseHoverColor() => CloseHoverColor = Color.Empty;
    private void ResetCloseHoverGlyphColor() => CloseHoverGlyphColor = Color.Empty;
    private void ResetSeparatorColor() => SeparatorColor = Color.Empty;
    private void ResetItemHoverColor() => ItemHoverColor = Color.Empty;
    private void ResetItemCheckedColor() => ItemCheckedColor = Color.Empty;

    public override string ToString() => _visible ? $"{Height}px" : "(Hidden)";
}
