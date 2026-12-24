using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

public partial class XListView
{
    /// <summary>
    /// The drag-and-drop format for list items.
    /// </summary>
    public const string DragFormat = "XUI.ListItems";

    private bool _labelEdit;
    private bool _allowDrag;
    private bool _allowReorder = true;
    private bool _dropOnItems;
    private TextBox? _editor;
    private XListItem? _editItem;
    private XListItem? _dragArmed;
    private XListItem? _deferredSelect;
    private XListItem? _dropTarget;
    private long _editStartedAt;
    private bool _renameArmed;
    private Point _dragStart;
    private int _insertIndex = -1;
    private string? _dropGroup;

    #region Properties and events

    [Category("Behavior"), DefaultValue(false), Description("F2 or a slow click on a selected item renames it.")]
    public bool LabelEdit
    {
        get => _labelEdit;
        set
        {
            _labelEdit = value;
            if (!value)
            {
                CancelEdit();
            }
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Selected items can be dragged (reorder, to another list, to other apps as text).")]
    public bool AllowItemDrag
    {
        get => _allowDrag;
        set => _allowDrag = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("Dropping list items between items reorders them (when not sorted or filtered). Needs AllowDrop.")]
    public bool AllowItemReorder
    {
        get => _allowReorder;
        set => _allowReorder = value;
    }

    [Category("Behavior"), DefaultValue(false), Description("Items can be drop targets themselves (like folders): ItemsDropped gets TargetItem.")]
    public bool AllowDropOnItems
    {
        get => _dropOnItems;
        set => _dropOnItems = value;
    }

    public event EventHandler<ListLabelEditEventArgs>? BeforeLabelEdit;
    public event EventHandler<ListLabelEditEventArgs>? AfterLabelEdit;

    /// <summary>
    /// A drag is starting (Cancel stops it; Text is what other apps receive).
    /// </summary>
    public event EventHandler<ListItemsDragEventArgs>? ItemDrag;

    /// <summary>
    /// Items were dropped here. Cancel skips the built-in move / copy.
    /// </summary>
    public event EventHandler<ListItemsDropEventArgs>? ItemsDropped;

    [Browsable(false)]
    public bool IsEditing => _editor != null;

    #endregion

    #region Rename

    /// <summary>
    /// Where an item's text is drawn (the rename hot spot), in client coordinates.
    /// </summary>
    private Rectangle TextBoundsOf(XListItem it)
    {
        var r = GetItemBounds(it);
        if (r.IsEmpty)
        {
            return r;
        }

        switch (_view)
        {
            case ListViewMode.LargeIcons:
                {
                    int top = r.Top + S(10) + S(_iconSize) + S(6);
                    return Rectangle.FromLTRB(r.Left + S(4), top, r.Right - S(4), r.Bottom - S(2));
                }

            case ListViewMode.Tiles:
                {
                    int icon = S(_iconSize * 3 / 4);
                    int tx = r.Left + S(10) + (_checkBoxes ? S(22) : 0) + icon + S(12);
                    int lines = 1 + (it.Description.Length > 0 ? 1 : 0) + Math.Min(it.SubItems.Count(s => s.Length > 0), 1);
                    int y = r.Top + (r.Height - Math.Min(3, lines) * Font.Height) / 2;
                    return new Rectangle(tx, y, r.Right - tx - S(8), Font.Height);
                }

            default:
                {
                    int x = r.Left + S(10) + (_checkBoxes ? S(24) : 0) + (it.Image != null || it.Glyph.Length > 0 ? S(28) : 0);
                    int right = _view == ListViewMode.Details && Columns.Count > 0 && _header.Rects.Count > 0
                        ? _header.Rects[0].Bounds.Right - S(6)
                        : r.Right - S(8);
                    return Rectangle.FromLTRB(x, r.Top, Math.Max(x + S(40), right), r.Bottom);
                }
        }
    }

    /// <summary>
    /// Starts renaming an item in place (BeforeLabelEdit can cancel).
    /// </summary>
    public bool BeginEdit(XListItem item)
    {
        if (!item.Enabled || item.Owner != this)
        {
            return false;
        }

        var args = new ListLabelEditEventArgs(item, item.Text);
        BeforeLabelEdit?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        CommitEdit();
        EnsureVisible(item);
        _editItem = item;
        bool multi = _view == ListViewMode.LargeIcons;
        _editor = new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            Text = item.Text,
            Font = Font,
            Multiline = multi,
            WordWrap = multi,
            TextAlign = multi ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            BackColor = Theme.InputBack,
            ForeColor = Theme.Text,
        };
        _editor.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                CommitEdit();
                Focus();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                CancelEdit();
                Focus();
                e.SuppressKeyPress = true;
            }
        };
        _editor.LostFocus += (_, _) => BeginInvoke(CommitEdit);
        Controls.Add(_editor);
        _editor.BringToFront();
        PositionEditor();
        _editor.Focus();
        _editor.SelectAll();
        _editStartedAt = Environment.TickCount64;
        Invalidate();
        return true;
    }

    private void PositionEditor()
    {
        if (_editor == null || _editItem == null)
        {
            return;
        }

        var r = TextBoundsOf(_editItem);
        if (r.IsEmpty || !Viewport.IntersectsWith(r))
        {
            _editor.Visible = false;
            return;
        }

        _editor.Visible = true;
        int h = _view == ListViewMode.LargeIcons ? Math.Max(_editor.PreferredHeight, Font.Height * 2 + S(6)) : _editor.PreferredHeight;
        int top = h < r.Height ? r.Top + (r.Height - h) / 2 : r.Top;
        _editor.SetBounds(r.Left - S(2), top, Math.Max(S(60), r.Width + S(4)), h);
    }

    /// <summary>
    /// Applies the rename (AfterLabelEdit can change or cancel it).
    /// </summary>
    public void CommitEdit()
    {
        if (_editor == null || _editItem == null)
        {
            return;
        }

        var item = _editItem;
        var text = _editor.Text.Replace("\r", "").Replace("\n", " ");
        CloseEditor();
        if (text == item.Text)
        {
            return;
        }

        var args = new ListLabelEditEventArgs(item, text);
        AfterLabelEdit?.Invoke(this, args);
        if (!args.Cancel && args.Label.Trim().Length > 0)
        {
            item.Text = args.Label;
        }
    }

    public void CancelEdit() => CloseEditor();

    private void CloseEditor()
    {
        var ed = _editor;
        _editor = null;
        _editItem = null;
        if (ed != null)
        {
            Controls.Remove(ed);
            ed.Dispose();
        }

        Invalidate();
    }

    #endregion

    #region Drag and drop

    private void StartItemDrag()
    {
        EnsureLayout();
        var items = _ordered.Where(_selected.Contains).ToList();
        if (items.Count == 0)
        {
            return;
        }

        var args = new ListItemsDragEventArgs(items);
        ItemDrag?.Invoke(this, args);
        if (args.Cancel)
        {
            return;
        }

        var data = new DataObject();
        data.SetData(DragFormat, new ListItemDragData(this, items));
        data.SetText(args.Text);
        DoDragDrop(data, DragDropEffects.Move | DragDropEffects.Copy);
        _insertIndex = -1;
        _dropTarget = null;
        _dropGroup = null;
        Invalidate();
    }

    private bool CanReorder => _allowReorder && _sortColumn == null && _customSort == null && _filter.Length == 0;

    private (XListItem? Target, int Insert, string? Group) DropInfo(Point p, IReadOnlyList<XListItem> dragged)
    {
        EnsureLayout();
        var c = HitCell(p);
        bool grid = _view is ListViewMode.LargeIcons or ListViewMode.Tiles;
        if (c is { Kind: Kind.Group } gc)
        {
            int last = _ordered.FindLastIndex(i => string.Equals(i.Group, gc.Group, StringComparison.CurrentCultureIgnoreCase));
            return (null, last < 0 ? _ordered.Count : last + 1, gc.Group);
        }

        if (c is { Kind: Kind.Item } ic && ic.Item != null)
        {
            var r = ToClient(ic.Bounds);
            if (_dropOnItems && !dragged.Contains(ic.Item))
            {
                // the middle of an item is "onto"; its edges are "between"
                var inner = grid ? Rectangle.Inflate(r, -r.Width / 4, -r.Height / 6) : Rectangle.Inflate(r, 0, -r.Height / 4);
                if (inner.Contains(p))
                {
                    return (ic.Item, -1, ic.Item.Group);
                }
            }

            bool after = grid ? p.X > r.Left + r.Width / 2 : p.Y > r.Top + r.Height / 2;
            return (null, _ordered.IndexOf(ic.Item) + (after ? 1 : 0), ic.Item.Group);
        }

        return (null, _ordered.Count, _showGroups && _ordered.Count > 0 ? _ordered[^1].Group : null);
    }

    private static ListItemDragData? DragItems(DragEventArgs e) => e.Data?.GetDataPresent(DragFormat) == true
        ? e.Data.GetData(DragFormat) as ListItemDragData
        : null;

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        var data = DragItems(e);
        if (data == null && TreeNodeOf(e) is { } dragged)
        {
            // a node from a tree: it becomes an item here
            var tp = PointToClient(new Point(e.X, e.Y));
            var (tTarget, tInsert, tGroup) = DropInfo(tp, []);
            e.Effect = (e.KeyState & 8) != 0 && e.AllowedEffect.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : DragDropEffects.Move;
            _dropTarget = tTarget;
            _insertIndex = tTarget == null ? tInsert : -1;
            _dropGroup = tGroup;
            Invalidate();
            return;
        }

        if (data == null)
        {
            return; // other formats: the app's own DragOver decides
        }

        var p = PointToClient(new Point(e.X, e.Y));
        // scroll near the edges
        var vp = Viewport;
        if (p.Y < vp.Top + S(20))
        {
            _scrollY -= S(20);
            UpdateScrollBars();
        }
        else if (p.Y > vp.Bottom - S(20))
        {
            _scrollY += S(20);
            UpdateScrollBars();
        }

        var (target, insert, group) = DropInfo(p, data.Items);
        bool copy = (e.KeyState & 8) != 0; // Ctrl
        bool self = data.Source == this;
        bool canInsert = !self ? true : CanReorder;
        if (target == null && !canInsert)
        {
            e.Effect = DragDropEffects.None;
            _insertIndex = -1;
            _dropTarget = null;
            Invalidate();
            return;
        }

        e.Effect = copy ? DragDropEffects.Copy : DragDropEffects.Move;
        _dropTarget = target;
        _insertIndex = target == null ? insert : -1;
        _dropGroup = group;
        Invalidate();
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        _insertIndex = -1;
        _dropTarget = null;
        Invalidate();
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        var data = DragItems(e);
        var target = _dropTarget;
        int insert = _insertIndex;
        string? group = _dropGroup;
        _insertIndex = -1;
        _dropTarget = null;
        _dropGroup = null;
        Invalidate();
        bool copy = (e.KeyState & 8) != 0; // Ctrl held at the drop
        if (data == null && TreeNodeOf(e) is { } node)
        {
            DropNodes([node], target, insert, group, copy);
            return;
        }

        if (data == null)
        {
            return;
        }

        DropItems(data.Source, data.Items, target, insert, group, copy);
    }

    private static XTreeNode? TreeNodeOf(DragEventArgs e) =>
        e.Data?.GetDataPresent(typeof(XTreeNode).FullName!) == true ? e.Data.GetData(typeof(XTreeNode).FullName!) as XTreeNode : null;

    /// <summary>
    /// An item for a tree node: its text, glyph, tool tip, Tag, and its column values as sub-items.
    /// </summary>
    public static XListItem ItemFromNode(XTreeNode node)
    {
        var item = new XListItem(node.Text, node.Glyph)
        {
            Tag = node.Tag,
            ToolTipText = node.ToolTipText
        };
        foreach (var v in node.Values)
        {
            item.SubItems.Add(Convert.ToString(v, System.Globalization.CultureInfo.CurrentCulture) ?? "");
        }

        return item;
    }

    /// <summary>
    /// Drops tree nodes here as items (as a drag from a tree does): ItemsDropped is raised with SourceNodes set; on a
    /// Move the nodes leave their tree once the items were added.
    /// </summary>
    public void DropNodes(IReadOnlyList<XTreeNode> nodes, XListItem? target, int insertIndex, string? group, bool copy)
    {
        var items = nodes.Select(ItemFromNode).ToList();
        bool added = DropItemsCore(null, items, target, insertIndex, group, copy, nodes);
        if (added && !copy)
        {
            foreach (var n in nodes)
            {
                n.Remove();
            }
        }
    }

    /// <summary>
    /// Drops items here as if dragged (also usable from code): onto <paramref name="target"/>, or at an insert position.
    /// </summary>
    public void DropItems(
        XListView? source,
        IReadOnlyList<XListItem> items,
        XListItem? target,
        int insertIndex,
        string? group,
        bool copy) =>
        DropItemsCore(source, items, target, insertIndex, group, copy, []);

    private bool DropItemsCore(
        XListView? source,
        IReadOnlyList<XListItem> items,
        XListItem? target,
        int insertIndex,
        string? group,
        bool copy,
        IReadOnlyList<XTreeNode> nodes)
    {
        var args = new ListItemsDropEventArgs(source, items, target, insertIndex, group, copy) { SourceNodes = nodes };
        ItemsDropped?.Invoke(this, args);
        if (args.Cancel || target != null)
        {
            return false; // dropping onto an item is the app's to handle
        }

        EnsureLayout();
        bool self = source == this;
        if (self && !CanReorder)
        {
            return false;
        }

        if (nodes.Count > 0)
        {
            copy = false; // items made from nodes are new already
        }

        var moving = copy ? items.Select(i => i.Clone()).ToList() : items.ToList();
        var order = _ordered.ToList();
        int at = Math.Clamp(insertIndex < 0 ? order.Count : insertIndex, 0, order.Count);
        if (self && !copy)
        {
            at -= order.Take(at).Count(moving.Contains);
            order.RemoveAll(moving.Contains);
        }
        else if (!copy && source != null)
        {
            foreach (var i in moving)
            {
                source.Items.Remove(i);
            }
        }

        order.InsertRange(Math.Clamp(at, 0, order.Count), moving);
        if (_showGroups && group != null)
        {
            foreach (var i in moving)
            {
                i.Group = group;
            }
        }

        // items hidden by the filter keep their place at the end
        var rest = Items.Where(i => !order.Contains(i)).ToList();
        Items.Clear();
        Items.AddRange(order.Concat(rest));
        _selected.Clear();
        foreach (var i in moving)
        {
            _selected.Add(i);
        }

        _focused = _anchor = moving.FirstOrDefault();
        OnItemsChanged();
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void PaintDropFeedback(Graphics g, XTheme t)
    {
        if (_dropTarget != null)
        {
            var r = GetItemBounds(_dropTarget);
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 40), r, S(5f), CornerShape);
            Painter.DrawShape(g, t.Accent, S(2f), RectangleF.Inflate(r, -S(1), -S(1)), S(5f), CornerShape);
            return;
        }

        if (_insertIndex < 0)
        {
            return;
        }

        bool grid = _view is ListViewMode.LargeIcons or ListViewMode.Tiles;
        Rectangle r2;
        bool before = _insertIndex < _ordered.Count;
        var anchor = before ? _ordered[_insertIndex] : _ordered.Count > 0 ? _ordered[^1] : null;
        if (anchor == null)
        {
            return;
        }

        var b = GetItemBounds(anchor);
        if (b.IsEmpty)
        {
            return; // in a collapsed group
        }

        int th = Math.Max(2, S(3));
        r2 = grid
            ? new Rectangle((before ? b.Left - S(3) : b.Right + S(1)) - th / 2, b.Top + S(4), th, b.Height - S(8))
            : new Rectangle(b.Left + S(4), (before ? b.Top : b.Bottom) - th / 2, b.Width - S(8), th);
        using var br = new SolidBrush(t.Accent);
        g.FillRectangle(br, r2);
        // end caps make the insertion point easy to see
        if (grid)
        {
            g.FillEllipse(br, r2.Left + th / 2 - S(4), r2.Top - S(4), S(8), S(8));
            g.FillEllipse(br, r2.Left + th / 2 - S(4), r2.Bottom - S(4), S(8), S(8));
        }
        else
        {
            g.FillEllipse(br, r2.Left - S(4), r2.Top + th / 2 - S(4), S(8), S(8));
            g.FillEllipse(br, r2.Right - S(4), r2.Top + th / 2 - S(4), S(8), S(8));
        }
    }

    #endregion
}
