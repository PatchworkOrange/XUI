using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Layout;

/// <summary>
/// Hidden layout items (drag back in) and a palette of new ones; also the drop zone that hides items.
/// </summary>
[System.ComponentModel.ToolboxItem(false)]
internal sealed class LayoutElementList : XControl
{
    private XLayoutControl _owner = null!;

    private readonly (string Text, Func<LayoutElement> Make)[] _palette =
    [
        ("Empty space", () => new LayoutEmptySpace()), ("Separator", () => new LayoutSeparator()), ("Splitter", () => new LayoutSplitter()),
            ("Label", () => new LayoutLabel("Label")), ("Group", () => new LayoutGroup(LayoutDirection.Vertical, "Group")),
            ("Tabs", () => { var t = new LayoutTabbedGroup(); t.AddPage("Page 1"); t.AddPage("Page 2"); return t; }),
        ];

    private int _hot = -1;
    private int _down = -1;
    private Point _downPoint;
    private bool _dropHot;

    public LayoutElementList()
    {
        AllowDrop = true;
        AnimationDuration = 0;
    }

    public LayoutElementList(XLayoutControl owner)
        : this()
    {
        _owner = owner;
    }

    /// <summary>
    /// The layout control being customized (set at run time).
    /// </summary>
    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public XLayoutControl LayoutOwner
    {
        get => _owner;
        set
        {
            _owner = value;
            Invalidate();
        }
    }

    private int RowH => S(30);
    private int HeadH => S(32);

    private List<(int Index, Rectangle Bounds, string Text, bool Header)> Rows()
    {
        var rows = new List<(int, Rectangle, string, bool)>();
        if (_owner == null)
        {
            return rows;
        }

        int y = S(4);
        rows.Add((-1, new Rectangle(0, y, Width, HeadH), "Hidden items", true));
        y += HeadH;
        var hidden = _owner.HiddenElements;
        if (hidden.Count == 0)
        {
            rows.Add((-2, new Rectangle(0, y, Width, RowH), "Drop items here to hide them", false));
            y += RowH;
        }

        for (int i = 0; i < hidden.Count; i++)
        {
            rows.Add((i, new Rectangle(0, y, Width, RowH), Describe(hidden[i]), false));
            y += RowH;
        }

        y += S(8);
        rows.Add((-1, new Rectangle(0, y, Width, HeadH), "Add to the layout", true));
        y += HeadH;
        for (int i = 0; i < _palette.Length; i++)
        {
            rows.Add((1000 + i, new Rectangle(0, y, Width, RowH), _palette[i].Text, false));
            y += RowH;
        }

        return rows;
    }

    private static string Describe(LayoutElement e) => e switch
    {
        LayoutItem i => i.Text.Length > 0 ? i.Text : i.Name,
        LayoutGroup g => (g.Text.Length > 0 ? g.Text : "Group") + $" ({g.Descendants().OfType<LayoutItem>().Count()} items)",
        _ => e.GetType().Name.Replace("Layout", ""),
    };

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(_dropHot ? ColorUtil.Blend(t.Window, t.Accent, 0.12f) : t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        using var bold = new Font(Font, FontStyle.Bold);
        foreach (var (index, r, text, header) in Rows())
        {
            if (header)
            {
                TextRenderer.DrawText(
                    g,
                    text,
                    bold,
                    Rectangle.FromLTRB(S(12), r.Top, r.Right - S(8), r.Bottom),
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                continue;
            }

            if (index == -2)
            {
                TextRenderer.DrawText(
                    g,
                    text,
                    Font,
                    Rectangle.FromLTRB(S(16), r.Top, r.Right - S(8), r.Bottom),
                    t.TextDisabled,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                continue;
            }

            var row = Rectangle.Inflate(r, -S(6), -S(2));
            if (index == _hot)
            {
                Painter.FillShape(g, t.MenuHover, row, S(4f), CornerShape);
            }

            var glyph = index >= 1000 ? "" : "";
            TextRenderer.DrawText(
                g,
                glyph,
                Navigation.GlyphPainter.GetFont(Font.Height * 0.8f),
                new Rectangle(row.Left + S(6), row.Top, S(20), row.Height),
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(
                g,
                text,
                Font,
                Rectangle.FromLTRB(row.Left + S(30), row.Top, row.Right - S(4), row.Bottom),
                t.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
    }

    private int IndexAt(Point p)
    {
        foreach (var (i, r, _, h) in Rows())
        {
            if (!h && i >= 0 && r.Contains(p))
            {
                return i;
            }
        }

        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_down >= 0 && e.Button == MouseButtons.Left)
        {
            var sz = SystemInformation.DragSize;
            if (Math.Abs(e.X - _downPoint.X) < sz.Width && Math.Abs(e.Y - _downPoint.Y) < sz.Height)
            {
                return;
            }

            var el = _down >= 1000
                ? _palette[_down - 1000].Make()
                : _down < _owner.HiddenElements.Count ? _owner.HiddenElements[_down] : null;
            _down = -1;
            if (el != null)
            {
                DoDragDrop(new DataObject(XLayoutControl.DragFormat, el), DragDropEffects.Move);
            }

            return;
        }

        int hot = IndexAt(e.Location);
        if (hot != _hot)
        {
            _hot = hot;
            Invalidate();
        }

        Cursor = hot >= 0 ? Cursors.SizeAll : Cursors.Default;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _down = IndexAt(e.Location);
        _downPoint = e.Location;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _down = -1;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        Invalidate();
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        var el = e.Data?.GetData(XLayoutControl.DragFormat) as LayoutElement;
        bool ok = el != null && el.Parent != null; // only elements in the layout can be hidden
        e.Effect = ok ? DragDropEffects.Move : DragDropEffects.None;
        if (ok != _dropHot)
        {
            _dropHot = ok;
            Invalidate();
        }
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        _dropHot = false;
        Invalidate();
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        _dropHot = false;
        if (e.Data?.GetData(XLayoutControl.DragFormat) is LayoutElement el && el.Parent != null)
        {
            _owner.PushUndo();
            _owner.HideElement(el);
        }

        Invalidate();
    }
}
