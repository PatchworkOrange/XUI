using System.Collections;
using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// Owner-drawn, virtualized tree: icons or glyphs, tri-state check boxes, multi-select, lazy loading,
/// type-ahead search, filtering (matches plus their ancestors, highlighted), inline rename, drag-and-drop,
/// indent guides, and self-referencing data binding (KeyMember / ParentKeyMember).
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(AfterSelect)), DefaultProperty(nameof(Items))]
[Designer("XUI.Design.XTreeViewDesigner, XUI")]
[Design.SmartTag(nameof(Items), nameof(CheckBoxes), nameof(MultiSelect), nameof(ShowIndentGuides), nameof(LabelEdit), nameof(AllowDrag), nameof(FilterText))]
[Docking(DockingBehavior.Ask)]
[Description("Themed virtual tree view with check boxes, filtering, rename, drag-drop and data binding.")]
public partial class XTreeView : XControl, IColumnHost
{
    private readonly List<XTreeNode> _rows = [];
    private readonly HashSet<XTreeNode> _selected = [];
    private readonly HashSet<XTreeNode> _filterMatches = [];
    private XTreeNode? _focused;
    private XTreeNode? _anchor;
    private XTreeNode? _hot;
    private XTreeNode? _dropTarget;
    private TreeDropPosition _dropPos;
    private readonly XScrollBar _vbar = new() { Orientation = Orientation.Vertical };
    private readonly XScrollBar _hbar = new() { Orientation = Orientation.Horizontal };
    private int _top;
    private int _scrollX;
    private int _rowHeight = 30;
    private int _indent = 20;
    private int _contentW;
    private bool _checkBoxes;
    private bool _multi;
    private bool _guides = true;
    private bool _labelEdit;
    private bool _allowDrag;
    private bool _autoCheckChildren = true;
    private bool _fullRowSelect = true;
    private string _filter = "";
    private string _items = "";
    private string _pathSeparator = "\\";
    private string _typeAhead = "";
    private long _typeAheadAt;
    private TextBox? _editor;
    private XTreeNode? _editNode;
    private Point _dragStart;
    private XTreeNode? _dragArmed;
    private Color _selBack;
    private Color _hotBack;
    private Color _guideColor;
    private object? _dataSource;
    private string _keyMember = "";
    private string _parentMember = "";
    private string _displayMember = "";
    private string _glyphMember = "";

    public XTreeView()
    {
        Nodes = new XTreeNodeCollection(this);
        SetStyle(ControlStyles.Selectable, true);
        _vbar.Scroll += (_, _) =>
        {
            _top = _vbar.Value;
            PositionEditor();
            PositionCellEditor();
            Invalidate();
        };
        _hbar.Scroll += (_, _) =>
        {
            _scrollX = _hbar.Value;
            PositionEditor();
            PositionCellEditor();
            Invalidate();
        };
        _vbar.Cursor = _hbar.Cursor = Cursors.Default;
        Controls.Add(_vbar);
        Controls.Add(_hbar);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(260, 320);

    #region Events

    public event EventHandler<TreeNodeEventArgs>? AfterSelect;

    public event EventHandler<TreeNodeEventArgs>? NodeClick;
    public event EventHandler<TreeNodeEventArgs>? NodeDoubleClick;

    /// <summary>
    /// Raised before a node expands; populate lazy children here or Cancel.
    /// </summary>
    public event EventHandler<TreeNodeCancelEventArgs>? BeforeExpand;

    public event EventHandler<TreeNodeEventArgs>? AfterExpand;
    public event EventHandler<TreeNodeEventArgs>? AfterCollapse;
    public event EventHandler<TreeNodeEventArgs>? AfterCheck;
    public event EventHandler<TreeLabelEditEventArgs>? BeforeLabelEdit;
    public event EventHandler<TreeLabelEditEventArgs>? AfterLabelEdit;
    public event EventHandler<TreeNodeDropEventArgs>? NodeDropping;

    #endregion

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XTreeNodeCollection Nodes { get; }

    /// <summary>
    /// Designer-friendly node outline: one node per line, indent with two spaces, optional "|glyph".
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true)]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [Description("Nodes as an indented outline, e.g.\nMusic|E8D6\n  Rock\n    Night Ranger")]
    public string Items
    {
        get => _items;
        set
        {
            _items = value ?? "";
            Nodes.Clear();
            var stack = new List<XTreeNode>();
            foreach (var (level, text, glyph) in GlyphPainter.ParseOutline(_items))
            {
                var node = new XTreeNode(text, glyph);
                int lvl = Math.Min(level, stack.Count);
                if (lvl == 0)
                {
                    Nodes.Add(node);
                }
                else
                {
                    stack[lvl - 1].Nodes.Add(node);
                }

                if (stack.Count > lvl)
                {
                    stack.RemoveRange(lvl, stack.Count - lvl);
                }

                stack.Add(node);
            }

            foreach (var n in Nodes)
            {
                n.IsExpanded = true;
            }
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XTreeNode? SelectedNode
    {
        get => _focused;
        set
        {
            if (value != null)
            {
                Select(value, extend: false, toggle: false);
            }
            else
            {
                _selected.Clear();
                _focused = null;
                Invalidate();
            }
        }
    }

    [Browsable(false)]
    public IReadOnlyCollection<XTreeNode> SelectedNodes => _selected;

    [Category("Behavior"), DefaultValue(false)]
    public bool CheckBoxes
    {
        get => _checkBoxes;
        set
        {
            _checkBoxes = value;
            OnStructureChanged();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Checking a node checks its children; parents show the mixed state.")]
    public bool AutoCheckChildren
    {
        get => _autoCheckChildren;
        set => _autoCheckChildren = value;
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool MultiSelect
    {
        get => _multi;
        set => _multi = value;
    }

    [Category("Behavior"), DefaultValue(false), Description("F2 or slow double click renames a node.")]
    public bool LabelEdit
    {
        get => _labelEdit;
        set => _labelEdit = value;
    }

    [Category("Behavior"), DefaultValue(false), Description("Drag nodes to reorder or re-parent them.")]
    public bool AllowDrag
    {
        get => _allowDrag;
        set
        {
            _allowDrag = value;
            AllowDrop = value;
        }
    }

    [Category("Behavior"), DefaultValue("\\")]
    public string PathSeparator
    {
        get => _pathSeparator;
        set => _pathSeparator = value ?? "\\";
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowIndentGuides
    {
        get => _guides;
        set
        {
            _guides = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool FullRowSelect
    {
        get => _fullRowSelect;
        set
        {
            _fullRowSelect = value;
            Invalidate();
        }
    }

    [Category("Layout"), DefaultValue(30)]
    public int RowHeight
    {
        get => _rowHeight;
        set
        {
            _rowHeight = Math.Clamp(value, 16, 80);
            OnStructureChanged();
        }
    }

    [Category("Layout"), DefaultValue(20)]
    public int Indent
    {
        get => _indent;
        set
        {
            _indent = Math.Clamp(value, 8, 60);
            OnStructureChanged();
        }
    }

    [Category("Behavior"), DefaultValue(""), Description("Shows only matching nodes (and their ancestors), highlighted.")]
    public string FilterText
    {
        get => _filter;
        set
        {
            _filter = value ?? "";
            OnStructureChanged();
        }
    }

    [Category("Colors")]
    public Color SelectedBackColor
    {
        get => _selBack;
        set
        {
            _selBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color HotBackColor
    {
        get => _hotBack;
        set
        {
            _hotBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color IndentGuideColor
    {
        get => _guideColor;
        set
        {
            _guideColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeSelectedBackColor() => !_selBack.IsEmpty;
    private bool ShouldSerializeHotBackColor() => !_hotBack.IsEmpty;
    private bool ShouldSerializeIndentGuideColor() => !_guideColor.IsEmpty;
    private void ResetSelectedBackColor() => SelectedBackColor = Color.Empty;
    private void ResetHotBackColor() => HotBackColor = Color.Empty;
    private void ResetIndentGuideColor() => IndentGuideColor = Color.Empty;

    #endregion

    #region Data binding

    [Category("Data"), DefaultValue(null), AttributeProvider(typeof(IListSource)), Description("Flat list of items forming a tree via KeyMember / ParentKeyMember.")]
    public object? DataSource
    {
        get => _dataSource;
        set
        {
            _dataSource = value;
            RebuildFromData();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string KeyMember
    {
        get => _keyMember;
        set
        {
            _keyMember = value ?? "";
            RebuildFromData();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string ParentKeyMember
    {
        get => _parentMember;
        set
        {
            _parentMember = value ?? "";
            RebuildFromData();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string DisplayMember
    {
        get => _displayMember;
        set
        {
            _displayMember = value ?? "";
            RebuildFromData();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string GlyphMember
    {
        get => _glyphMember;
        set
        {
            _glyphMember = value ?? "";
            RebuildFromData();
        }
    }

    /// <summary>
    /// Rebuilds the nodes from DataSource (each node's Tag is its data item).
    /// </summary>
    public void RebuildFromData()
    {
        if (_dataSource == null || _keyMember.Length == 0)
        {
            return;
        }

        var list = ListBindingHelper.GetList(_dataSource, "") as IEnumerable;
        if (list == null)
        {
            return;
        }

        var items = list.Cast<object>().ToList();
        if (items.Count == 0)
        {
            Nodes.Clear();
            return;
        }

        var props = ListBindingHelper.GetListItemProperties(list);
        PropertyDescriptor? P(string m) => m.Length == 0 ? null : props.Find(m, true);
        var key = P(_keyMember);
        var parent = P(_parentMember);
        var disp = P(_displayMember);
        var glyph = P(_glyphMember);
        if (key == null)
        {
            return;
        }

        var byKey = new Dictionary<object, XTreeNode>();
        var nodes = new List<(XTreeNode Node, object? Parent)>();
        foreach (var it in items)
        {
            var k = key.GetValue(it);
            var node = new XTreeNode(
                Convert.ToString(disp?.GetValue(it) ?? it) ?? "",
                Convert.ToString(glyph?.GetValue(it)) ?? "")
            { Tag = it };
            if (k != null && k != DBNull.Value)
            {
                byKey[k] = node;
            }

            var pk = parent?.GetValue(it);
            nodes.Add((node, pk == DBNull.Value ? null : pk));
        }

        _suspendStructure = true;
        Nodes.Clear();
        foreach (var (node, pk) in nodes)
        {
            if (pk != null && byKey.TryGetValue(pk, out var p) && p != node)
            {
                p.Nodes.Add(node);
            }
            else
            {
                Nodes.Add(node);
            }
        }

        _suspendStructure = false;
        OnStructureChanged();
    }

    #endregion

    #region Structure

    private bool _suspendStructure;

    internal void OnStructureChanged()
    {
        if (_suspendStructure)
        {
            return;
        }

        RebuildRows();
        UpdateScrollBars();
        Invalidate();
    }

    internal void OnNodeRemoved(XTreeNode? node)
    {
        if (node == null)
        {
            _selected.Clear();
            _focused = null;
        }
        else
        {
            _selected.RemoveWhere(n => n == node || IsDescendant(n, node));
            if (_focused != null && (_focused == node || IsDescendant(_focused, node)))
            {
                _focused = null;
            }
        }

        OnStructureChanged();
    }

    private static bool IsDescendant(XTreeNode n, XTreeNode ancestor)
    {
        for (var p = n.Parent; p != null; p = p.Parent)
        {
            if (p == ancestor)
            {
                return true;
            }
        }

        return false;
    }

    private void RebuildRows()
    {
        _rows.Clear();
        _filterMatches.Clear();
        bool filtering = _filter.Length > 0;
        if (filtering)
        {
            foreach (var n in Nodes.SelectMany(n => new[] { n }.Concat(n.Descendants())))
            {
                if (n.Text.Contains(_filter, StringComparison.CurrentCultureIgnoreCase))
                {
                    _filterMatches.Add(n);
                }
            }
        }

        void Walk(IEnumerable<XTreeNode> nodes)
        {
            foreach (var n in Ordered(nodes))
            {
                if (filtering && !_filterMatches.Contains(n) && !n.Descendants().Any(_filterMatches.Contains))
                {
                    continue;
                }

                _rows.Add(n);
                if (n.IsExpanded || (filtering && n.Descendants().Any(_filterMatches.Contains)))
                {
                    Walk(n.Nodes);
                }
            }
        }

        Walk(Nodes);
        using var g = CreateGraphics();
        _contentW = 0;
        if (HasColumns)
        {
            _contentW = Header.TotalWidth;
        }
        else
        {
            foreach (var n in _rows.Take(2000))
            {
                _contentW = Math.Max(
                    _contentW,
                    TextLeft(n) + TextRenderer.MeasureText(
                        g,
                        n.Text,
                        n.Bold ? new Font(Font, FontStyle.Bold) : Font,
                        Size.Empty,
                        TextFormatFlags.NoPadding).Width + S(16));
            }
        }
    }

    /// <summary>
    /// Visible (expanded, unfiltered) nodes in display order.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<XTreeNode> VisibleNodes => _rows;

    public void ExpandAll()
    {
        _suspendStructure = true;
        foreach (var n in Nodes)
        {
            n.ExpandAll();
        }

        _suspendStructure = false;
        OnStructureChanged();
    }

    public void CollapseAll()
    {
        _suspendStructure = true;
        foreach (var n in Nodes)
        {
            n.CollapseAll();
        }

        _suspendStructure = false;
        OnStructureChanged();
    }

    public XTreeNode? FindNode(Func<XTreeNode, bool> predicate) => Nodes
        .SelectMany(n => new[] { n }.Concat(n.Descendants()))
        .FirstOrDefault(predicate);

    internal bool RaiseBeforeExpand(XTreeNode n)
    {
        var e = new TreeNodeCancelEventArgs(n);
        BeforeExpand?.Invoke(this, e);
        return !e.Cancel;
    }

    internal void RaiseAfterExpand(XTreeNode n, bool expanded)
    {
        if (expanded)
        {
            AfterExpand?.Invoke(this, new TreeNodeEventArgs(n));
        }
        else
        {
            AfterCollapse?.Invoke(this, new TreeNodeEventArgs(n));
        }
    }

    #endregion

    #region Checking

    internal bool SetCheck(XTreeNode node, CheckState state, bool userAction)
    {
        if (node.CheckState == state && !userAction)
        {
            return true;
        }

        node.SetCheckRaw(state);
        if (_autoCheckChildren && state != CheckState.Indeterminate)
        {
            foreach (var d in node.Descendants())
            {
                d.SetCheckRaw(state);
            }
        }

        if (_autoCheckChildren)
        {
            for (var p = node.Parent; p != null; p = p.Parent)
            {
                var states = p.Nodes.Select(c => c.CheckState).Distinct().ToList();
                p.SetCheckRaw(states.Count == 1 ? states[0] : CheckState.Indeterminate);
            }
        }

        Invalidate();
        AfterCheck?.Invoke(this, new TreeNodeEventArgs(node));
        return true;
    }

    /// <summary>
    /// All nodes whose CheckState is Checked.
    /// </summary>
    [Browsable(false)]
    public IEnumerable<XTreeNode> CheckedNodes => Nodes.SelectMany(n => new[] { n }.Concat(n.Descendants())).Where(n => n.Checked);

    #endregion

    #region Layout

    private int RowH => S(_rowHeight);

    private int Capacity => Math.Max(1, (Height - (_hbar.Visible ? S(14) : 0) - HeaderH) / RowH);

    private int ExpanderLeft(XTreeNode n) => S(6) + n.Level * S(_indent);
    private int CheckLeft(XTreeNode n) => ExpanderLeft(n) + S(20);
    private int IconLeft(XTreeNode n) => CheckLeft(n) + (_checkBoxes ? S(24) : 0);
    private bool HasIcon(XTreeNode n) => n.Image != null || n.Glyph.Length > 0;
    private int TextLeft(XTreeNode n) => IconLeft(n) + (HasIcon(n) ? S(24) : 0);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScrollBars();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        OnStructureChanged();
    }

    private void UpdateScrollBars()
    {
        int bar = S(14);
        _hbar.Visible = _contentW > Width - bar;
        _vbar.SetBounds(Width - bar, HeaderH, bar, Height - HeaderH - (_hbar.Visible ? bar : 0));
        _hbar.SetBounds(0, Height - bar, Width - bar, bar);
        _vbar.Maximum = Math.Max(0, _rows.Count - 1);
        _vbar.LargeChange = Capacity;
        _vbar.Visible = _rows.Count > Capacity;
        _top = Math.Clamp(_top, 0, _vbar.MaxValue);
        _vbar.Value = _top;
        _hbar.Maximum = Math.Max(0, _contentW);
        _hbar.LargeChange = Math.Max(1, Width - bar);
        _scrollX = _hbar.Visible ? Math.Clamp(_scrollX, 0, _hbar.MaxValue) : 0;
        _hbar.Value = _scrollX;
    }

    internal void ScrollIntoView(XTreeNode n)
    {
        int i = _rows.IndexOf(n);
        if (i < 0)
        {
            return;
        }

        if (i < _top)
        {
            _top = i;
        }
        else if (i >= _top + Capacity)
        {
            _top = i - Capacity + 1;
        }

        UpdateScrollBars();
        Invalidate();
    }

    private Rectangle RowRect(int i) => new(0, HeaderH + (i - _top) * RowH, Width - (_vbar.Visible ? S(14) : 0), RowH);

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(BackColor.A == 255 ? BackColor : t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        bool focused = Focused || ContainsFocus;
        var guide = _guideColor.Or(ColorUtil.WithAlpha(t.Text, 30));
        using var bold = new Font(Font, FontStyle.Bold);
        if (HasColumns)
        {
            Header.Layout(-_scrollX, 0, HeaderH, Width - (_vbar.Visible ? S(14) : 0));
        }

        int treeRight = HasColumns ? TreeColumnRight : int.MaxValue;
        int last = Math.Min(_rows.Count - 1, _top + Capacity);
        for (int i = _top; i <= last; i++)
        {
            var n = _rows[i];
            var rr = RowRect(i);
            bool sel = _selected.Contains(n);
            bool hot = n == _hot;
            int ox = -_scrollX;
            var bgRect = _fullRowSelect
                ? Rectangle.Inflate(rr, -S(4), -S(1))
                : Rectangle.FromLTRB(
                    TextLeft(n) - S(4) + ox,
                    rr.Top + S(1),
                    Math.Min(rr.Right, TextLeft(n) + ox + TextRenderer.MeasureText(g, n.Text, Font).Width + S(4)),
                    rr.Bottom - S(1));
            if (sel)
            {
                Painter.FillShape(
                    g,
                    _selBack.Or(focused ? ColorUtil.WithAlpha(t.Accent, 55) : ColorUtil.WithAlpha(t.Text, 25)),
                    bgRect,
                    S(4f),
                    CornerShape);
            }
            else if (hot)
            {
                Painter.FillShape(g, _hotBack.Or(ColorUtil.WithAlpha(t.Text, 16)), bgRect, S(4f), CornerShape);
            }

            if (sel && n == _focused && focused)
            {
                Painter.FillShape(
                    g,
                    t.Accent,
                    new RectangleF(bgRect.Left, rr.Top + rr.Height * 0.28f, S(3f), rr.Height * 0.44f),
                    S(1.5f),
                    CornerShape);
            }

            if (n == _dropTarget)
            {
                PaintDropFeedback(g, rr, n);
            }

            if (_guides)
            {
                using (var gp = new Pen(guide))
                {
                    for (var p = n.Parent; p != null; p = p.Parent)
                    {
                        int gx = ExpanderLeft(p) + S(9) + ox;
                        g.DrawLine(gp, gx, rr.Top, gx, rr.Bottom);
                    }
                }
            }

            var fore = !n.Enabled ? t.TextDisabled : n.ForeColor.Or(t.Text);
            if (n.HasChildren)
            {
                Painter.Chevron(
                    g,
                    t.TextMuted,
                    new RectangleF(ExpanderLeft(n) + ox, rr.Top, S(18f), rr.Height),
                    S(7f),
                    n.IsExpanded ? ArrowDirection.Down : ArrowDirection.Right,
                    S(1.4f));
            }

            if (_checkBoxes)
            {
                PaintCheck(g, new Rectangle(CheckLeft(n) + ox, rr.Top + (rr.Height - S(16)) / 2, S(16), S(16)), n.CheckState, n.Enabled);
            }

            if (HasIcon(n))
            {
                GlyphPainter.DrawIcon(
                    g,
                    n.Image,
                    n.Glyph,
                    new Rectangle(IconLeft(n) + ox, rr.Top, S(20), rr.Height),
                    n.Enabled ? t.TextMuted : t.TextDisabled,
                    S(16f),
                    n.Enabled);
            }

            if (HasColumns)
            {
                PaintCells(g, n, rr, fore);
                PaintFocusedCell(g, n, rr);
            }

            if (n == _editNode)
            {
                continue;
            }

            var font = n.Bold ? bold : Font;
            var tr = Rectangle.FromLTRB(TextLeft(n) + ox, rr.Top, Math.Min(rr.Right - S(4), treeRight - S(6)), rr.Bottom);
            if (_filter.Length > 0 && _filterMatches.Contains(n))
            {
                int idx = n.Text.IndexOf(_filter, StringComparison.CurrentCultureIgnoreCase);
                int pre = idx == 0 ? 0 : TextRenderer.MeasureText(g, n.Text[..idx], font, Size.Empty, TextFormatFlags.NoPadding).Width;
                int len = TextRenderer.MeasureText(
                    g,
                    n.Text.Substring(idx, _filter.Length),
                    font,
                    Size.Empty,
                    TextFormatFlags.NoPadding).Width;
                using var hb = new SolidBrush(ColorUtil.WithAlpha(t.Warning, 110));
                g.FillRectangle(hb, tr.Left + pre, rr.Top + S(6), len, rr.Height - S(12));
            }
            else if (_filter.Length > 0)
            {
                fore = t.TextMuted;
            }

            TextRenderer.DrawText(
                g,
                n.Text,
                font,
                tr,
                fore,
                TextFormatFlags.VerticalCenter
                    | TextFormatFlags.Left
                    | TextFormatFlags.SingleLine
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding);
        }

        if (HasColumns)
        {
            PaintHeader(g);
        }

        if (_rows.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                _filter.Length > 0 ? "No matching items" : DesignMode ? "XTreeView: set Items in the smart tag" : "",
                Font,
                ClientRectangle,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private void PaintCheck(Graphics g, Rectangle r, CheckState s, bool enabled)
    {
        var t = Theme;
        if (s == CheckState.Checked)
        {
            Painter.FillShape(g, enabled ? t.Accent : t.TextDisabled, r, S(3f), CornerShape);
            using var pen = new Pen(t.AccentText, S(1.7f))
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round
            };
            float w = r.Width;
            g.DrawLines(
                pen,
                [
                    new PointF(r.X + w * .25f, r.Y + w * .52f),
                    new PointF(r.X + w * .43f, r.Y + w * .70f),
                    new PointF(r.X + w * .76f, r.Y + w * .32f)]);
        }
        else
        {
            Painter.DrawShape(g, enabled ? t.TextMuted : t.TextDisabled, S(1.2f), r, S(3f), CornerShape);
            if (s == CheckState.Indeterminate)
            {
                Painter.FillShape(g, t.Accent, Rectangle.Inflate(r, -S(4), -S(4)), S(1.5f), CornerShape);
            }
        }
    }

    private void PaintDropFeedback(Graphics g, Rectangle rr, XTreeNode n)
    {
        var t = Theme;
        int x = TextLeft(n) - S(20) - _scrollX;
        switch (_dropPos)
        {
            case TreeDropPosition.Inside:
                Painter.DrawShape(g, t.Accent, S(2f), Rectangle.Inflate(rr, -S(4), -S(1)), S(4f), CornerShape);
                break;
            case TreeDropPosition.Before:
                using (var b = new SolidBrush(t.Accent))
                {
                    g.FillRectangle(b, x, rr.Top - S(1), rr.Right - x, S(3));
                }

                break;
            default:
                using (var b = new SolidBrush(t.Accent))
                {
                    g.FillRectangle(b, x, rr.Bottom - S(2), rr.Right - x, S(3));
                }

                break;
        }
    }

    #endregion

    #region Selection

    private void Select(XTreeNode n, bool extend, bool toggle)
    {
        if (!n.Enabled)
        {
            return;
        }

        if (_multi && extend && _anchor != null)
        {
            int a = _rows.IndexOf(_anchor);
            int b = _rows.IndexOf(n);
            if (a >= 0 && b >= 0)
            {
                if (!toggle)
                {
                    _selected.Clear();
                }

                for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++)
                {
                    _selected.Add(_rows[i]);
                }
            }
        }
        else if (_multi && toggle)
        {
            if (!_selected.Remove(n))
            {
                _selected.Add(n);
            }

            _anchor = n;
        }
        else
        {
            _selected.Clear();
            _selected.Add(n);
            _anchor = n;
        }

        bool changed = _focused != n;
        _focused = n;
        ScrollIntoView(n);
        Invalidate();
        if (changed || !extend)
        {
            AfterSelect?.Invoke(this, new TreeNodeEventArgs(n));
        }
    }

    #endregion

    #region Mouse

    private (int row, string part) Hit(Point p)
    {
        if (p.Y < HeaderH)
        {
            return (-1, "header");
        }

        int i = _top + (p.Y - HeaderH) / RowH;
        if (i < 0 || i >= _rows.Count || p.Y < 0)
        {
            return (-1, "");
        }

        var n = _rows[i];
        int x = p.X + _scrollX;
        if (n.HasChildren && x >= ExpanderLeft(n) && x < ExpanderLeft(n) + S(20))
        {
            return (i, "expander");
        }

        if (_checkBoxes && x >= CheckLeft(n) && x < CheckLeft(n) + S(20))
        {
            return (i, "check");
        }

        return (i, "row");
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragArmed != null && e.Button == MouseButtons.Left && _allowDrag &&
            (Math.Abs(e.X - _dragStart.X) > SystemInformation.DragSize.Width
                || Math.Abs(e.Y - _dragStart.Y) > SystemInformation.DragSize.Height))
        {
            var node = _dragArmed;
            _dragArmed = null;
            _renameArmed = false;
            var data = new DataObject(typeof(XTreeNode).FullName!, node);
            data.SetText(node.Text);
            DoDragDrop(data, DragDropEffects.Move | DragDropEffects.Copy);
            _dropTarget = null;
            Invalidate();
            return;
        }

        if (HasColumns && Header.MouseMove(e, HeaderArea))
        {
            if (_hot != null)
            {
                _hot = null;
                Invalidate();
            }

            return;
        }

        var (row, part) = Hit(e.Location);
        var hot = row >= 0 ? _rows[row] : null;
        Cursor = part is "expander" or "check" ? Cursors.Hand : Cursors.Default;
        if (hot != _hot)
        {
            _hot = hot;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (HasColumns)
        {
            Header.MouseLeave();
        }

        _hot = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        // a double-click that lands just after a slow-click edit began means "open", not "edit"
        bool undoEdit = (_editor != null || _cellEditor != null)
            && e.Clicks >= 2
            && Environment.TickCount64 - _editStartedAt <= SystemInformation.DoubleClickTime;
        if (undoEdit)
        {
            CancelEdit();
            CancelCellEdit();
        }

        Focus();
        CommitEdit();
        CommitCellEdit();
        _renameArmed = false;
        if (HasColumns && Header.MouseDown(e, HeaderArea))
        {
            return;
        }

        var (row, part) = Hit(e.Location);
        if (row < 0)
        {
            return;
        }

        var n = _rows[row];
        if (undoEdit && part == "row")
        {
            NodeDoubleClick?.Invoke(this, new TreeNodeEventArgs(n));
            if (n.HasChildren)
            {
                n.Toggle();
            }

            return;
        }

        if (e.Button == MouseButtons.Right)
        {
            if (!_selected.Contains(n))
            {
                Select(n, false, false);
            }

            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        switch (part)
        {
            case "expander":
                n.Toggle();
                break;
            case "check":
                if (n.Enabled)
                {
                    SetCheck(n, n.CheckState == CheckState.Checked ? CheckState.Unchecked : CheckState.Checked, true);
                }

                break;
            default:
                {
                    bool wasSelected = n == _focused && _selected.Count == 1;
                    var col = HasColumns ? ColumnAtX(e.X) : null;
                    bool treeCol = col == null || col == Columns.FirstOrDefault(c => c.Visible);
                    bool plain = !ModifierKeys.HasFlag(Keys.Shift) && !ModifierKeys.HasFlag(Keys.Control);
                    // a check-box cell toggles on click
                    if (!treeCol && col != null && plain && CanEditCell(n, col) && GetValue(n, col) is bool bv)
                    {
                        Select(n, false, false);
                        _focusColumn = col;
                        SetValue(n, col, !bv);
                        break;
                    }

                    Select(n, ModifierKeys.HasFlag(Keys.Shift), ModifierKeys.HasFlag(Keys.Control));
                    if (col != null)
                    {
                        _focusColumn = col;
                    }

                    NodeClick?.Invoke(this, new TreeNodeEventArgs(n));
                    if (e.Clicks >= 2)
                    {
                        if (!treeCol && col != null && CanEditCell(n, col))
                        {
                            BeginCellEdit(n, col);
                            break;
                        }

                        NodeDoubleClick?.Invoke(this, new TreeNodeEventArgs(n));
                        if (n.HasChildren)
                        {
                            n.Toggle();
                        }

                        break;
                    }

                    if (_allowDrag)
                    {
                        _dragArmed = n;
                        _dragStart = e.Location;
                    }

                    // slow click on the selected node: rename (tree column) or edit the cell, on release
                    if (wasSelected && plain)
                    {
                        int x = e.X + _scrollX;
                        _renameArmed = treeCol ? _labelEdit && x >= TextLeft(n) : col != null && CanEditCell(n, col);
                        _renameColumn = treeCol ? null : col;
                    }

                    break;
                }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragArmed = null;
        if (HasColumns)
        {
            Header.MouseUp(e, HeaderArea);
        }

        if (_renameArmed && _focused != null)
        {
            _renameArmed = false;
            if (_renameColumn != null)
            {
                BeginCellEdit(_focused, _renameColumn);
            }
            else
            {
                BeginEdit(_focused);
            }
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (ModifierKeys.HasFlag(Keys.Shift) && _hbar.Visible)
        {
            _scrollX = Math.Clamp(_scrollX - Math.Sign(e.Delta) * S(40), 0, _hbar.MaxValue);
        }
        else
        {
            _top = Math.Clamp(_top - Math.Sign(e.Delta) * SystemInformation.MouseWheelScrollLines, 0, _vbar.MaxValue);
        }

        UpdateScrollBars();
        PositionEditor();
        PositionCellEditor();
        Invalidate();
    }

    #endregion

    #region Drag & drop

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        if (ListItemsOver(e))
        {
            return;
        }

        if (e.Data?.GetData(typeof(XTreeNode).FullName!) is not XTreeNode node)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        var p = PointToClient(new Point(e.X, e.Y));
        var (row, _) = Hit(p);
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

        if (row < 0)
        {
            _dropTarget = null;
            e.Effect = DragDropEffects.None;
            Invalidate();
            return;
        }

        var target = _rows[row];
        int within = p.Y - RowRect(row).Top;
        _dropPos = within < RowH / 4 ? TreeDropPosition.Before : within > RowH * 3 / 4 ? TreeDropPosition.After : TreeDropPosition.Inside;
        bool invalid = target == node || IsDescendant(target, node);
        e.Effect = invalid ? DragDropEffects.None : DragDropEffects.Move;
        _dropTarget = invalid ? null : target;
        Invalidate();
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        _dropTarget = null;
        Invalidate();
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        var target = _dropTarget;
        _dropTarget = null;
        Invalidate();
        if (ListItemsDrop(e, target))
        {
            return;
        }

        if (target == null || e.Data?.GetData(typeof(XTreeNode).FullName!) is not XTreeNode node)
        {
            return;
        }

        bool copy = (e.KeyState & 8) != 0 && node.TreeView != this;
        if (copy)
        {
            node = CloneNode(node);
        }

        MoveNode(node, target, _dropPos);
    }

    /// <summary>
    /// Moves a node relative to a target (raises NodeDropping).
    /// </summary>
    public bool MoveNode(XTreeNode node, XTreeNode target, TreeDropPosition position)
    {
        if (target == node || IsDescendant(target, node))
        {
            return false;
        }

        var args = new TreeNodeDropEventArgs(node, target, position);
        NodeDropping?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        node.Remove();
        if (position == TreeDropPosition.Inside)
        {
            target.Nodes.Add(node);
            target.Expand();
        }
        else
        {
            var coll = target.Parent?.Nodes ?? Nodes;
            int idx = coll.IndexOf(target) + (position == TreeDropPosition.After ? 1 : 0);
            coll.Insert(Math.Clamp(idx, 0, coll.Count), node);
        }

        Select(node, false, false);
        return true;
    }

    #endregion

    #region Keyboard

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up
            or Keys.Down
            or Keys.Left
            or Keys.Right
            or Keys.Home
            or Keys.End
            or Keys.PageUp
            or Keys.PageDown
            or Keys.Enter
        || (keyData & Keys.KeyCode) == Keys.Tab && HasColumns && _allowCellEdit || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_rows.Count == 0)
        {
            return;
        }

        int i = _focused == null ? -1 : _rows.IndexOf(_focused);
        var n = i >= 0 ? _rows[i] : null;
        void Go(int idx)
        {
            idx = Math.Clamp(idx, 0, _rows.Count - 1);
            Select(_rows[idx], e.Shift, e.Control);
        }

        switch (e.KeyCode)
        {
            case Keys.Up:
                Go(i - 1);
                break;
            case Keys.Down:
                Go(i + 1);
                break;
            case Keys.PageUp:
                Go(i - Capacity);
                break;
            case Keys.PageDown:
                Go(i + Capacity);
                break;
            case Keys.Home:
                Go(0);
                break;
            case Keys.End:
                Go(_rows.Count - 1);
                break;
            case Keys.Left when n != null:
                if (n.IsExpanded)
                {
                    n.Collapse();
                }
                else if (n.Parent != null)
                {
                    Select(n.Parent, false, false);
                }

                break;
            case Keys.Right when n != null:
                if (n.HasChildren && !n.IsExpanded)
                {
                    n.Expand();
                }
                else if (n.Nodes.Count > 0)
                {
                    Select(n.Nodes[0], false, false);
                }

                break;
            case Keys.Multiply when n != null:
                n.ExpandAll();
                break;
            case Keys.Space when n != null && _checkBoxes:
                SetCheck(n, n.Checked ? CheckState.Unchecked : CheckState.Checked, true);
                break;
            case Keys.Enter when n != null:
                NodeDoubleClick?.Invoke(this, new TreeNodeEventArgs(n));
                if (n.HasChildren)
                {
                    n.Toggle();
                }

                break;
            case Keys.F2 when n != null
                && HasColumns
                && _focusColumn != null
                && _focusColumn != Columns.FirstOrDefault(c => c.Visible)
                && CanEditCell(n, _focusColumn):
                BeginCellEdit(n, _focusColumn);
                break;
            case Keys.F2 when n != null && _labelEdit:
                BeginEdit(n);
                break;
            case Keys.Space when n != null
                && HasColumns
                && _focusColumn != null
                && CanEditCell(n, _focusColumn)
                && GetValue(n, _focusColumn) is bool fb:
                SetValue(n, _focusColumn, !fb);
                break;
            case Keys.Tab when HasColumns && _allowCellEdit:
                MoveFocusColumn(e.Shift ? -1 : 1);
                break;
            case Keys.A when e.Control && _multi:
                _selected.Clear();
                foreach (var r in _rows)
                {
                    _selected.Add(r);
                }

                Invalidate();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (char.IsControl(e.KeyChar) || e.KeyChar == ' ' || _rows.Count == 0)
        {
            return;
        }

        long now = Environment.TickCount64;
        _typeAhead = now - _typeAheadAt > 900 ? e.KeyChar.ToString() : _typeAhead + e.KeyChar;
        _typeAheadAt = now;
        int start = _focused == null ? 0 : _rows.IndexOf(_focused) + (_typeAhead.Length == 1 ? 1 : 0);
        for (int k = 0; k < _rows.Count; k++)
        {
            var cand = _rows[(start + k) % _rows.Count];
            if (cand.Text.StartsWith(_typeAhead, StringComparison.CurrentCultureIgnoreCase))
            {
                Select(cand, false, false);
                break;
            }
        }

        e.Handled = true;
    }

    #endregion

    #region Label edit

    public void BeginEdit(XTreeNode n)
    {
        var args = new TreeLabelEditEventArgs(n, n.Text);
        BeforeLabelEdit?.Invoke(this, args);
        if (args.Cancel)
        {
            return;
        }

        CommitEdit();
        ScrollIntoView(n);
        _editNode = n;
        _editor = new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            Text = n.Text,
            Font = n.Bold ? new Font(Font, FontStyle.Bold) : Font,
            BackColor = Theme.InputBack,
            ForeColor = Theme.Text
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
        _editStartedAt = Environment.TickCount64;
        PositionEditor();
        _editor.Focus();
        _editor.SelectAll();
        Invalidate();
    }

    private void PositionEditor()
    {
        if (_editor == null || _editNode == null)
        {
            return;
        }

        int i = _rows.IndexOf(_editNode);
        if (i < _top || i >= _top + Capacity)
        {
            _editor.Visible = false;
            return;
        }

        var rr = RowRect(i);
        int x = TextLeft(_editNode) - _scrollX - S(3);
        _editor.Visible = true;
        int right = HasColumns ? Math.Min(rr.Right, TreeColumnRight) : rr.Right;
        _editor.SetBounds(
            x,
            rr.Top + (rr.Height - _editor.PreferredHeight) / 2,
            Math.Max(S(80), right - x - S(6)),
            _editor.PreferredHeight);
    }

    private void CommitEdit()
    {
        if (_editor == null || _editNode == null)
        {
            return;
        }

        var node = _editNode;
        var text = _editor.Text;
        CloseEditor();
        var args = new TreeLabelEditEventArgs(node, text);
        AfterLabelEdit?.Invoke(this, args);
        if (!args.Cancel && args.Label.Trim().Length > 0)
        {
            node.Text = args.Label;
        }
    }

    private void CancelEdit() => CloseEditor();

    private void CloseEditor()
    {
        var ed = _editor;
        _editor = null;
        _editNode = null;
        if (ed != null)
        {
            Controls.Remove(ed);
            ed.Dispose();
        }

        Invalidate();
    }

    #endregion
}
