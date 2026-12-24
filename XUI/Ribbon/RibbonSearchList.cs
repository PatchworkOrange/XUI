using XUI.Controls;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Ribbon;

internal sealed class RibbonSearchList : XControl
{
    private readonly XRibbon _ribbon;

    private List<XRibbonItem> _items = new List<XRibbonItem>();

    private int _sel;

    private int RowH => Math.Max(S(32), Font.Height * 2 + S(6));

    public int PreferredHeight => _items.Count * RowH + S(26) + 2;

    public XRibbonItem? Selected => (_sel >= 0 && _sel < _items.Count) ? _items[_sel] : null;

    public event EventHandler<XRibbonItem>? Picked;

    public RibbonSearchList(XRibbon ribbon)
    {
        _ribbon = ribbon;
        SetStyle(ControlStyles.Selectable, value: false);
        AnimationDuration = 0;
    }

    public void SetItems(List<XRibbonItem> items)
    {
        _items = items;
        _sel = 0;
        Invalidate();
    }

    public new void Move(int d)
    {
        if (_items.Count != 0)
        {
            _sel = (_sel + d + _items.Count) % _items.Count;
            Invalidate();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(theme.MenuBack))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        TextRenderer.DrawText(
            graphics,
            "Commands",
            Font,
            new Rectangle(S(10), 0, Width, S(24)),
            theme.TextMuted,
            TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
        int num = S(24);
        int num2 = 0;
        while (num2 < _items.Count)
        {
            XRibbonItem xRibbonItem = _items[num2];
            Rectangle rect = new Rectangle(1, num, Width - 2, RowH);
            if (num2 == _sel)
            {
                Painter.FillShape(graphics, theme.MenuHover, Rectangle.Inflate(rect, -S(3), -1), S(4), CornerShape);
            }

            Rectangle rectangle = new Rectangle(S(10), num + (RowH - S(20)) / 2, S(20), S(20));
            Image? image = xRibbonItem.SmallIcon(rectangle.Width);
            if (image != null)
            {
                Painter.DrawImage(graphics, image, rectangle, xRibbonItem.Enabled);
            }
            else
            {
                GlyphPainter.Draw(
                    graphics,
                    (xRibbonItem is XRibbonColorItem) ? "E8D3" : "E8FD",
                    rectangle,
                    (xRibbonItem is XRibbonColorItem { SelectedColor: { IsEmpty: false } } xRibbonColorItem)
                        ? xRibbonColorItem.SelectedColor
                        : theme.TextMuted,
                    S(14));
            }

            int num3 = rectangle.Right + S(10);
            TextRenderer.DrawText(
                graphics,
                xRibbonItem.Text,
                Font,
                new Rectangle(num3, num + S(3), Width - num3 - S(8), Font.Height),
                xRibbonItem.Enabled ? theme.Text : theme.TextDisabled,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            string text = xRibbonItem.Group?.Page?.Text + " › " + xRibbonItem.Group?.Text;
            TextRenderer.DrawText(
                graphics,
                text,
                Font,
                new Rectangle(num3, num + S(3) + Font.Height, Width - num3 - S(8), Font.Height),
                theme.TextMuted,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            num2++;
            num += RowH;
        }

        using Pen pen = new Pen(theme.MenuBorder);
        graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    private int IndexAt(int y)
    {
        int num = (y - S(24)) / RowH;
        return (y < S(24) || num >= _items.Count) ? (-1) : num;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int num = IndexAt(e.Y);
        if (num >= 0 && num != _sel)
        {
            _sel = num;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int num = IndexAt(e.Y);
        if (num >= 0 && e.Button == MouseButtons.Left)
        {
            Picked?.Invoke(this, _items[num]);
        }
    }
}
