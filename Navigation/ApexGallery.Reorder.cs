using System.ComponentModel;

namespace XUI.Navigation;

public partial class XGallery
{
    private bool _allowReorder;
    private bool _reordering;
    private Point _pressPoint;
    private XGalleryItem? _dragItem;
    private XGalleryItem? _insertBefore;
    private string _insertGroup = "";
    private Rectangle _marker;

    /// <summary>
    /// Drag tiles to reorder them (and between groups). Off while a filter is applied.
    /// </summary>
    [Category("Behavior"), DefaultValue(false), Description("Drag tiles to reorder them, also into another group.")]
    public bool AllowReorder
    {
        get => _allowReorder;
        set
        {
            _allowReorder = value;
            if (!value)
            {
                CancelReorder();
            }
        }
    }

    /// <summary>
    /// Raised before a dragged tile moves; cancel to keep it in place.
    /// </summary>
    public event EventHandler<GalleryReorderEventArgs>? ItemReordering;

    /// <summary>
    /// Raised after a tile was moved.
    /// </summary>
    public event EventHandler<GalleryItemEventArgs>? ItemReordered;

    /// <summary>
    /// True while a tile is being dragged.
    /// </summary>
    [Browsable(false)]
    public bool IsReordering => _reordering;

    /// <summary>
    /// Moves an item before another one (null = to the end of <paramref name="group"/>, or of the list), into that group,
    /// raising ItemReordering / ItemReordered. Selection is kept.
    /// </summary>
    public bool MoveItem(XGalleryItem item, XGalleryItem? before, string? group = null)
    {
        if (item == before || item.Owner != this)
        {
            return false;
        }

        group ??= before?.Group ?? item.Group;
        var args = new GalleryReorderEventArgs(item, before, group);
        ItemReordering?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        int index;
        if (before != null)
        {
            index = Items.IndexOf(before) - (Items.IndexOf(item) < Items.IndexOf(before) ? 1 : 0);
        }
        else
        {
            // the end of the group: after its last item (or the end of the list)
            int last = -1;
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i] != item && string.Equals(Items[i].Group, group, StringComparison.CurrentCultureIgnoreCase))
                {
                    last = i;
                }
            }

            index = last < 0 ? Items.Count - 1 : last - (Items.IndexOf(item) < last ? 1 : 0) + 1;
        }

        if (!string.Equals(item.Group, group, StringComparison.CurrentCulture))
        {
            item.Group = group;
        }

        Items.MoveRaw(item, index);
        _focused = item;
        ItemReordered?.Invoke(this, new GalleryItemEventArgs(item));
        return true;
    }

    private bool ReorderMouseMove(MouseEventArgs e)
    {
        if (!_reordering)
        {
            if (!_allowReorder
                || _pressed == null
                || e.Button != MouseButtons.Left
                || _filter.Length > 0
                || _mode == GallerySelectionMode.Check)
            {
                return false;
            }

            var drag = SystemInformation.DragSize;
            if (Math.Abs(e.X - _pressPoint.X) < drag.Width && Math.Abs(e.Y - _pressPoint.Y) < drag.Height)
            {
                return false;
            }

            _reordering = true;
            _dragItem = _pressed;
            _tip?.Hide(this);
            Capture = true;
        }

        // scroll near the edges while dragging
        if (_vbar.Visible)
        {
            if (e.Y < S(24))
            {
                ScrollTo(_scrollTarget - S(16), false);
            }
            else if (e.Y > Height - S(24))
            {
                ScrollTo(_scrollTarget + S(16), false);
            }
        }

        UpdateInsertPoint(e.Location);
        Cursor = Cursors.Default;
        Invalidate();
        return true;
    }

    /// <summary>
    /// Where a dragged tile would land for a point: before the tile under it (or after, past its middle), else the end of the nearest group.
    /// </summary>
    private void UpdateInsertPoint(Point p)
    {
        EnsureLayout();
        int scroll = Scroll;
        var tiles = _cells.Where(c => c.Item != null).ToList();
        if (tiles.Count == 0)
        {
            _insertBefore = null;
            _marker = Rectangle.Empty;
            return;
        }

        // the tile nearest the point on its row
        var row = tiles.Where(c => p.Y + scroll >= c.Bounds.Top - S(_spacing) && p.Y + scroll < c.Bounds.Bottom + S(_spacing)).ToList();
        if (row.Count == 0)
        {
            row = [tiles.OrderBy(c => Math.Abs(c.Bounds.Top + c.Bounds.Height / 2 - (p.Y + scroll))).First()];
        }

        var rowTop = row[0].Bounds.Top;
        row = tiles.Where(c => c.Bounds.Top == rowTop).ToList();
        var near = row.OrderBy(c => Math.Abs(c.Bounds.Left + c.Bounds.Width / 2 - p.X)).First();
        bool after = p.X > near.Bounds.Left + near.Bounds.Width / 2;
        int idx = tiles.IndexOf(near) + (after ? 1 : 0);
        var groupOf = near.Item!.Group;
        // after the last tile of a group: the end of that group
        _insertBefore = idx < tiles.Count && string.Equals(tiles[idx].Item!.Group, groupOf, StringComparison.CurrentCultureIgnoreCase)
            ? tiles[idx].Item
            : null;
        _insertGroup = groupOf;
        if (_insertBefore == _dragItem || _insertBefore == null && after && near.Item == _dragItem)
        {
            _marker = Rectangle.Empty;
            return;
        }

        int th = Math.Max(2, S(3));
        var b = near.Bounds;
        int x = after ? b.Right + S(_spacing) / 2 : b.Left - S(_spacing) / 2;
        _marker = new Rectangle(x - th / 2, b.Top + S(4), th, b.Height - S(8));
    }

    private bool ReorderMouseUp(MouseEventArgs e)
    {
        if (!_reordering)
        {
            return false;
        }

        var item = _dragItem;
        var before = _insertBefore;
        var group = _insertGroup;
        bool show = !_marker.IsEmpty;
        CancelReorder();
        _pressed = null;
        if (item != null && show)
        {
            MoveItem(item, before, group);
        }

        return true;
    }

    private void CancelReorder()
    {
        if (!_reordering && _dragItem == null)
        {
            return;
        }

        _reordering = false;
        _dragItem = null;
        _insertBefore = null;
        _marker = Rectangle.Empty;
        Capture = false;
        Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && _reordering)
        {
            CancelReorder();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void PaintReorderMarker(Graphics g, int scroll)
    {
        if (!_reordering || _marker.IsEmpty)
        {
            return;
        }

        var t = Theme;
        var r = new Rectangle(_marker.X, _marker.Y - scroll, _marker.Width, _marker.Height);
        using var b = new SolidBrush(t.Accent);
        g.FillRectangle(b, r);
        int d = S(8);
        g.FillEllipse(b, r.Left + r.Width / 2 - d / 2, r.Top - d / 2, d, d);
        g.FillEllipse(b, r.Left + r.Width / 2 - d / 2, r.Bottom - d / 2, d, d);
        // the dragged tile is dimmed
        if (_dragItem != null && GetItemBounds(_dragItem) is { IsEmpty: false } ib)
        {
            using (var dim = new SolidBrush(Theming.ColorUtil.WithAlpha(
                BackColor.A == 255 && BackColor != SystemColors.Control ? BackColor : t.Window,
                150)))
            {
                g.FillRectangle(dim, ib);
            }
        }
    }
}
