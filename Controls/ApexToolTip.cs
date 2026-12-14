using System.ComponentModel;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Theme-aware tooltip. Drop-in replacement for <see cref="ToolTip"/>.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XComponentSmartTagDesigner))]
[XUI.Design.SmartTag("BackColor", "ForeColor", "BorderColor", "Font", "InitialDelay", "AutoPopDelay")]
public class XToolTip : ToolTip
{
    private Color _back;
    private Color _fore;
    private Color _border;
    private Font? _font;

    public XToolTip()
    {
        Init();
    }

    public XToolTip(IContainer container) : base(container)
    {
        Init();
    }

    private void Init()
    {
        OwnerDraw = true;
        Draw += OnDrawTip;
        Popup += OnPopupTip;
    }

    [Category("Appearance")]
    public new Color BackColor
    {
        get => _back;
        set => _back = value;
    }

    [Category("Appearance")]
    public new Color ForeColor
    {
        get => _fore;
        set => _fore = value;
    }

    [Category("Appearance")]
    public Color BorderColor
    {
        get => _border;
        set => _border = value;
    }

    [Category("Appearance"), DefaultValue(null)]
    public Font? Font
    {
        get => _font;
        set => _font = value;
    }

    private bool ShouldSerializeBackColor() => !_back.IsEmpty;
    private bool ShouldSerializeForeColor() => !_fore.IsEmpty;
    private bool ShouldSerializeBorderColor() => !_border.IsEmpty;
    private void ResetBackColor() => _back = Color.Empty;
    private void ResetForeColor() => _fore = Color.Empty;
    private void ResetBorderColor() => _border = Color.Empty;

    private Font EffectiveFont => _font ?? SystemFonts.MessageBoxFont ?? Control.DefaultFont;

    private string? _pending;

    /// <summary>
    /// Shows a tooltip for an arbitrary region (used for owner-drawn items).
    /// </summary>
    public void ShowAt(string text, IWin32Window window, Point clientPoint, int durationMs = 5000)
    {
        _pending = text;
        Show(text, window, clientPoint, durationMs);
    }

    private void OnPopupTip(object? sender, PopupEventArgs e)
    {
        var text = e.AssociatedControl != null ? GetToolTip(e.AssociatedControl) : null;
        if (string.IsNullOrEmpty(text))
        {
            text = _pending;
        }

        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var sz = TextRenderer.MeasureText(text, EffectiveFont, new Size(400, 0), TextFormatFlags.WordBreak);
        e.ToolTipSize = new Size(sz.Width + 16, sz.Height + 10);
    }

    private void OnDrawTip(object? sender, DrawToolTipEventArgs e)
    {
        var t = ThemeManager.Current;
        using (var b = new SolidBrush(_back.Or(t.MenuBack)))
        {
            e.Graphics.FillRectangle(b, e.Bounds);
        }

        using (var p = new Pen(_border.Or(t.MenuBorder)))
        {
            e.Graphics.DrawRectangle(p, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
        }

        var r = Rectangle.Inflate(e.Bounds, -8, -5);
        TextRenderer.DrawText(e.Graphics, e.ToolTipText, EffectiveFont, r, _fore.Or(t.Text),
            TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}
