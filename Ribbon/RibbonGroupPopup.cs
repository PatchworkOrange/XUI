using XUI.Controls;
using XUI.Theming;

namespace XUI.Ribbon;

internal sealed class RibbonGroupPopup : XControl
{
    private readonly XRibbon _ribbon;

    private readonly XRibbonGroup _group;

    private readonly List<(XRibbonItem Item, Rectangle Bounds)> _items = new List<(XRibbonItem, Rectangle)>();

    private readonly Dictionary<XRibbonItem, XRibbon.ItemMode> _modes = new Dictionary<XRibbonItem, XRibbon.ItemMode>();

    private readonly Rectangle _bounds;

    private readonly Rectangle _launcher;

    private object? _hover;

    private object? _pressed;

    public event EventHandler? CloseRequested;

    public RibbonGroupPopup(XRibbon ribbon, XRibbonGroup group)
    {
        _ribbon = ribbon;
        _group = group;
        Font = ribbon.Font;
        AnimationDuration = 0;
        int panelHeightPx = ribbon.PanelHeightPx;
        int num = S(22);
        int contentH = panelHeightPx - num - S(6);
        using Graphics g = ribbon.CreateGraphics();
        int num2 = ribbon.LayoutGroup(g, group, 0, 0, S(4), contentH, _items, _modes, galleriesAsButtons: true);
        _bounds = new Rectangle(0, 0, num2 + S(2), panelHeightPx);
        _launcher = (group.ShowDialogLauncher
            ? new Rectangle(_bounds.Right - S(18), _bounds.Bottom - num + S(3), S(14), S(14))
            : Rectangle.Empty);
        Size = new Size(_bounds.Width + S(4), _bounds.Height);
        foreach (var (xRibbonItem, itemRect) in _items)
        {
            if (xRibbonItem is XRibbonEditItem e && xRibbonItem.Visible)
            {
                ribbon.HostEditor(e, this, itemRect);
            }
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(_ribbon.PanelColor.Or(theme.RibbonBack)))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        using (Pen pen = new Pen(_ribbon.BorderColor.Or(theme.RibbonGroupSeparator)))
        {
            graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        _ribbon.PaintGroupCaption(
            graphics,
            _group,
            _bounds,
            _launcher,
            _ribbon.GroupCaptionColor.Or(theme.RibbonGroupCaption),
            _hover == _group);
        Color sepColor = _ribbon.GroupSeparatorColor.Or(theme.RibbonGroupSeparator);
        foreach (var (xRibbonItem, r) in _items)
        {
            _ribbon.PaintItem(
                graphics,
                xRibbonItem,
                r,
                _modes.TryGetValue(xRibbonItem, out var value) ? value : XRibbon.ItemMode.Large,
                _hover,
                _pressed,
                sepColor);
        }
    }

    private object? Hit(Point p)
    {
        if (_launcher.Contains(p))
        {
            return _group;
        }

        foreach (var (xRibbonItem, r) in _items)
        {
            if (r.Contains(p) && xRibbonItem.Style != RibbonItemStyle.Separator)
            {
                XRibbon.ItemMode itemMode = (_modes.TryGetValue(xRibbonItem, out var value) ? value : XRibbon.ItemMode.Large);
                if (xRibbonItem.Style == RibbonItemStyle.SplitButton
                    && itemMode != XRibbon.ItemMode.IconOnly
                    && _ribbon.SplitArrowBounds(r, itemMode).Contains(p))
                {
                    return new XRibbon.SplitPart(xRibbonItem);
                }

                return xRibbonItem;
            }
        }

        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        object obj = Hit(e.Location);
        if (!object.Equals(obj, _hover))
        {
            _hover = obj;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _pressed = Hit(e.Location);
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        object pressed = _pressed;
        _pressed = null;
        Invalidate();
        if (pressed == null || !object.Equals(Hit(e.Location), pressed))
        {
            return;
        }

        XRibbon.SplitPart sp = pressed as XRibbon.SplitPart;
        if ((object)sp != null)
        {
            Rectangle item = _items.First(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == sp.Item).Bounds;
            Rectangle r = _ribbon.RectangleToClient(RectangleToScreen(item));
            CloseRequested?.Invoke(this, EventArgs.Empty);
            _ribbon.ShowSplitDropDown(sp.Item, _ribbon, r);
        }
        else
        {
            if (pressed is XRibbonEditItem)
            {
                return;
            }

            if (pressed is XRibbonGroup xRibbonGroup)
            {
                CloseRequested?.Invoke(this, EventArgs.Empty);
                xRibbonGroup.RaiseDialogLauncher();
                return;
            }

            XRibbonGallery gallery = pressed as XRibbonGallery;
            if (gallery != null)
            {
                Rectangle item2 = _items.First(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == gallery).Bounds;
                Rectangle value = _ribbon.RectangleToClient(RectangleToScreen(item2));
                CloseRequested?.Invoke(this, EventArgs.Empty);
                _ribbon.ShowGalleryDropDown(gallery, null, value);
                return;
            }

            XRibbonItem item3 = pressed as XRibbonItem;
            if (item3 != null)
            {
                Rectangle item4 = _items.First(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == item3).Bounds;
                CloseRequested?.Invoke(this, EventArgs.Empty);
                if (item3.Style == RibbonItemStyle.DropDown && item3.DropDownMenu != null)
                {
                    item3.DropDownMenu.Show(this, new Point(item4.Left, item4.Bottom));
                }

                item3.PerformClick();
            }
        }
    }
}
