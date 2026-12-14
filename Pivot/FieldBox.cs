using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Pivot;

/// <summary>
/// A list of fields (all of them with check boxes, or one area's) with drag-and-drop.
/// </summary>
internal sealed class FieldBox : XControl
{
    private XPivotGrid _pivot = null!;
    private PivotArea? _area;
    private string _title = "";

    private readonly XScrollBar _bar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private List<PivotField> _items = [];
    private string _search = "";
    private int _top;
    private int _hot = -1;
    private int _insert = -1;
    private Point _press;
    private PivotField? _pressed;

    public FieldBox()
    {
        AllowDrop = true;
        _bar.Scroll += (_, _) =>
        {
            _top = _bar.Value;
            Invalidate();
        };
        Controls.Add(_bar);
    }

    public FieldBox(XPivotGrid pivot, PivotArea? area, string title)
        : this()
    {
        _pivot = pivot;
        _area = area;
        _title = title;
    }

    /// <summary>
    /// The heading drawn above the list (empty = none, for the all-fields list).
    /// </summary>
    [Category("Appearance"), DefaultValue("")]
    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? "";
            Invalidate();
        }
    }

    /// <summary>
    /// The pivot area this box shows (none = every field, with check boxes).
    /// </summary>
    [Category("Behavior"), DefaultValue(null)]
    public PivotArea? Area
    {
        get => _area;
        set
        {
            _area = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The pivot grid whose fields are listed (set at run time).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XPivotGrid Pivot
    {
        get => _pivot;
        set
        {
            _pivot = value;
            Reload();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Search
    {
        get => _search;
        set
        {
            _search = value ?? "";
            Reload();
        }
    }

    private int RowH => Math.Max(S(26), Font.Height + S(8));
    private int HeadH => _title.Length > 0 ? S(26) : 0;
    private int Capacity => Math.Max(1, (Height - HeadH - 2) / RowH);

    public void Reload()
    {
        if (_pivot == null)
        {
            return;
        }

        _items = _area is PivotArea a
            ? _pivot.Fields.InArea(a)
            : _pivot.Fields
                .Where(f => f.VisibleInFieldList
                    && (_search.Length == 0 || f.DisplayCaption.Contains(_search, StringComparison.CurrentCultureIgnoreCase)))
                .ToList();
        UpdateBar();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _bar.SetBounds(Width - S(11) - 1, HeadH + 1, S(11), Math.Max(0, Height - HeadH - 2));
        UpdateBar();
    }

    private void UpdateBar()
    {
        _bar.Maximum = Math.Max(0, _items.Count - 1);
        _bar.LargeChange = Capacity;
        _bar.Visible = _items.Count > Capacity;
        _top = Math.Clamp(_top, 0, Math.Max(0, _items.Count - Capacity));
        _bar.Value = Math.Clamp(_top, 0, _bar.MaxValue);
    }

    private int IndexAt(int y)
    {
        int i = _top + (y - HeadH - 1) / RowH;
        return y < HeadH || i < 0 || i >= _items.Count ? -1 : i;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.InputBack))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        if (HeadH > 0)
        {
            using (var hb = new SolidBrush(ColorUtil.Blend(t.InputBack, t.Text, 0.06f)))
            {
                g.FillRectangle(hb, 0, 0, Width, HeadH);
            }

            TextRenderer.DrawText(
                g,
                _title,
                Font,
                new Rectangle(S(8), 0, Width - S(16), HeadH),
                t.TextMuted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        int rh = RowH;
        int right = Width - 1 - (_bar.Visible ? _bar.Width + S(2) : 0);
        for (int i = _top; i < Math.Min(_items.Count, _top + Capacity + 1); i++)
        {
            var f = _items[i];
            var r = new Rectangle(1, HeadH + 1 + (i - _top) * rh, right - 1, rh);
            if (i == _hot)
            {
                using (var hb = new SolidBrush(t.MenuHover))
                {
                    g.FillRectangle(hb, r);
                }
            }

            int x = r.Left + S(8);
            if (_area == null)
            {
                int s = S(16);
                var box = new Rectangle(x, r.Top + (rh - s) / 2, s, s);
                if (f.Area != PivotArea.Hidden)
                {
                    Painter.FillShape(g, t.Accent, box, S(3), CornerShape);
                    using var pen = new Pen(t.AccentText, Math.Max(1f, S(1) * 1.6f));
                    g.DrawLines(
                        pen,
                        [
                            new PointF(box.X + s * .25f, box.Y + s * .52f),
                            new PointF(box.X + s * .43f, box.Y + s * .70f),
                            new PointF(box.X + s * .76f, box.Y + s * .32f)]);
                }
                else
                {
                    Painter.DrawShape(g, t.TextMuted, 1.2f, box, S(3), CornerShape);
                }

                x = box.Right + S(8);
                if (f.Area != PivotArea.Hidden)
                {
                    TextRenderer.DrawText(g, f.Area switch
                    {
                        PivotArea.Row => "Rows",
                        PivotArea.Column => "Columns",
                        PivotArea.Data => "Values",
                        _ => "Filters"
                    }, Font, Rectangle.FromLTRB(
                        x,
                        r.Top,
                        r.Right - S(6),
                        r.Bottom), t.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }
            }

            string text = _area == PivotArea.Data ? f.DataCaption : f.DisplayCaption;
            TextRenderer.DrawText(
                g,
                text,
                Font,
                Rectangle.FromLTRB(x, r.Top, r.Right - S(70), r.Bottom),
                t.Text,
                TextFormatFlags.Left
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.PreserveGraphicsClipping);
            if (_area != null && f.IsFiltered)
            {
                TextRenderer.DrawText(
                    g,
                    "filtered",
                    Font,
                    Rectangle.FromLTRB(x, r.Top, r.Right - S(6), r.Bottom),
                    t.Accent,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
        }

        if (_items.Count == 0 && _area != null)
        {
            TextRenderer.DrawText(
                g,
                "Drop fields here",
                Font,
                Rectangle.FromLTRB(0, HeadH, Width, Height),
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        if (_insert >= 0)
        {
            int y = HeadH + 1 + (Math.Min(_insert, _items.Count) - _top) * rh;
            using var ib = new SolidBrush(t.Accent);
            g.FillRectangle(ib, S(4), y - S(1), right - S(8), S(3));
        }

        using var p = new Pen(t.InputBorder);
        g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_pressed != null
            && e.Button == MouseButtons.Left
            && (Math.Abs(e.X - _press.X) > SystemInformation.DragSize.Width
                || Math.Abs(e.Y - _press.Y) > SystemInformation.DragSize.Height))
        {
            var f = _pressed;
            _pressed = null;
            if (f.AllowDrag)
            {
                DoDragDrop(new DataObject(XPivotGrid.DragFormat, f), DragDropEffects.Move);
            }

            return;
        }

        int h = IndexAt(e.Y);
        if (h != _hot)
        {
            _hot = h;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int i = IndexAt(e.Y);
        if (i < 0 || e.Button != MouseButtons.Left)
        {
            return;
        }

        var f = _items[i];
        if (_area == null && e.X < S(30))
        {
            // the check box: on puts numbers in Values and the rest in Rows; off hides
            if (f.Area == PivotArea.Hidden)
            {
                _pivot.MoveField(f, f.IsNumeric ? PivotArea.Data : PivotArea.Row);
            }
            else
            {
                _pivot.MoveField(f, PivotArea.Hidden);
            }

            return;
        }

        _pressed = f;
        _press = e.Location;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _pressed = null;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        int i = IndexAt(e.Y);
        if (i < 0)
        {
            return;
        }

        if (_area != null)
        {
            _pivot.MoveField(_items[i], PivotArea.Hidden);
        }
        else if (_items[i].Area == PivotArea.Hidden)
        {
            _pivot.MoveField(_items[i], _items[i].IsNumeric ? PivotArea.Data : PivotArea.Row);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _top -= Math.Sign(e.Delta) * 3;
        UpdateBar();
        Invalidate();
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        var f = XPivotGrid.DraggedField(e.Data);
        if (f == null || f._owner != _pivot)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        e.Effect = DragDropEffects.Move;
        int ins = -1;
        if (_area != null)
        {
            var p = PointToClient(new Point(e.X, e.Y));
            ins = Math.Clamp(_top + (p.Y - HeadH - 1 + RowH / 2) / RowH, 0, _items.Count);
        }

        if (ins != _insert)
        {
            _insert = ins;
            Invalidate();
        }
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        _insert = -1;
        Invalidate();
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        var f = XPivotGrid.DraggedField(e.Data);
        int ins = _insert;
        _insert = -1;
        if (f == null || f._owner != _pivot)
        {
            return;
        }

        if (_area is PivotArea a)
        {
            int idx = ins;
            if (f.Area == a && _items.IndexOf(f) is int cur && cur >= 0 && cur < idx)
            {
                idx--;
            }

            _pivot.MoveField(f, a, idx);
        }
        else
        {
            _pivot.MoveField(f, PivotArea.Hidden);
        }

        Invalidate();
    }
}
