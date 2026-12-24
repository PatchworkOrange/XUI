using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// A treemap: nested rectangles sized by value (squarified, so they stay close to square), colored by top-level group
/// or by value, with group headers, labels where they fit, hover details, click-to-drill-down with a breadcrumb trail,
/// SVG / image export and a table view.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Title), nameof(ItemsText), nameof(ColorMode), nameof(ValueFormat), nameof(ShowGroupHeaders), nameof(AllowDrillDown), nameof(ShowDataTable))]
[DefaultProperty(nameof(ItemsText)), DefaultEvent(nameof(NodeClick))]
[Description("Treemap: nested rectangles sized by value, with drill-down.")]
public class XTreemap : XChartBase
{
    private readonly TreemapNode _root = new("All");
    private TreemapNode _view;
    private string _itemsText = "";
    private string _format = "";
    private TreemapColorMode _mode;
    private bool _headers = true;
    private bool _drill = true;
    private object? _dataSource;
    private string _pathMember = "";
    private string _valueMember = "";
    private readonly List<(TreemapNode Node, RectangleF Bounds, bool Header)> _cells = [];
    private readonly List<(TreemapNode Node, Rectangle Bounds)> _crumbs = [];
    private TreemapNode? _hover;
    private Point _mouse;

    public XTreemap() => _view = _root;

    public event EventHandler<TreemapNodeEventArgs>? NodeClick;
    public event EventHandler<TreemapNodeEventArgs>? NodeHover;

    /// <summary>
    /// The whole tree (its children are the top-level groups).
    /// </summary>
    [Browsable(false)]
    public TreemapNode Root => _root;

    /// <summary>
    /// The node being shown (the root, or a group drilled into).
    /// </summary>
    [Browsable(false)]
    public TreemapNode CurrentNode => _view;

    /// <summary>
    /// The tree as an indented outline: groups on their own line, leaves as "Name=Value", children indented by two spaces
    /// (or a tab). Example: "Band\n  Drums=40\n  Bass=25\nCrew\n  Lights=30".
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true), Description("Indented outline: groups, then children as Name=Value (indent with two spaces).")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public string ItemsText
    {
        get => _itemsText;
        set
        {
            _itemsText = value ?? "";
            var stack = new List<TreemapNode> { new("All") };
            var root = stack[0];
            foreach (var (level, text, _) in Navigation.GlyphPainter.ParseOutline(_itemsText))
            {
                string name = text;
                double v = 0;
                int eq = text.LastIndexOf('=');
                if (eq > 0 && double.TryParse(text[(eq + 1)..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var pv))
                {
                    name = text[..eq].Trim();
                    v = pv;
                }

                while (stack.Count > level + 1)
                {
                    stack.RemoveAt(stack.Count - 1);
                }

                var node = stack[^1].Add(name, v);
                stack.Add(node);
            }

            SetData(root.Children);
        }
    }

    /// <summary>
    /// Replaces the tree with these top-level nodes.
    /// </summary>
    public void SetData(IEnumerable<TreemapNode> topLevel)
    {
        _root.Children.Clear();
        foreach (var n in topLevel.ToList())
        {
            n.Parent = _root;
            _root.Children.Add(n);
        }

        _view = _root;
        _hover = null;
        DataChanged();
    }

    /// <summary>
    /// Builds the tree from (path, value) pairs, path parts split by "/" ("Band/Drums").
    /// </summary>
    public void SetData(IEnumerable<(string Path, double Value)> leaves)
    {
        var root = new TreemapNode("All");
        foreach (var (path, value) in leaves)
        {
            var node = root;
            foreach (var part in path.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                node = node.Children.FirstOrDefault(c => c.Name == part) ?? node.Add(part);
            }

            if (node != root && node.IsLeaf)
            {
                node.Value += value;
            }
        }

        SetData(root.Children);
    }

    [Category("Appearance"), DefaultValue(TreemapColorMode.Group)]
    public TreemapColorMode ColorMode
    {
        get => _mode;
        set
        {
            _mode = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Value format (N0, C0…). Empty = compact numbers.")]
    public string ValueFormat
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("A name strip at the top of each group.")]
    public bool ShowGroupHeaders
    {
        get => _headers;
        set
        {
            _headers = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Click a group to zoom into it; the breadcrumb (or Backspace) goes back.")]
    public bool AllowDrillDown
    {
        get => _drill;
        set
        {
            _drill = value;
            if (!value)
            {
                DrillTo(null);
            }
        }
    }

    [Category("Data"), DefaultValue(null), AttributeProvider(typeof(IListSource))]
    public object? DataSource
    {
        get => _dataSource;
        set
        {
            _dataSource = value;
            Rebind();
        }
    }

    /// <summary>
    /// Field with the path ("Band/Drums"), or several fields joined by commas ("Group,Item").
    /// </summary>
    [Category("Data"), DefaultValue(""), Description("Field with the path (\"Band/Drums\"), or several fields joined by commas (\"Department,Team\").")]
    public string PathMember
    {
        get => _pathMember;
        set
        {
            _pathMember = value ?? "";
            Rebind();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string ValueMember
    {
        get => _valueMember;
        set
        {
            _valueMember = value ?? "";
            Rebind();
        }
    }

    public void Rebind()
    {
        if (_dataSource == null || _pathMember.Length == 0 || _valueMember.Length == 0)
        {
            return;
        }

        if (ListBindingHelper.GetList(_dataSource, "") is not IEnumerable list)
        {
            return;
        }

        var props = ListBindingHelper.GetListItemProperties(list);
        var pathProps = _pathMember
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(n => props.Find(n, true))
            .ToList();
        var vp = props.Find(_valueMember, true);
        if (vp == null || pathProps.Any(p => p == null))
        {
            return;
        }

        var leaves = new List<(string, double)>();
        foreach (var o in list)
        {
            var raw = vp.GetValue(o);
            if (raw == null || raw is DBNull)
            {
                continue;
            }

            leaves.Add((string.Join(
                "/",
                pathProps.Select(p => Convert.ToString(
                    p!.GetValue(o),
                    CultureInfo.CurrentCulture))), Convert.ToDouble(raw, CultureInfo.InvariantCulture)));
        }

        SetData(leaves);
    }

    /// <summary>
    /// Shows a group (null = the whole tree).
    /// </summary>
    public void DrillTo(TreemapNode? node)
    {
        _view = node == null || node.IsLeaf ? _root : node;
        _hover = null;
        Invalidate();
    }

    public void DrillUp() => DrillTo(_view.Parent);

    private string Fmt(double v) => ChartMath.Format(v, _format, compact: true);

    /// <summary>
    /// The top-level group a node belongs to (for its color).
    /// </summary>
    private TreemapNode TopOf(TreemapNode n)
    {
        while (n.Parent != null && n.Parent != _root)
        {
            n = n.Parent;
        }

        return n;
    }

    /// <summary>
    /// Palette slot of a top-level group: fixed order by size; past eight they fold into a neutral "other".
    /// </summary>
    private int SlotOf(TreemapNode top) => _root.Children.IndexOf(top) is var pos && pos is >= 0 and < 8 ? pos : -1;

    private Color ColorOf(TreemapNode n, XTheme t, double min, double max)
    {
        if (_mode == TreemapColorMode.Value)
        {
            return ChartPalette.Sequential(max <= min ? 1 : 0.15 + 0.85 * (n.Value - min) / (max - min), t.IsDark);
        }

        int slot = SlotOf(TopOf(n));
        return slot < 0 ? ColorUtil.Blend(ChartPalette.Surface(t), t.Text, 0.45f) : ChartPalette.Series(slot, t.IsDark);
    }

    /// <summary>
    /// Squarified layout (Bruls, Huizing, van Wijk): rows of rectangles kept close to square.
    /// </summary>
    internal static List<(T Item, RectangleF Rect)> Squarify<T>(IList<(T Item, double Value)> items, RectangleF r)
    {
        var result = new List<(T, RectangleF)>();
        var list = items.Where(i => i.Value > 0).OrderByDescending(i => i.Value).ToList();
        double total = list.Sum(i => i.Value);
        if (total <= 0 || r.Width <= 0 || r.Height <= 0)
        {
            return result;
        }

        double scale = r.Width * (double)r.Height / total;
        var areas = list.Select(i => (i.Item, A: i.Value * scale)).ToList();
        var rect = r;
        int start = 0;
        while (start < areas.Count)
        {
            double side = Math.Min(rect.Width, rect.Height);
            int end = start;
            double rowSum = 0;
            double worst = double.MaxValue;
            while (end < areas.Count)
            {
                double s = rowSum + areas[end].A;
                double mx = areas.Skip(start).Take(end - start + 1).Max(a => a.A);
                double mn = areas.Skip(start).Take(end - start + 1).Min(a => a.A);
                double w = Math.Max(side * side * mx / (s * s), s * s / (side * side * mn));
                if (w > worst)
                {
                    break;
                }

                worst = w;
                rowSum = s;
                end++;
            }

            // lay the row along the shorter side
            bool horizontal = rect.Width >= rect.Height; // row is a column at the left (vertical strip) when wide
            float thick = (float)(rowSum / side);
            float pos = horizontal ? rect.Top : rect.Left;
            for (int i = start; i < end; i++)
            {
                float len = (float)(areas[i].A / thick);
                var cell = horizontal ? new RectangleF(rect.Left, pos, thick, len) : new RectangleF(pos, rect.Top, len, thick);
                result.Add((areas[i].Item, cell));
                pos += len;
            }

            rect = horizontal
                ? RectangleF.FromLTRB(rect.Left + thick, rect.Top, rect.Right, rect.Bottom)
                : RectangleF.FromLTRB(rect.Left, rect.Top + thick, rect.Right, rect.Bottom);
            start = end;
        }

        return result;
    }

    private protected override void RenderChart(ChartCanvas g, XTheme t, Rectangle area, bool exporting)
    {
        _cells.Clear();
        _crumbs.Clear();
        if (_root.Children.Count == 0 || _root.Value <= 0)
        {
            g.DrawText(
                DesignMode ? "XTreemap: set ItemsText" : EmptyText,
                Font,
                area,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var surface = ChartPalette.Surface(t);
        // breadcrumb trail when drilled in
        if (_view != _root)
        {
            var trail = new List<TreemapNode>();
            for (var n = _view; n != null; n = n.Parent)
            {
                trail.Insert(0, n);
            }

            int x = area.Left;
            foreach (var n in trail)
            {
                bool last = n == _view;
                string text = (n == _root ? "All" : n.Name) + (last ? "" : "  ›");
                var sz = g.MeasureText(text, Font);
                var r = new Rectangle(x, area.Top, sz.Width, Font.Height + S(4));
                g.DrawText(
                    text,
                    Font,
                    r,
                    last ? t.Text : t.Accent,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                if (!last)
                {
                    _crumbs.Add((n, r));
                }

                x += sz.Width + S(6);
            }

            area = Rectangle.FromLTRB(area.Left, area.Top + Font.Height + S(10), area.Right, area.Bottom);
        }

        var leaves = new List<TreemapNode>();
        void CollectLeaves(TreemapNode n)
        {
            if (n.IsLeaf)
            {
                leaves.Add(n);
            }
            else
            {
                n.Children.ForEach(CollectLeaves);
            }
        }

        CollectLeaves(_view);
        double min = leaves.Count > 0 ? leaves.Min(l => l.Value) : 0;
        double max = leaves.Count > 0 ? leaves.Max(l => l.Value) : 1;
        float gap = S(2f);
        int headerH = Font.Height + S(6);
        using var bold = new Font(Font, FontStyle.Bold);

        void Layout(TreemapNode parent, RectangleF r, int depth)
        {
            foreach (var (node, cell) in Squarify(parent.Children.Select(c => (c, c.Value)).ToList(), r))
            {
                var inner = RectangleF.Inflate(cell, -gap / 2, -gap / 2);
                if (inner.Width < 1 || inner.Height < 1)
                {
                    continue;
                }

                if (!node.IsLeaf && _headers && inner.Height > headerH * 2 && inner.Width > S(40))
                {
                    var head = new RectangleF(inner.Left, inner.Top, inner.Width, headerH);
                    var c = ColorOf(node, t, min, max);
                    using (var hb = new SolidBrush(_mode == TreemapColorMode.Group
                        ? ColorUtil.Blend(surface, c, 0.28f)
                        : ColorUtil.Blend(surface, t.Text, 0.08f)))
                    {
                        g.FillRectangle(hb, head);
                    }

                    g.DrawText(
                        $"{node.Name}  {Fmt(node.Value)}",
                        bold,
                        Rectangle.Round(RectangleF.FromLTRB(head.Left + S(6), head.Top, head.Right - S(4), head.Bottom)),
                        t.Text,
                        TextFormatFlags.Left
                            | TextFormatFlags.VerticalCenter
                            | TextFormatFlags.EndEllipsis
                            | TextFormatFlags.NoPrefix
                            | TextFormatFlags.SingleLine);
                    _cells.Add((node, head, true));
                    Layout(node, RectangleF.FromLTRB(inner.Left, inner.Top + headerH, inner.Right, inner.Bottom), depth + 1);
                }
                else if (!node.IsLeaf)
                {
                    // too small for a header: the group is drawn as one block
                    PaintLeaf(g, t, node, inner, ColorOf(node, t, min, max), bold, exporting);
                }
                else
                {
                    PaintLeaf(g, t, node, inner, ColorOf(node, t, min, max), bold, exporting);
                }
            }
        }

        Layout(_view, area, 0);

        if (!exporting && _hover != null)
        {
            var color = ColorOf(_hover, t, min, max);
            double parentTotal = _hover.Parent?.Value ?? _hover.Value;
            var rows = new List<(Color, string, string)> { (color, Fmt(_hover.Value), _hover.IsLeaf
                ? "value"
                : $"{_hover.Children.Count} items") };
            if (_hover.Parent != null && _hover.Parent != _root)
            {
                rows.Add((ColorUtil.WithAlpha(color, 110), $"{_hover.Value / parentTotal:P1}", "of " + _hover.Parent.Name));
            }

            rows.Add((ColorUtil.WithAlpha(color, 110), $"{_hover.Value / _root.Value:P1}", "of the total"));
            PaintTooltip(g, t, _mouse, _hover.Path, rows);
        }
    }

    private void PaintLeaf(ChartCanvas g, XTheme t, TreemapNode node, RectangleF r, Color fill, Font bold, bool exporting)
    {
        bool hot = !exporting && node == _hover;
        using (var b = new SolidBrush(hot ? ColorUtil.Blend(fill, t.IsDark ? Color.White : Color.Black, 0.12f) : fill))
        {
            g.FillRectangle(b, r);
        }

        _cells.Add((node, r, false));
        var fore = ChartPalette.TextOn(fill);
        int pad = S(5);
        if (r.Width < S(36) || r.Height < Font.Height + S(4))
        {
            return;
        }

        var tr = Rectangle.Round(RectangleF.FromLTRB(r.Left + pad, r.Top + S(3), r.Right - pad, r.Bottom - S(2)));
        g.DrawText(
            node.Name,
            bold,
            new Rectangle(tr.Left, tr.Top, tr.Width, bold.Height),
            fore,
            TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        if (r.Height >= bold.Height + Font.Height + S(6))
        {
            g.DrawText(
                Fmt(node.Value),
                Font,
                new Rectangle(tr.Left, tr.Top + bold.Height, tr.Width, Font.Height),
                fore,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    /// <summary>
    /// The node (leaf or group header) under a client point.
    /// </summary>
    public TreemapNode? NodeAt(Point p)
    {
        for (int i = _cells.Count - 1; i >= 0; i--)
        {
            if (_cells[i].Bounds.Contains(p))
            {
                return _cells[i].Node;
            }
        }

        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = e.Location;
        var h = ShowDataTable ? null : NodeAt(e.Location);
        bool overCrumb = _crumbs.Any(c => c.Bounds.Contains(e.Location));
        Cursor = overCrumb || (h != null && _drill && (h.Parent is { } p && p != _view || !h.IsLeaf)) ? Cursors.Hand : Cursors.Default;
        if (h != _hover || h != null)
        {
            bool changed = h != _hover;
            _hover = h;
            Invalidate();
            if (changed && h != null)
            {
                NodeHover?.Invoke(this, new TreemapNodeEventArgs(h));
            }
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = null;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || ShowDataTable)
        {
            return;
        }

        if (_crumbs.FirstOrDefault(c => c.Bounds.Contains(e.Location)) is { Node: { } crumb })
        {
            DrillTo(crumb);
            return;
        }

        if (NodeAt(e.Location) is not { } n)
        {
            return;
        }

        NodeClick?.Invoke(this, new TreemapNodeEventArgs(n));
        if (!_drill)
        {
            return;
        }

        // drill into the clicked group (a leaf drills into its group one level below the current view)
        var target = n.IsLeaf ? n.Parent : n;
        while (target != null && target.Parent != _view && target != _view)
        {
            target = target.Parent;
        }

        if (target != null && target != _view && !target.IsLeaf)
        {
            DrillTo(target);
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Right)
        {
            DrillUp();
        }
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Back or Keys.Escape || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Back or Keys.Escape && _view != _root)
        {
            DrillUp();
            e.Handled = true;
        }
    }

    protected override DataTable BuildTableCore()
    {
        var dt = new DataTable("Treemap");
        dt.Columns.Add("Path", typeof(string));
        dt.Columns.Add("Value", typeof(double));
        dt.Columns.Add("Share", typeof(string));
        double total = Math.Max(1e-12, _root.Value);
        void Add(TreemapNode n)
        {
            if (n.IsLeaf)
            {
                dt.Rows.Add(n.Path, n.Value, (n.Value / total).ToString("P1", CultureInfo.CurrentCulture));
            }
            else
            {
                n.Children.ForEach(Add);
            }
        }

        _root.Children.ForEach(Add);
        return dt;
    }
}
