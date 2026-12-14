using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Editors;

/// <summary>
/// Lightweight virtual list used inside drop-downs: owner-drawn rows, section headers, hot tracking and a themed
/// scroll bar. Thousands of rows are fine (only visible rows are drawn).
/// </summary>
[ToolboxItem(false)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag("RowHeight", "Font", "Dock")]
public partial class XItemList : XControl
{
    private List<Item> _items = [];
    private int _rowHeight = 28;
    private int _top;
    private int _hot = -1;
    private int _selected = -1;

    private readonly XScrollBar _scroll = new()
    {
        Orientation = Orientation.Vertical,
        Dock = DockStyle.Right
    };

    public XItemList()
    {
        _scroll.Width = S(12);
        _scroll.ValueChanged += (_, _) =>
        {
            _top = _scroll.Value;
            Invalidate();
        };
        Controls.Add(_scroll);
    }

    public event EventHandler? ItemClick;
    public event EventHandler? SelectedIndexChanged;

    /// <summary>
    /// Custom row painter (graphics, item, row bounds, text color). Null = plain text.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Graphics, Item, Rectangle, Color>? DrawItem
 { get; set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<Item> Items
    {
        get => _items;
        set
        {
            _items = value ?? [];
            _hot = -1;
            _selected = -1;
            _top = 0;
            UpdateScroll();
            Invalidate();
        }
    }

    [DefaultValue(28)]
    public int RowHeight
    {
        get => _rowHeight;
        set
        {
            _rowHeight = Math.Clamp(value, 12, 200);
            UpdateScroll();
            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selected;
        set
        {
            int v = value < 0 || value >= _items.Count || _items[value].IsHeader ? -1 : value;
            if (v == _selected)
            {
                return;
            }

            _selected = v;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Browsable(false)]
    public Item? SelectedItem => _selected >= 0 ? _items[_selected] : null;

    [Browsable(false)]
    public int VisibleRows => Math.Max(1, Height / S(_rowHeight));

    public void MoveSelection(int delta)
    {
        if (_items.Count == 0)
        {
            return;
        }

        int i = _selected < 0 ? (delta > 0 ? -1 : _items.Count) : _selected;
        int dir = Math.Sign(delta);
        int steps = Math.Abs(delta);
        int last = _selected;
        while (steps > 0)
        {
            i += dir;
            if (i < 0 || i >= _items.Count)
            {
                break;
            }

            if (!_items[i].IsHeader)
            {
                last = i;
                steps--;
            }
        }

        SelectedIndex = last;
        EnsureVisible(last);
    }

    public void EnsureVisible(int index)
    {
        if (index < 0)
        {
            return;
        }

        if (index < _top)
        {
            _top = index;
        }
        else if (index >= _top + VisibleRows)
        {
            _top = index - VisibleRows + 1;
        }

        UpdateScroll();
        Invalidate();
    }

    private void UpdateScroll()
    {
        int vis = VisibleRows;
        _top = Math.Clamp(_top, 0, Math.Max(0, _items.Count - vis));
        _scroll.Visible = _items.Count > vis;
        _scroll.Maximum = Math.Max(0, _items.Count - 1);
        _scroll.LargeChange = vis;
        _scroll.Value = _top;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScroll();
    }

    private int IndexAt(Point p)
    {
        int i = _top + p.Y / S(_rowHeight);
        return i >= 0 && i < _items.Count ? i : -1;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.MenuBack))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        int rh = S(_rowHeight);
        int w = Width - (_scroll.Visible ? _scroll.Width : 0);
        for (int i = _top, y = 0; i < _items.Count && y < Height; i++, y += rh)
        {
            var item = _items[i];
            var r = new Rectangle(0, y, w, rh);
            if (item.IsHeader)
            {
                using var hf = new Font(Font, FontStyle.Bold);
                TextRenderer.DrawText(
                    g,
                    item.Text.ToUpperInvariant(),
                    hf,
                    Rectangle.FromLTRB(S(10), y, w, y + rh),
                    t.TextMuted,
                    TextFormatFlags.Bottom | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
                continue;
            }

            bool sel = i == _selected;
            bool hot = i == _hot;
            if (sel)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 70), new RectangleF(S(4), y + 1, w - S(8), rh - 2), S(4f), CornerShape);
            }
            else if (hot)
            {
                Painter.FillShape(g, t.MenuHover, new RectangleF(S(4), y + 1, w - S(8), rh - 2), S(4f), CornerShape);
            }

            if (sel)
            {
                Painter.FillShape(g, t.Accent, new RectangleF(S(4), y + rh / 4f, S(3f), rh / 2f), S(1.5f), CornerShape);
            }

            if (DrawItem != null)
            {
                DrawItem(g, item, r, t.Text);
            }
            else
            {
                TextRenderer.DrawText(
                    g,
                    item.Text,
                    Font,
                    Rectangle.FromLTRB(S(10), y, w - S(6), y + rh),
                    t.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int i = IndexAt(e.Location);
        if (i >= 0 && _items[i].IsHeader)
        {
            i = -1;
        }

        if (i != _hot)
        {
            _hot = i;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int i = IndexAt(e.Location);
        if (e.Button != MouseButtons.Left || i < 0 || _items[i].IsHeader)
        {
            return;
        }

        SelectedIndex = i;
        ItemClick?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _top -= Math.Sign(e.Delta) * 3;
        UpdateScroll();
        Invalidate();
    }
}
