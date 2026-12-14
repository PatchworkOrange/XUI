using System.ComponentModel;
using XUI.Theming;

namespace XUI.Navigation;

public partial class XTreeView
{
    private XListColumnCollection? _columns;
    private ColumnHeaderStrip? _headerStrip;
    private XListColumn? _sortColumn;
    private bool _showHeaders = true;

    /// <summary>
    /// Columns: when present the control is a tree-list. The first visible column holds the tree (expanders, check
    /// boxes, icons, text); the others show values from the node (FieldName → node[field] or the bound item's
    /// property, else Values by position). Click a header to sort siblings, drag an edge to resize, double-click to fit.
    /// </summary>
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public XListColumnCollection Columns => _columns ??= new XListColumnCollection(this);

    [Category("Appearance"), DefaultValue(true), Description("Show the column header row (when there are columns).")]
    public bool ShowColumnHeaders
    {
        get => _showHeaders;
        set
        {
            _showHeaders = value;
            OnStructureChanged();
        }
    }

    public event EventHandler<ListColumnEventArgs>? ColumnClick;

    private ColumnHeaderStrip Header
    {
        get
        {
            if (_headerStrip != null)
            {
                return _headerStrip;
            }

            _headerStrip = new ColumnHeaderStrip(this, Columns);
            _headerStrip.ColumnClick += c =>
            {
                _headerStrip.CycleSort(c);
                _sortColumn = c.SortOrder == SortOrder.None ? null : c;
                ColumnClick?.Invoke(this, new ListColumnEventArgs(c));
                OnStructureChanged();
            };
            _headerStrip.Resized += () =>
            {
                UpdateScrollBarsForColumns();
                Invalidate();
            };
            _headerStrip.FitRequested += FitColumn;
            return _headerStrip;
        }
    }

    private bool HasColumns => _columns != null && _columns.Any(c => c.Visible);
    private int HeaderH => HasColumns && _showHeaders ? S(32) : 0;
    private Rectangle HeaderArea => new(0, 0, Width - (_vbar.Visible ? S(14) : 0), HeaderH);

    private int TreeColumnRight
    {
        get
        {
            var first = Columns.FirstOrDefault(c => c.Visible);
            if (first == null)
            {
                return int.MaxValue;
            }

            var b = Header.BoundsOf(first);
            return b.IsEmpty ? S(first.Width) - _scrollX : b.Right;
        }
    }

    void IColumnHost.OnColumnsChanged() => OnStructureChanged();

    private void UpdateScrollBarsForColumns()
    {
        _contentW = Header.TotalWidth;
        UpdateScrollBars();
    }

    /// <summary>
    /// Sorts siblings by a column (None clears the sort).
    /// </summary>
    public void SortBy(XListColumn? column, SortOrder order = SortOrder.Ascending)
    {
        foreach (var c in Columns)
        {
            c.SortOrder = SortOrder.None;
        }

        if (column != null && order != SortOrder.None)
        {
            column.SortOrder = order;
            _sortColumn = column;
        }
        else
        {
            _sortColumn = null;
        }

        OnStructureChanged();
    }

    /// <summary>
    /// The raw value a node shows in a column.
    /// </summary>
    public object? GetValue(XTreeNode node, XListColumn column)
    {
        var vis = Columns.Where(c => c.Visible).ToList();
        int index = vis.IndexOf(column);
        if (column.FieldName.Length > 0)
        {
            if (node.TryGetField(column.FieldName, out var v))
            {
                return v;
            }

            if (node.Tag != null)
            {
                return ColumnHeaderStrip.ReadField(node.Tag, column.FieldName);
            }
        }

        if (index == 0)
        {
            return node.Text;
        }

        return index > 0 && index - 1 < node.Values.Count ? node.Values[index - 1] : null;
    }

    /// <summary>
    /// Siblings in display order (sorted by the sort column when there is one).
    /// </summary>
    private IEnumerable<XTreeNode> Ordered(IEnumerable<XTreeNode> nodes)
    {
        if (_sortColumn == null || _sortColumn.SortOrder == SortOrder.None)
        {
            return nodes;
        }

        var col = _sortColumn;
        var list = nodes.Select((n, i) => (n, i, v: GetValue(n, col))).ToList();
        list.Sort((a, b) =>
        {
            int c = ColumnHeaderStrip.Compare(a.v, b.v);
            if (col.SortOrder == SortOrder.Descending)
            {
                c = -c;
            }

            return c != 0 ? c : a.i.CompareTo(b.i);
        });
        return list.Select(x => x.n);
    }

    private void PaintCells(Graphics g, XTreeNode n, Rectangle rr, Color fore)
    {
        var t = Theme;
        bool first = true;
        foreach (var (col, hr) in Header.Rects)
        {
            if (first)
            {
                first = false;
                continue;
            } // the tree column is painted by the tree

            if (hr.Right < 0 || hr.Left > rr.Right)
            {
                continue;
            }

            var cr = Rectangle.FromLTRB(hr.Left + S(10), rr.Top, Math.Min(hr.Right, rr.Right) - S(10), rr.Bottom);
            if (cr.Width <= 0)
            {
                continue;
            }

            var value = GetValue(n, col);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | col.Alignment switch
            {
                HorizontalAlignment.Right => TextFormatFlags.Right,
                HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
                _ => TextFormatFlags.Left,
            };
            if (value is bool b)
            {
                var box = new Rectangle(
                    col.Alignment == HorizontalAlignment.Left ? cr.Left : cr.Left + (cr.Width - S(14)) / 2,
                    rr.Top + (rr.Height - S(14)) / 2,
                    S(14),
                    S(14));
                PaintCheck(g, box, b ? CheckState.Checked : CheckState.Unchecked, n.Enabled);
                continue;
            }

            if (value is Color swatch && !swatch.IsEmpty)
            {
                // a color swatch before the name
                var sw = new Rectangle(cr.Left, rr.Top + (rr.Height - S(14)) / 2, S(14), S(14));
                using (var cb = new SolidBrush(swatch))
                {
                    g.FillRectangle(cb, sw);
                }

                using (var cp = new Pen(ColorUtil.WithAlpha(t.Text, 90)))
                {
                    g.DrawRectangle(cp, sw);
                }

                cr = Rectangle.FromLTRB(sw.Right + S(6), cr.Top, cr.Right, cr.Bottom);
            }

            TextRenderer.DrawText(
                g,
                CellText(col, value),
                Font,
                cr,
                n.Enabled ? ColorUtil.Blend(fore, t.TextMuted, 0.35f) : t.TextDisabled,
                flags);
        }
    }

    private void PaintHeader(Graphics g)
    {
        if (!_showHeaders)
        {
            return;
        }

        Header.Paint(g, Theme, Font, HeaderArea);
    }

    private void FitColumn(XListColumn c)
    {
        using var g = CreateGraphics();
        int w = TextRenderer.MeasureText(g, c.Text, Font).Width + S(40);
        bool tree = Columns.FirstOrDefault(x => x.Visible) == c;
        foreach (var n in _rows.Take(3000))
        {
            int cw = TextRenderer.MeasureText(g, tree ? n.Text : c.Format(GetValue(n, c)), Font).Width + S(24);
            if (tree)
            {
                cw += TextLeft(n);
            }

            w = Math.Max(w, cw);
        }

        c.Width = (int)Math.Ceiling(w * 96f / DeviceDpi);
    }
}
