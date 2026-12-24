using System.ComponentModel;
using XUI.Theming;

namespace XUI.Controls;

[ToolboxItem(true)]
[Designer("XUI.Design.XLabelDesigner, XUI")]
[Description("Themed label with typographic presets (Title, Heading, Caption...).")]
public class XLabel : Label
{
    private LabelStyle _style = LabelStyle.Normal;
    private Color _customFore;
    private Font? _presetFont;

    public XLabel()
    {
        AutoSize = true;
        BackColor = Color.Transparent;
        ThemeManager.ThemeChanged += OnTheme;
    }

    [Category("Appearance"), DefaultValue(LabelStyle.Normal), Description("Typographic preset. Font and color follow the theme unless set explicitly.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public LabelStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            ApplyStyleFont();
            Invalidate();
        }
    }

    [DefaultValue(typeof(Color), "Transparent")]
    public override Color BackColor
    {
        get => base.BackColor;
        set => base.BackColor = value;
    }

    public override Color ForeColor
    {
        get => _customFore.IsEmpty ? StyleColor() : _customFore;
        set
        {
            _customFore = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeForeColor() => !_customFore.IsEmpty;
    public override void ResetForeColor() => ForeColor = Color.Empty;

    private Color StyleColor()
    {
        var t = ThemeManager.Current;
        return _style switch
        {
            LabelStyle.Muted or LabelStyle.Caption => t.TextMuted,
            LabelStyle.Accent => t.Accent,
            _ => t.Text,
        };
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (_style != LabelStyle.Normal)
        {
            ApplyStyleFont();
        }
    }

    protected override void OnParentFontChanged(EventArgs e)
    {
        base.OnParentFontChanged(e);
        if (_style != LabelStyle.Normal)
        {
            ApplyStyleFont();
        }
    }

    private void ApplyStyleFont()
    {
        var baseFont = Parent?.Font ?? DefaultFont;
        float baseSize = baseFont.Size;
        var family = baseFont.FontFamily;
        Font? f = _style switch
        {
            LabelStyle.Title => new Font(family, baseSize * 2.2f, FontStyle.Bold),
            LabelStyle.Subtitle => new Font(family, baseSize * 1.6f, FontStyle.Regular),
            LabelStyle.Heading => new Font(family, baseSize * 1.25f, FontStyle.Bold),
            LabelStyle.Caption => new Font(family, baseSize * 0.85f, FontStyle.Regular),
            _ => null,
        };
        var previous = _presetFont;
        _presetFont = f;
        if (f != null)
        {
            Font = f;
        }
        else
        {
            ResetFont();
        }

        previous?.Dispose();
    }

    private void OnTheme(object? s, EventArgs e)
    {
        if (!IsDisposed)
        {
            Invalidate();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemeManager.ThemeChanged -= OnTheme;
        }

        base.Dispose(disposing);
        if (disposing)
        {
            _presetFont?.Dispose();
            _presetFont = null;
        }
    }
}
