using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed button. Every color per state is editable (FillColors / TextColors / BorderColors),
/// plus corner radius, border width, gradient, image placement and toggle mode. No focus rectangle.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(Click)), DefaultProperty(nameof(Text))]
[Designer("XUI.Design.XButtonDesigner, XUI")]
[XUI.Design.SmartTag(nameof(Text), nameof(Style), nameof(CornerShape), nameof(CornerRadius), nameof(Image), nameof(Enabled))]
[Description("Themed button with per-state colors, rounded corners, gradient, image and toggle support.")]
public class XButton : XControl, IButtonControl
{
    private ButtonStyle _style = ButtonStyle.Standard;
    private int _borderWidth = 1;
    private int _imageTextSpacing = 6;
    private Image? _image;
    private Size _imageSize = Size.Empty;
    private ContentAlignment _textAlign = ContentAlignment.MiddleCenter;
    private ContentAlignment _imageAlign = ContentAlignment.MiddleCenter;
    private TextImageRelation _relation = TextImageRelation.ImageBeforeText;
    private bool _toggle;
    private bool _checked;
    private bool _wordWrap;
    private bool _gradient;
    private bool _isDefault;
    private Color _gradientEnd;
    private float _gradientAngle = 90f;
    private DialogResult _dialogResult;
    private readonly StateColors _fill;
    private readonly StateColors _text;
    private readonly StateColors _border;

    public XButton()
    {
        _fill = NewColors();
        _text = NewColors();
        _border = NewColors();
        Size = new Size(110, 34);
        Cursor = Cursors.Hand;
    }

    protected override Size DefaultSize => new(110, 34);

    public event EventHandler? CheckedChanged;

    #region Properties

    [Category("Appearance"), DefaultValue(ButtonStyle.Standard), Description("Preset color scheme. Explicit colors override it.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public ButtonStyle Style
    {
        get => _style;
        set
        {
            if (_style == value)
            {
                return;
            }

            _style = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(4)]
    [Description("Corner radius/size in logical pixels.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override int CornerRadius
    {
        get => base.CornerRadius;
        set => base.CornerRadius = value;
    }

    [Category("Appearance"), DefaultValue(1)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int BorderWidth
    {
        get => _borderWidth;
        set
        {
            value = Math.Max(0, value);
            if (_borderWidth == value)
            {
                return;
            }

            _borderWidth = value;
            Invalidate();
        }
    }

    [Category("Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Description("Background color per state.")]
    public StateColors FillColors => _fill;

    [Category("Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Description("Text color per state.")]
    public StateColors TextColors => _text;

    [Category("Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Description("Border color per state.")]
    public StateColors BorderColors => _border;

    private bool ShouldSerializeFillColors() => _fill.IsCustomized;
    private bool ShouldSerializeTextColors() => _text.IsCustomized;
    private bool ShouldSerializeBorderColors() => _border.IsCustomized;
    private void ResetFillColors() => _fill.Reset();
    private void ResetTextColors() => _text.Reset();
    private void ResetBorderColors() => _border.Reset();

    [Category("Colors"), DefaultValue(false), Description("Fills with a gradient from the state fill color to GradientEndColor.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool GradientEnabled
    {
        get => _gradient;
        set
        {
            if (_gradient == value)
            {
                return;
            }

            _gradient = value;
            Invalidate();
        }
    }

    [Category("Colors"), Description("Gradient end color. Empty = theme's AccentGradientEnd or a darker fill.")]
    public Color GradientEndColor
    {
        get => _gradientEnd;
        set
        {
            if (_gradientEnd == value)
            {
                return;
            }

            _gradientEnd = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeGradientEndColor() => !_gradientEnd.IsEmpty;
    private void ResetGradientEndColor() => GradientEndColor = Color.Empty;

    [Category("Colors"), DefaultValue(90f)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public float GradientAngle
    {
        get => _gradientAngle;
        set
        {
            if (_gradientAngle == value)
            {
                return;
            }

            _gradientAngle = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(null)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Image? Image
    {
        get => _image;
        set
        {
            _image = value;
            Invalidate();
        }
    }

    [Category("Appearance"), Description("Image draw size. Empty = image's own size (DPI-scaled).")]
    public Size ImageSize
    {
        get => _imageSize;
        set
        {
            _imageSize = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeImageSize() => !_imageSize.IsEmpty;
    private void ResetImageSize() => ImageSize = Size.Empty;

    [Category("Appearance"), DefaultValue(ContentAlignment.MiddleCenter)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public ContentAlignment TextAlign
    {
        get => _textAlign;
        set
        {
            if (_textAlign == value)
            {
                return;
            }

            _textAlign = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(ContentAlignment.MiddleCenter)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public ContentAlignment ImageAlign
    {
        get => _imageAlign;
        set
        {
            if (_imageAlign == value)
            {
                return;
            }

            _imageAlign = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(TextImageRelation.ImageBeforeText)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public TextImageRelation TextImageRelation
    {
        get => _relation;
        set
        {
            if (_relation == value)
            {
                return;
            }

            _relation = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(6)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int ImageTextSpacing
    {
        get => _imageTextSpacing;
        set
        {
            value = Math.Max(0, value);
            if (_imageTextSpacing == value)
            {
                return;
            }

            _imageTextSpacing = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool WordWrap
    {
        get => _wordWrap;
        set
        {
            if (_wordWrap == value)
            {
                return;
            }

            _wordWrap = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Click toggles Checked (pressed look while checked).")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool IsToggle
    {
        get => _toggle;
        set
        {
            if (_toggle == value)
            {
                return;
            }

            _toggle = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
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
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Behavior"), DefaultValue(DialogResult.None)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public DialogResult DialogResult
    {
        get => _dialogResult;
        set => _dialogResult = value;
    }

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), Localizable(true)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set => base.Text = value;
    }

    #endregion

    #region Colors per style

    private (Color fill, Color hover, Color pressed, Color text, Color border) StyleColors()
    {
        var t = Theme;
        return _style switch
        {
            ButtonStyle.Primary => (t.Accent, t.AccentHover, t.AccentPressed, t.AccentText, t.Accent),
            ButtonStyle.Danger => (t.Danger, ColorUtil.Lighten(t.Danger, .1f), ColorUtil.Darken(t.Danger, .12f), Color.White, t.Danger),
            ButtonStyle.Success => (t.Success, ColorUtil.Lighten(t.Success, .1f), ColorUtil.Darken(t.Success, .12f), t.IsDark
                ? Color.Black
                : Color.White, t.Success),
            ButtonStyle.Outline => (Color.Transparent, ColorUtil.WithAlpha(
                t.Accent,
                30), ColorUtil.WithAlpha(t.Accent, 55), t.Accent, t.Accent),
            ButtonStyle.Subtle => (Color.Transparent, ColorUtil.WithAlpha(
                t.Text,
                20), ColorUtil.WithAlpha(t.Text, 35), t.Text, Color.Transparent),
            ButtonStyle.Link => (Color.Transparent, Color.Transparent, Color.Transparent, t.Accent, Color.Transparent),
            _ => (t.Surface, t.SurfaceHover, t.SurfacePressed, t.Text, t.Border),
        };
    }

    #endregion

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var sc = StyleColors();
        float h = HoverProgress.Value;
        bool down = IsPressed || (_toggle && _checked);

        Color fill;
        Color text;
        Color border;
        if (!Enabled)
        {
            // transparent styles (Subtle/Outline/Link) stay transparent when disabled
            fill = _fill.Get(
                VisualState.Disabled,
                sc.fill,
                sc.fill,
                sc.fill,
                sc.fill.A == 0 ? sc.fill : ColorUtil.Blend(sc.fill, t.Window, 0.5f));
            text = _text.Get(VisualState.Disabled, sc.text, sc.text, sc.text, t.TextDisabled);
            border = _border.Get(
                VisualState.Disabled,
                sc.border,
                sc.border,
                sc.border,
                sc.border.A == 0 ? sc.border : ColorUtil.Blend(sc.border, t.Window, 0.5f));
        }
        else if (down)
        {
            fill = _fill.Get(VisualState.Pressed, sc.fill, sc.hover, sc.pressed, sc.fill);
            text = _text.Get(VisualState.Pressed, sc.text, sc.text, sc.text, sc.text);
            border = _border.Get(VisualState.Pressed, sc.border, sc.border, sc.border, sc.border);
        }
        else
        {
            fill = ColorUtil.Blend(
                _fill.Get(VisualState.Normal, sc.fill, sc.hover, sc.pressed, sc.fill),
                _fill.Get(VisualState.Hover, sc.fill, sc.hover, sc.pressed, sc.fill),
                h);
            text = ColorUtil.Blend(
                _text.Get(VisualState.Normal, sc.text, sc.text, sc.text, sc.text),
                _text.Get(VisualState.Hover, sc.text, sc.text, sc.text, sc.text),
                h);
            var bh = _style == ButtonStyle.Standard ? t.BorderHover : sc.border;
            border = ColorUtil.Blend(
                _border.Get(VisualState.Normal, sc.border, bh, sc.border, sc.border),
                _border.Get(VisualState.Hover, sc.border, bh, sc.border, sc.border),
                h);
        }

        if (Focused && Enabled)
        {
            border = _border.Focused.Or(t.BorderFocused);
        }

        var rect = new RectangleF(0, 0, Width, Height);
        float radius = S((float)CornerRadius);
        Color gradEnd = Color.Empty;
        if (_gradient)
        {
            gradEnd = _gradientEnd.Or(t.AccentGradientEnd.Or(ColorUtil.Darken(fill, 0.2f)));
        }
        else if (_style == ButtonStyle.Primary && !t.AccentGradientEnd.IsEmpty && !_fill.IsCustomized)
        {
            gradEnd = ColorUtil.Blend(fill, t.AccentGradientEnd, 1f);
        }

        if (!gradEnd.IsEmpty)
        {
            Painter.FillShape(g, fill, gradEnd, _gradientAngle, rect, radius, CornerShape);
        }
        else
        {
            Painter.FillShape(g, fill, rect, radius, CornerShape);
        }

        if (_borderWidth > 0)
        {
            Painter.DrawShape(g, border, S((float)_borderWidth), rect, radius, CornerShape);
        }

        // Content
        var content = Rectangle.Inflate(ClientRectangle, -S(8), -S(4));
        content = Rectangle.FromLTRB(
            content.Left + Padding.Left,
            content.Top + Padding.Top,
            content.Right - Padding.Right,
            content.Bottom - Padding.Bottom);
        var font = _style == ButtonStyle.Link && IsHovered ? new Font(Font, FontStyle.Underline) : Font;
        try
        {
            LayoutContent(g, content, font, out var imageRect, out var textRect);
            if (_image != null)
            {
                Painter.DrawImage(g, _image, imageRect, Enabled);
            }
            else if (HasGlyph)
            {
                Navigation.GlyphPainter.Draw(g, _glyph, imageRect, text, imageRect.Height);
            }

            if (!string.IsNullOrEmpty(Text))
            {
                TextRenderer.DrawText(
                    g,
                    Text,
                    font,
                    textRect,
                    text,
                    Painter.ToFlags(_textAlign, _wordWrap) | (ShowKeyboardCues ? 0 : TextFormatFlags.HidePrefix));
            }
        }
        finally
        {
            if (!ReferenceEquals(font, Font))
            {
                font.Dispose();
            }
        }
    }

    private void LayoutContent(Graphics g, Rectangle content, Font font, out Rectangle imageRect, out Rectangle textRect)
    {
        imageRect = Rectangle.Empty;
        textRect = content;
        var isz = IconDrawSize();
        if (isz.IsEmpty)
        {
            return;
        }

        int sp = S(_imageTextSpacing);
        if (string.IsNullOrEmpty(Text) || _relation == TextImageRelation.Overlay)
        {
            imageRect = Painter.Align(isz, content, _imageAlign);
            return;
        }

        var ts = TextRenderer.MeasureText(g, Text, font, content.Size, Painter.ToFlags(_textAlign, _wordWrap, ellipsis: false));
        switch (_relation)
        {
            case TextImageRelation.ImageBeforeText:
            case TextImageRelation.TextBeforeImage:
                {
                    int total = isz.Width + sp + ts.Width;
                    var block = Painter.Align(new Size(Math.Min(total, content.Width), content.Height), content, _textAlign);
                    bool imgFirst = _relation == TextImageRelation.ImageBeforeText;
                    int ix = imgFirst ? block.Left : block.Right - isz.Width;
                    imageRect = new Rectangle(ix, content.Top + (content.Height - isz.Height) / 2, isz.Width, isz.Height);
                    textRect = imgFirst
                        ? Rectangle.FromLTRB(imageRect.Right + sp, content.Top, content.Right, content.Bottom)
                        : Rectangle.FromLTRB(content.Left, content.Top, imageRect.Left - sp, content.Bottom);
                    if (_textAlign is ContentAlignment.MiddleCenter or ContentAlignment.TopCenter or ContentAlignment.BottomCenter)
                    {
                        textRect = imgFirst ? new Rectangle(imageRect.Right + sp, content.Top, ts.Width + 2, content.Height)
                                            : new Rectangle(block.Left, content.Top, ts.Width + 2, content.Height);
                    }

                    break;
                }

            default:
                {
                    int total = isz.Height + sp + ts.Height;
                    int top = content.Top + (content.Height - total) / 2;
                    bool imgAbove = _relation == TextImageRelation.ImageAboveText;
                    int iy = imgAbove ? top : top + ts.Height + sp;
                    imageRect = new Rectangle(content.Left + (content.Width - isz.Width) / 2, iy, isz.Width, isz.Height);
                    textRect = imgAbove
                        ? new Rectangle(content.Left, imageRect.Bottom + sp, content.Width, ts.Height)
                        : new Rectangle(content.Left, top, content.Width, ts.Height);
                    break;
                }
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Icon-font glyph (hex code, icon name or character) drawn in the text colour when there is no Image. Click … to pick from the icon library.")]
    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            if (AutoSize)
            {
                Size = GetPreferredSize(Size.Empty);
            }

            Invalidate();
        }
    }

    private string _glyph = "";

    private bool HasGlyph => Navigation.GlyphPainter.Resolve(_glyph).Length > 0;

    /// <summary>
    /// Device-pixel size of the image (or glyph); empty when there is neither.
    /// </summary>
    private Size IconDrawSize()
    {
        if (_image != null)
        {
            if (!_imageSize.IsEmpty)
            {
                return new Size(S(_imageSize.Width), S(_imageSize.Height));
            }

            return _image.HorizontalResolution > 0
                ? new Size(
                    S((int)(_image.Width * 96 / _image.HorizontalResolution)),
                    S((int)(_image.Height * 96 / _image.VerticalResolution)))
                : new Size(S(_image.Width), S(_image.Height));
        }

        if (!HasGlyph)
        {
            return Size.Empty;
        }

        return _imageSize.IsEmpty ? new Size(S(16), S(16)) : new Size(S(_imageSize.Width), S(_imageSize.Height));
    }

    [Category("Layout"), DefaultValue(false), Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Description("Grows the button to fit its text and image.")]
    public override bool AutoSize
    {
        get => base.AutoSize;
        set
        {
            base.AutoSize = value;
            if (value)
            {
                Size = GetPreferredSize(Size.Empty);
            }
        }
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var ts = TextRenderer.MeasureText(Text ?? "", Font, Size.Empty, TextFormatFlags.SingleLine);
        int w = ts.Width + S(16) + Padding.Horizontal;
        int h = ts.Height + S(8) + Padding.Vertical;
        if (IconDrawSize() is { IsEmpty: false } isz)
        {
            if (_relation is TextImageRelation.ImageAboveText or TextImageRelation.TextAboveImage)
            {
                h += isz.Height + S(_imageTextSpacing);
            }
            else if (_relation != TextImageRelation.Overlay)
            {
                w += isz.Width + S(_imageTextSpacing);
            }
        }

        return new Size(Math.Max(w, S(40)), Math.Max(h, S(30)));
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (AutoSize)
        {
            Size = GetPreferredSize(Size.Empty);
        }
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        if (AutoSize)
        {
            Size = GetPreferredSize(Size.Empty);
        }
    }

    #region Click / keyboard / IButtonControl

    protected override void OnClick(EventArgs e)
    {
        if (_toggle)
        {
            Checked = !Checked;
        }

        var form = FindForm();
        if (form != null && _dialogResult != DialogResult.None)
        {
            form.DialogResult = _dialogResult;
        }

        base.OnClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            PerformClick();
            e.Handled = true;
        }
    }

    protected override bool ProcessMnemonic(char charCode)
    {
        if (CanSelect && IsMnemonic(charCode, Text))
        {
            PerformClick();
            return true;
        }

        return base.ProcessMnemonic(charCode);
    }

    public void NotifyDefault(bool value)
    {
        _isDefault = value;
        Invalidate();
    }

    [Browsable(false)]
    public bool IsDefault => _isDefault;

    public void PerformClick()
    {
        if (CanSelect || Enabled)
        {
            OnClick(EventArgs.Empty);
        }
    }

    #endregion
}
