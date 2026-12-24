namespace XUI.Navigation;

public partial class XTreeView
{
    /// <summary>
    /// Raised when <see cref="XListView"/> items are dropped on this tree (AllowDrop on): onto a node (as children),
    /// before / after it, or below the last node (root level). On a Move the items leave the list.
    /// </summary>
    public event EventHandler<TreeListItemsDropEventArgs>? ListItemsDropping;

    private static ListItemDragData? ListData(DragEventArgs e) =>
        e.Data?.GetDataPresent(XListView.DragFormat) == true ? e.Data.GetData(XListView.DragFormat) as ListItemDragData : null;

    /// <summary>
    /// A node for a list item: text, glyph, tool tip, Tag, and its sub-items as column values.
    /// </summary>
    public static XTreeNode NodeFromItem(XListItem item)
    {
        var n = new XTreeNode(item.Text, item.Glyph)
        {
            Tag = item.Tag,
            ToolTipText = item.ToolTipText
        };
        foreach (var s in item.SubItems)
        {
            n.Values.Add(s);
        }

        return n;
    }

    /// <summary>
    /// A deep copy of a node (text, glyph, state, Tag, fields, values and children).
    /// </summary>
    public static XTreeNode CloneNode(XTreeNode node)
    {
        var c = new XTreeNode(node.Text, node.Glyph)
        {
            Tag = node.Tag,
            ToolTipText = node.ToolTipText,
            Name = node.Name,
            Bold = node.Bold,
            Enabled = node.Enabled
        };
        foreach (var v in node.Values)
        {
            c.Values.Add(v);
        }

        node.CopyFieldsTo(c);
        foreach (var child in node.Nodes)
        {
            c.Nodes.Add(CloneNode(child));
        }

        return c;
    }

    /// <summary>
    /// Drag-over for list items: target row and position, or the end of the tree.
    /// </summary>
    private bool ListItemsOver(DragEventArgs e)
    {
        if (ListData(e) is not { } data)
        {
            return false;
        }

        var p = PointToClient(new Point(e.X, e.Y));
        if (p.Y < HeaderH + RowH && _top > 0)
        {
            _top--;
            UpdateScrollBars();
        }
        else if (p.Y > Height - RowH && _top < _vbar.MaxValue)
        {
            _top++;
            UpdateScrollBars();
        }

        var (row, _) = Hit(p);
        if (row >= 0)
        {
            int within = p.Y - RowRect(row).Top;
            _dropPos = within < RowH / 4
                ? TreeDropPosition.Before
                : within > RowH * 3 / 4 ? TreeDropPosition.After : TreeDropPosition.Inside;
            _dropTarget = _rows[row];
        }
        else
        {
            _dropTarget = null;
            _dropPos = TreeDropPosition.After;
        }

        e.Effect = (e.KeyState & 8) != 0 && e.AllowedEffect.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : DragDropEffects.Move;
        Invalidate();
        return true;
    }

    private bool ListItemsDrop(DragEventArgs e, XTreeNode? target)
    {
        if (ListData(e) is not { } data)
        {
            return false;
        }

        DropListItems(data.Source, data.Items, target, target == null ? TreeDropPosition.After : _dropPos, (e.KeyState & 8) != 0);
        return true;
    }

    /// <summary>
    /// Adds list items as nodes (as a drag from a list view does), raising ListItemsDropping. On a Move the items are
    /// removed from <paramref name="source"/>. Returns the nodes added.
    /// </summary>
    public IReadOnlyList<XTreeNode> DropListItems(
        XListView? source,
        IReadOnlyList<XListItem> items,
        XTreeNode? target,
        TreeDropPosition position,
        bool copy)
    {
        var nodes = items.Select(NodeFromItem).ToList();
        var args = new TreeListItemsDropEventArgs(source, items, target, position, copy, nodes);
        ListItemsDropping?.Invoke(this, args);
        if (args.Cancel)
        {
            return [];
        }

        if (!args.Handled)
        {
            if (target == null)
            {
                Nodes.AddRange(args.Nodes);
            }
            else if (position == TreeDropPosition.Inside)
            {
                target.Nodes.AddRange(args.Nodes);
                target.Expand();
            }
            else
            {
                var coll = target.Parent?.Nodes ?? Nodes;
                int idx = coll.IndexOf(target) + (position == TreeDropPosition.After ? 1 : 0);
                foreach (var n in args.Nodes)
                {
                    coll.Insert(Math.Clamp(idx++, 0, coll.Count), n);
                }
            }

            if (args.Nodes.Count > 0)
            {
                Select(args.Nodes[0], false, false);
            }
        }

        if (!copy && source != null)
        {
            foreach (var i in items)
            {
                source.Items.Remove(i);
            }
        }

        return args.Handled ? [] : args.Nodes;
    }
}
