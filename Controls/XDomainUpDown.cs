using System.ComponentModel;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Domain up-down with themed colors and a flat 1px border.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Text), nameof(ReadOnly), nameof(Wrap), nameof(BorderColor), nameof(BorderWidth))]
[Description("Domain up-down with themed colors and a flat border.")]
public class XDomainUpDown : DomainUpDown
{
    private Color _borderColor = Color.Empty;
    private int _borderWidth = 1;

    public XDomainUpDown()
    {
        DoubleBuffered = true;
        BorderStyle = BorderStyle.None;
        var t = ThemeManager.Current;
        if (!t.Window.IsEmpty)
        {
            BackColor = t.Window;
        }

        if (!t.Text.IsEmpty)
        {
            ForeColor = t.Text;
        }
    }

    [Category("Appearance")]
    [Description("Border color. Empty = theme border.")]
    public Color BorderColor
    {
        get => _borderColor;
        set
        {
            _borderColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeBorderColor() => !_borderColor.IsEmpty;
    private void ResetBorderColor() => BorderColor = Color.Empty;

    [Category("Appearance"), DefaultValue(1)]
    [Description("Border width in pixels (1 = super flat). 0 = no border.")]
    public int BorderWidth
    {
        get => _borderWidth;
        set
        {
            _borderWidth = Math.Clamp(value, 0, 16);
            Invalidate();
        }
    }

    protected override bool ShowFocusCues => false;
    protected override bool ShowKeyboardCues => false;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_borderWidth <= 0)
        {
            return;
        }

        var c = _borderColor.IsEmpty ? ThemeManager.Current.Border : _borderColor;
        if (c.IsEmpty)
        {
            c = Color.Gray;
        }

        using var pen = new Pen(c, _borderWidth);
        var r = new Rectangle(_borderWidth / 2, _borderWidth / 2, Math.Max(0, Width - _borderWidth), Math.Max(0, Height - _borderWidth));
        e.Graphics.DrawRectangle(pen, r);
    }
}
