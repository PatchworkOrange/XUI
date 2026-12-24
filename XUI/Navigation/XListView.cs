using System.Collections;
using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// Themed, virtualized list view: Large icons, Tiles (icon + title + description), List and Details (sortable,
/// resizable columns) views; collapsible groups; check boxes; multi-select with rubber-band-free keyboard and mouse
/// conventions; type-ahead; filtering; data binding (DataSource + members). Handles 100,000 items.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ItemActivate)), DefaultProperty(nameof(View))]
[Designer("XUI.Design.XListViewDesigner, XUI")]
[Design.SmartTag(nameof(View), nameof(ItemsText), nameof(ShowGroups), nameof(CheckBoxes), nameof(MultiSelect), nameof(TileWidth), nameof(IconSize), nameof(Columns))]
[Docking(DockingBehavior.Ask)]
[Description("List view with large icons, tiles, list and details views, groups, check boxes and sorting.")]
public partial class XListView : XControl, IColumnHost
{
    private ListViewMode _view = ListViewMode.LargeIcons;
    private readonly List<Cell> _cells = [];
    private readonly HashSet<XListItem> _selected = [];
    private readonly HashSet<string> _collapsed = new(StringComparer.CurrentCultureIgnoreCase);
    private readonly XScrollBar _vbar = new() { Orientation = Orientation.Vertical };
    private readonly XScrollBar _hbar = new() { Orientation = Orientation.Horizontal };
    private readonly ColumnHeaderStrip _header;
    private XListItem? _focused;
    private XListItem? _anchor;
    private XListItem? _hot;
    private string? _hotGroup;
    private int _scrollY;
    private int _scrollX;
    private int _contentH;
    private int _contentW;
    private int _tileWidth = 260;
    private int _iconSize = 48;
    private int _rowHeight = 30;
    private bool _showGroups;
    private bool _checkBoxes;
    private bool _multi = true;
    private bool _hideSelection;
    private string _filter = "";
    private string _itemsText = "";
    private string _emptyText = "No items";
    private string _typeAhead = "";
    private long _typeAheadAt;
    private object? _dataSource;
    private string _displayMember = "";
    private string _descriptionMember = "";
    private string _glyphMember = "";
    private string _imageMember = "";
    private string _groupMember = "";
    private XListColumn? _sortColumn;
    private Comparison<XListItem>? _customSort;
    private XToolTip? _tip;
    private bool _layoutPending = true;

    public XListView()
    {
        Items = new XListItemCollection(this);
        Columns = new XListColumnCollection(this);
        _header = new ColumnHeaderStrip(this, Columns);
        _header.ColumnClick += c =>
        {
            _header.CycleSort(c);
            _sortColumn = c.SortOrder == SortOrder.None ? null : c;
            ColumnClick?.Invoke(this, new ListColumnEventArgs(c));
            OnItemsChanged();
        };
        _header.Resized += () =>
        {
            _layoutPending = true;
            Invalidate();
        };
        _header.FitRequested += FitColumn;
        SetStyle(ControlStyles.Selectable, true);
        _vbar.Scroll += (_, _) =>
        {
            _scrollY = _vbar.Value;
            PositionEditor();
            Invalidate();
        };
        _hbar.Scroll += (_, _) =>
        {
            _scrollX = _hbar.Value;
            PositionEditor();
            Invalidate();
        };
        _vbar.Cursor = _hbar.Cursor = Cursors.Default;
        Controls.Add(_vbar);
        Controls.Add(_hbar);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(420, 300);

    #region Events

    /// <summary>
    /// Double-click or Enter on an item.
    /// </summary>
    public event EventHandler<ListItemEventArgs>? ItemActivate;

    public event EventHandler? SelectedIndexChanged;
    public event EventHandler<ListItemEventArgs>? ItemChecked;
    public event EventHandler<ListColumnEventArgs>? ColumnClick;

    internal void RaiseItemChecked(XListItem item) => ItemChecked?.Invoke(this, new ListItemEventArgs(item));

    #endregion

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XListItemCollection Items { get; }

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), Description("Columns of the Details view.")]
    [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public XListColumnCollection Columns { get; }

    [Category("Appearance"), DefaultValue(ListViewMode.LargeIcons)]
    public ListViewMode View
    {
        get => _view;
        set
        {
            _view = value;
            _scrollY = 0;
            OnItemsChanged();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Show group headers (items' Group).")]
    public bool ShowGroups
    {
        get => _showGroups;
        set
        {
            _showGroups = value;
            OnItemsChanged();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool CheckBoxes
    {
        get => _checkBoxes;
        set
        {
            _checkBoxes = value;
            OnItemsChanged();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool MultiSelect
    {
        get => _multi;
        set => _multi = value;
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool HideSelection
    {
        get => _hideSelection;
        set
        {
            _hideSelection = value;
            Invalidate();
        }
    }

    [Category("Layout"), DefaultValue(260), Description("Tile width in Tiles view (96-DPI pixels).")]
    public int TileWidth
    {
        get => _tileWidth;
        set
        {
            _tileWidth = Math.Clamp(value, 120, 800);
            OnItemsChanged();
        }
    }

    [Category("Layout"), DefaultValue(48), Description("Icon size in Large icons view; Tiles use 3/4 of it.")]
    public int IconSize
    {
        get => _iconSize;
        set
        {
            _iconSize = Math.Clamp(value, 16, 256);
            OnItemsChanged();
        }
    }

    [Category("Layout"), DefaultValue(30), Description("Row height in List and Details views.")]
    public int RowHeight
    {
        get => _rowHeight;
        set
        {
            _rowHeight = Math.Clamp(value, 18, 120);
            OnItemsChanged();
        }
    }

    [Category("Behavior"), DefaultValue(""), Description("Shows only items whose text, description or sub-items contain this.")]
    public string FilterText
    {
        get => _filter;
        set
        {
            _filter = value ?? "";
            OnItemsChanged();
        }
    }

    [Category("Appearance"), DefaultValue("No items"), Localizable(true)]
    public string EmptyText
    {
        get => _emptyText;
        set
        {
            _emptyText = value ?? "";
            Invalidate();
        }
    }

    /// <summary>
    /// Designer-friendly items: one per line, "Text|glyph|description|group|sub1;sub2".
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true)]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [Description("Items, one per line: Text|glyph|description|group|sub1;sub2")]
    public string ItemsText
    {
        get => _itemsText;
        set
        {
            _itemsText = value ?? "";
            var list = new List<XListItem>();
            foreach (var line in _itemsText.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0))
            {
                var p = line.Split('|');
                var it = new XListItem(p[0].Trim(), p.Length > 1 ? p[1].Trim() : "")
                {
                    Description = p.Length > 2 ? p[2].Trim() : "",
                    Group = p.Length > 3 ? p[3].Trim() : ""
                };
                if (p.Length > 4)
                {
                    it.SubItems.AddRange(p[4].Split(';').Select(s => s.Trim()).ToArray());
                }

                list.Add(it);
            }

            Items.Clear();
            Items.AddRange(list);
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XListItem? FocusedItem
    {
        get => _focused;
        set
        {
            if (value != null)
            {
                Select(value, false, false);
            }
        }
    }

    [Browsable(false)]
    public IReadOnlyCollection<XListItem> SelectedItems => _selected;

    [Browsable(false)]
    public IEnumerable<XListItem> CheckedItems => Items.Where(i => i.Checked);

    /// <summary>
    /// The first selected item; setting it selects just that item (null clears the selection).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XListItem? SelectedItem
    {
        get
        {
            EnsureLayout();
            return _ordered.FirstOrDefault(_selected.Contains) ?? _selected.FirstOrDefault();
        }
        set
        {
            _selected.Clear();
            if (value != null && value.Owner == this)
            {
                _selected.Add(value);
                _focused = _anchor = value;
            }

            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Items in display order (filtered, sorted, grouped; collapsed groups included).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<XListItem> DisplayedItems
    {
        get
        {
            EnsureLayout();
            return _ordered;
        }
    }

    /// <summary>
    /// A custom sort; null = sort by the clicked column.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Comparison<XListItem>? CustomSort
    {
        get => _customSort;
        set
        {
            _customSort = value;
            OnItemsChanged();
        }
    }

    #endregion

    #region Data binding

    [Category("Data"), DefaultValue(null), AttributeProvider(typeof(IListSource))]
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
    public string DescriptionMember
    {
        get => _descriptionMember;
        set
        {
            _descriptionMember = value ?? "";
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

    [Category("Data"), DefaultValue("")]
    public string ImageMember
    {
        get => _imageMember;
        set
        {
            _imageMember = value ?? "";
            RebuildFromData();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string GroupMember
    {
        get => _groupMember;
        set
        {
            _groupMember = value ?? "";
            RebuildFromData();
        }
    }

    /// <summary>
    /// Rebuilds the items from DataSource (each item's Tag is its data object; columns read their FieldName from it).
    /// </summary>
    public void RebuildFromData()
    {
        if (_dataSource == null)
        {
            return;
        }

        if (ListBindingHelper.GetList(_dataSource, "") is not IEnumerable list)
        {
            return;
        }

        var props = ListBindingHelper.GetListItemProperties(list);
        PropertyDescriptor? P(string m) => m.Length == 0 ? null : props.Find(m, true);
        var disp = P(_displayMember);
        var desc = P(_descriptionMember);
        var glyph = P(_glyphMember);
        var img = P(_imageMember);
        var grp = P(_groupMember);
        var items = new List<XListItem>();
        foreach (var o in list)
        {
            items.Add(new XListItem(Convert.ToString(disp?.GetValue(o) ?? o) ?? "", Convert.ToString(glyph?.GetValue(o)) ?? "")
            {
                Description = Convert.ToString(desc?.GetValue(o)) ?? "",
                Image = img?.GetValue(o) as Image,
                Group = Convert.ToString(grp?.GetValue(o)) ?? "",
                Tag = o,
            });
        }

        Items.Clear();
        Items.AddRange(items);
        if (Columns.Count == 0 && _view == ListViewMode.Details)
        {
            foreach (PropertyDescriptor pd in props)
            {
                if (pd.IsBrowsable && Columns.Count < 8)
                {
                    Columns.Add(pd.DisplayName, pd.Name);
                }
            }
        }
    }

    /// <summary>
    /// Sorts by a column (None clears the sort).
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

        OnItemsChanged();
    }

    /// <summary>
    /// The raw value an item shows in a column.
    /// </summary>
    public object? GetValue(XListItem item, XListColumn column)
    {
        if (column.FieldName.Length > 0 && item.Tag != null)
        {
            return ColumnHeaderStrip.ReadField(item.Tag, column.FieldName);
        }

        int index = Columns.IndexOf(column);
        if (index == 0)
        {
            return item.Text;
        }

        return index > 0 && index - 1 < item.SubItems.Count ? item.SubItems[index - 1] : null;
    }

    #endregion

    #region Structure / layout

    private List<XListItem> _ordered = [];

    internal void OnItemsChanged()
    {
        _layoutPending = true;
        Invalidate();
    }

    internal void OnItemChanged(XListItem item, bool layout)
    {
        if (layout)
        {
            _layoutPending = true;
        }

        Invalidate();
    }

    internal void OnItemRemoved(XListItem? item)
    {
        if (item == null)
        {
            _selected.Clear();
            _focused = _anchor = _hot = null;
        }
        else
        {
            _selected.Remove(item);
            if (_focused == item)
            {
                _focused = null;
            }

            if (_anchor == item)
            {
                _anchor = null;
            }

            if (_hot == item)
            {
                _hot = null;
            }
        }

        OnItemsChanged();
    }

    void IColumnHost.OnColumnsChanged()
    {
        _layoutPending = true;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _layoutPending = true;
        Invalidate();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        OnItemsChanged();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        OnItemsChanged();
    }

    private int HeaderH => _view == ListViewMode.Details && Columns.Count > 0 ? S(32) : 0;
    private int BarW => S(12);
    private Rectangle Viewport => new(
        0,
        HeaderH,
        Math.Max(0, Width - (_vbar.Visible ? BarW : 0)),
        Math.Max(0, Height - HeaderH - (_hbar.Visible ? BarW : 0)));
    private int GroupH => S(36);

    private bool Matches(XListItem it) =>
        _filter.Length == 0 || it.Text.Contains(
            _filter,
            StringComparison.CurrentCultureIgnoreCase) || it.Description.Contains(_filter, StringComparison.CurrentCultureIgnoreCase)
        || it.SubItems.Any(s => s.Contains(_filter, StringComparison.CurrentCultureIgnoreCase));

    private Size CellSize()
    {
        int lineH = Font.Height;
        return _view switch
        {
            ListViewMode.LargeIcons => new Size(Math.Max(S(_iconSize) + S(36), S(96)), S(_iconSize) + S(16) + lineH * 2 + S(8)),
            ListViewMode.Tiles => new Size(S(_tileWidth), Math.Max(S(_iconSize * 3 / 4) + S(16), lineH * 3 + S(14))),
            _ => new Size(0, S(_rowHeight)),
        };
    }

    private void EnsureLayout()
    {
        if (!_layoutPending)
        {
            return;
        }

        _layoutPending = false;
        _cells.Clear();

        IEnumerable<XListItem> items = Items.Where(Matches);
        if (_customSort != null)
        {
            var l = items.ToList();
            l.Sort(_customSort);
            items = l;
        }
        else if (_sortColumn != null)
        {
            var col = _sortColumn;
            var l = items.Select((it, i) => (it, i, v: GetValue(it, col))).ToList();
            l.Sort((a, b) =>
            {
                int c = ColumnHeaderStrip.Compare(a.v, b.v);
                if (col.SortOrder == SortOrder.Descending)
                {
                    c = -c;
                }

                return c != 0 ? c : a.i.CompareTo(b.i);
            });
            items = l.Select(x => x.it);
        }

        var groups = _showGroups
            ? items.GroupBy(i => i.Group, StringComparer.CurrentCultureIgnoreCase).Select(g => (Name: g.Key, Items: g.ToList())).ToList()
            : [("", items.ToList())];
        _ordered = groups.SelectMany(g => g.Items).ToList();

        // two passes: try without the vertical bar, then with it
        for (int pass = 0; pass < 2; pass++)
        {
            _cells.Clear();
            int width = Width - (pass == 1 ? BarW : 0);
            bool details = _view == ListViewMode.Details && Columns.Count > 0;
            _contentW = details ? _header.TotalWidth : width;
            int hbar = details && _contentW > width ? BarW : 0;
            var size = CellSize();
            int pad = S(8);
            int y = pad;
            int cols = _view is ListViewMode.LargeIcons or ListViewMode.Tiles
                ? Math.Max(1, (width - pad * 2 + S(6)) / (size.Width + S(6)))
                : 1;
            foreach (var (name, list) in groups)
            {
                if (_showGroups)
                {
                    _cells.Add(new Cell(Kind.Group, null, name, new Rectangle(pad, y, Math.Max(width, _contentW) - pad * 2, GroupH)));
                    y += GroupH + S(4);
                    if (_collapsed.Contains(name))
                    {
                        continue;
                    }
                }

                if (cols == 1)
                {
                    int w = (details ? Math.Max(_contentW, width) : width) - pad * 2 + (details ? pad * 2 : 0);
                    foreach (var it in list)
                    {
                        _cells.Add(new Cell(Kind.Item, it, name, new Rectangle(details ? 0 : pad, y, w, size.Height)));
                        y += size.Height;
                    }
                }
                else
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        int c = i % cols;
                        if (i > 0 && c == 0)
                        {
                            y += size.Height + S(6);
                        }

                        _cells.Add(new Cell(
                            Kind.Item,
                            list[i],
                            name,
                            new Rectangle(pad + c * (size.Width + S(6)), y, size.Width, size.Height)));
                    }

                    if (list.Count > 0)
                    {
                        y += size.Height + S(6);
                    }
                }

                y += S(6);
            }

            _contentH = y + pad;
            int viewH = Height - HeaderH - hbar;
            if (pass == 0 && _contentH <= viewH)
            {
                _vbar.Visible = false;
                break;
            }

            _vbar.Visible = true;
        }

        UpdateScrollBars();
    }

    private void UpdateScrollBars()
    {
        bool details = _view == ListViewMode.Details && Columns.Count > 0;
        int vw = Width - (_vbar.Visible ? BarW : 0);
        _hbar.Visible = details && _contentW > vw;
        int vh = Height - HeaderH - (_hbar.Visible ? BarW : 0);
        _vbar.SetBounds(Width - BarW, HeaderH, BarW, Math.Max(0, vh));
        _hbar.SetBounds(0, Height - BarW, Math.Max(0, vw), BarW);
        _vbar.Maximum = Math.Max(0, _contentH);
        _vbar.LargeChange = Math.Max(1, vh);
        _vbar.SmallChange = S(_rowHeight);
        _scrollY = _vbar.Visible ? Math.Clamp(_scrollY, 0, Math.Max(0, _contentH - vh)) : 0;
        _vbar.Value = _scrollY;
        _hbar.Maximum = Math.Max(0, _contentW);
        _hbar.LargeChange = Math.Max(1, vw);
        _scrollX = _hbar.Visible ? Math.Clamp(_scrollX, 0, Math.Max(0, _contentW - vw)) : 0;
        _hbar.Value = _scrollX;
    }

    /// <summary>
    /// Bounds of an element in client coordinates.
    /// </summary>
    private Rectangle ToClient(Rectangle r) => new(
        r.X - (_view == ListViewMode.Details ? _scrollX : 0),
        r.Y - _scrollY + HeaderH,
        r.Width,
        r.Height);

    public Rectangle GetItemBounds(XListItem item)
    {
        EnsureLayout();
        var c = _cells.FirstOrDefault(c => c.Item == item);
        return c.Item == null ? Rectangle.Empty : ToClient(c.Bounds);
    }

    public void EnsureVisible(XListItem item)
    {
        EnsureLayout();
        var c = _cells.FirstOrDefault(c => c.Item == item);
        if (c.Item == null)
        {
            return;
        }

        int vh = Viewport.Height;
        if (c.Bounds.Top - S(4) < _scrollY)
        {
            _scrollY = Math.Max(0, c.Bounds.Top - S(4));
        }
        else if (c.Bounds.Bottom + S(4) > _scrollY + vh)
        {
            _scrollY = c.Bounds.Bottom + S(4) - vh;
        }

        UpdateScrollBars();
        Invalidate();
    }

    /// <summary>
    /// Collapses or expands a group (ShowGroups).
    /// </summary>
    public void SetGroupCollapsed(string group, bool collapsed)
    {
        if (collapsed)
        {
            _collapsed.Add(group);
        }
        else
        {
            _collapsed.Remove(group);
        }

        OnItemsChanged();
    }

    public bool IsGroupCollapsed(string group) => _collapsed.Contains(group);

    private int FirstVisibleCell()
    {
        // cells are in y order: binary search the first whose bottom is below the scroll offset
        int lo = 0;
        int hi = _cells.Count - 1;
        int ans = _cells.Count;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (_cells[mid].Bounds.Bottom >= _scrollY)
            {
                ans = mid;
                hi = mid - 1;
            }
            else
            {
                lo = mid + 1;
            }
        }

        // back up to the start of that grid row
        while (ans > 0 && ans < _cells.Count && _cells[ans - 1].Bounds.Bottom >= _scrollY)
        {
            ans--;
        }

        return ans;
    }

    private void FitColumn(XListColumn c)
    {
        using var g = CreateGraphics();
        int w = TextRenderer.MeasureText(g, c.Text, Font).Width + S(40);
        bool first = Columns.Where(x => x.Visible).FirstOrDefault() == c;
        foreach (var it in _ordered.Take(2000))
        {
            w = Math.Max(
                w,
                TextRenderer.MeasureText(g, c.Format(GetValue(it, c)), Font).Width + S(24) + (first
                    ? S(28) + (_checkBoxes ? S(24) : 0)
                    : 0));
        }

        c.Width = (int)Math.Ceiling(w * 96f / DeviceDpi);
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        EnsureLayout();
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(BackColor.A == 255 ? BackColor : t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        var vp = Viewport;
        bool focused = Focused || ContainsFocus;
        bool details = _view == ListViewMode.Details && Columns.Count > 0;
        if (details)
        {
            _header.Layout(-_scrollX, 0, HeaderH, vp.Width);
        }

        var state = g.Save();
        g.SetClip(vp);
        using var bold = new Font(Font, FontStyle.Bold);
        for (int i = FirstVisibleCell(); i < _cells.Count; i++)
        {
            var cell = _cells[i];
            var r = ToClient(cell.Bounds);
            if (r.Top > vp.Bottom)
            {
                break;
            }

            if (cell.Kind == Kind.Group)
            {
                PaintGroup(g, t, cell.Group, r, bold);
                continue;
            }

            var it = cell.Item!;
            bool sel = _selected.Contains(it) && !(_hideSelection && !focused);
            bool hot = it == _hot;
            var bg = Rectangle.Inflate(r, details ? -S(4) : 0, details ? -S(1) : 0);
            if (sel)
            {
                Painter.FillShape(g, focused ? ColorUtil.WithAlpha(t.Accent, 60) : ColorUtil.WithAlpha(t.Text, 26), bg, S(5f), CornerShape);
            }
            else if (hot)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 15), bg, S(5f), CornerShape);
            }

            if (sel && it == _focused && focused && _view is ListViewMode.Details or ListViewMode.List)
            {
                Painter.FillShape(
                    g,
                    t.Accent,
                    new RectangleF(bg.Left, r.Top + r.Height * 0.28f, S(3f), r.Height * 0.44f),
                    S(1.5f),
                    CornerShape);
            }
            else if (sel && focused && _view is ListViewMode.LargeIcons or ListViewMode.Tiles)
            {
                Painter.DrawShape(
                    g,
                    ColorUtil.WithAlpha(t.Accent, 160),
                    S(1f),
                    new RectangleF(bg.X + 0.5f, bg.Y + 0.5f, bg.Width - 1, bg.Height - 1),
                    S(5f),
                    CornerShape);
            }

            var fore = !it.Enabled ? t.TextDisabled : it.ForeColor.Or(t.Text);
            switch (_view)
            {
                case ListViewMode.LargeIcons:
                    PaintLarge(g, t, it, r, fore);
                    break;
                case ListViewMode.Tiles:
                    PaintTile(g, t, it, r, fore);
                    break;
                default:
                    PaintRow(g, t, it, r, fore, details);
                    break;
            }
        }

        PaintDropFeedback(g, t);
        g.Restore(state);
        if (details)
        {
            _header.Paint(g, t, Font, new Rectangle(0, 0, vp.Width, HeaderH));
        }

        if (_cells.Count == 0 && _emptyText.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                _filter.Length > 0
                    ? "No matching items"
                    : DesignMode && Items.Count == 0 ? "XListView: set ItemsText in the smart tag" : _emptyText,
                Font,
                vp,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private void PaintGroup(Graphics g, XTheme t, string name, Rectangle r, Font bold)
    {
        bool collapsed = _collapsed.Contains(name);
        bool hot = _hotGroup == name;
        if (hot)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 12), r, S(4f), CornerShape);
        }

        Painter.Chevron(
            g,
            t.TextMuted,
            new RectangleF(r.Left + S(4), r.Top, S(16f), r.Height),
            S(7f),
            collapsed ? ArrowDirection.Right : ArrowDirection.Down,
            S(1.4f));
        var title = name.Length == 0 ? "Other" : name;
        int count = _ordered.Count(i => string.Equals(i.Group, name, StringComparison.CurrentCultureIgnoreCase));
        var tr = Rectangle.FromLTRB(r.Left + S(26), r.Top, r.Right, r.Bottom);
        TextRenderer.DrawText(
            g,
            title,
            bold,
            tr,
            t.Accent,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        int tw = TextRenderer.MeasureText(g, title, bold, Size.Empty, TextFormatFlags.NoPadding).Width;
        TextRenderer.DrawText(
            g,
            $"({count})",
            Font,
            Rectangle.FromLTRB(tr.Left + tw + S(6), r.Top, r.Right, r.Bottom),
            t.TextMuted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        int cw = TextRenderer.MeasureText(g, $"({count})", Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        using var p = new Pen(ColorUtil.WithAlpha(t.Text, 30));
        int lx = tr.Left + tw + cw + S(16);
        if (lx < r.Right - S(8))
        {
            g.DrawLine(p, lx, r.Top + r.Height / 2, r.Right - S(8), r.Top + r.Height / 2);
        }
    }

    private void PaintCheck(Graphics g, XTheme t, Rectangle r, bool on, bool enabled)
    {
        if (on)
        {
            Painter.FillShape(g, enabled ? t.Accent : t.TextDisabled, r, S(3f), CornerShape);
            using var pen = new Pen(t.AccentText, S(1.7f))
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round
            };
            g.DrawLines(
                pen,
                [
                    new PointF(r.Left + r.Width * 0.24f, r.Top + r.Height * 0.52f),
                    new PointF(r.Left + r.Width * 0.43f, r.Top + r.Height * 0.7f),
                    new PointF(r.Left + r.Width * 0.76f, r.Top + r.Height * 0.32f)]);
        }
        else
        {
            Painter.FillShape(g, t.InputBack, r, S(3f), CornerShape);
            Painter.DrawShape(
                g,
                t.InputBorder,
                S(1f),
                new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1),
                S(3f),
                CornerShape);
        }
    }

    private Rectangle CheckRect(Rectangle r) => _view switch
    {
        ListViewMode.LargeIcons or ListViewMode.Tiles => new Rectangle(r.Left + S(6), r.Top + S(6), S(16), S(16)),
        _ => new Rectangle(r.Left + S(10), r.Top + (r.Height - S(16)) / 2, S(16), S(16)),
    };

    private void PaintLarge(Graphics g, XTheme t, XListItem it, Rectangle r, Color fore)
    {
        int icon = S(_iconSize);
        var ir = new Rectangle(r.Left + (r.Width - icon) / 2, r.Top + S(10), icon, icon);
        GlyphPainter.DrawIcon(g, it.Image, it.Glyph, ir, it.Enabled ? t.Accent : t.TextDisabled, icon * 0.8f, it.Enabled);
        var tr = new Rectangle(r.Left + S(4), ir.Bottom + S(6), r.Width - S(8), r.Bottom - ir.Bottom - S(8));
        TextRenderer.DrawText(
            g,
            it.Text,
            Font,
            tr,
            fore,
            TextFormatFlags.HorizontalCenter
                | TextFormatFlags.Top
                | TextFormatFlags.WordBreak
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix);
        if (_checkBoxes && (it.Checked || it == _hot || _selected.Contains(it)))
        {
            PaintCheck(g, t, CheckRect(r), it.Checked, it.Enabled);
        }
    }

    private void PaintTile(Graphics g, XTheme t, XListItem it, Rectangle r, Color fore)
    {
        int icon = S(_iconSize * 3 / 4);
        int left = r.Left + S(10) + (_checkBoxes ? S(22) : 0);
        var ir = new Rectangle(left, r.Top + (r.Height - icon) / 2, icon, icon);
        GlyphPainter.DrawIcon(g, it.Image, it.Glyph, ir, it.Enabled ? t.Accent : t.TextDisabled, icon * 0.8f, it.Enabled);
        int tx = ir.Right + S(12);
        int lineH = Font.Height;
        var lines = new List<(string Text, Color Color)> { (it.Text, fore) };
        if (it.Description.Length > 0)
        {
            lines.Add((it.Description, t.TextMuted));
        }

        foreach (var s in it.SubItems
            .Where(s => s.Length > 0 && !it.Description.Contains(s, StringComparison.CurrentCultureIgnoreCase))
            .Take(Math.Max(0, 3 - lines.Count)))
        {
            lines.Add((s, t.TextMuted));
        }

        int y = r.Top + (r.Height - lines.Count * lineH) / 2;
        foreach (var (text, color) in lines)
        {
            TextRenderer.DrawText(
                g,
                text,
                Font,
                new Rectangle(tx, y, r.Right - tx - S(8), lineH),
                color,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            y += lineH;
        }

        if (_checkBoxes)
        {
            PaintCheck(g, t, new Rectangle(r.Left + S(8), r.Top + (r.Height - S(16)) / 2, S(16), S(16)), it.Checked, it.Enabled);
        }
    }

    private void PaintRow(Graphics g, XTheme t, XListItem it, Rectangle r, Color fore, bool details)
    {
        int x = r.Left + S(10);
        if (_checkBoxes)
        {
            PaintCheck(g, t, CheckRect(r), it.Checked, it.Enabled);
            x += S(24);
        }

        bool hasIcon = it.Image != null || it.Glyph.Length > 0;
        if (!details)
        {
            if (hasIcon)
            {
                GlyphPainter.DrawIcon(
                    g,
                    it.Image,
                    it.Glyph,
                    new Rectangle(x, r.Top, S(20), r.Height),
                    it.Enabled ? t.TextMuted : t.TextDisabled,
                    S(16f),
                    it.Enabled);
                x += S(28);
            }

            TextRenderer.DrawText(
                g,
                it.Text,
                Font,
                Rectangle.FromLTRB(x, r.Top, r.Right - S(8), r.Bottom),
                fore,
                TextFormatFlags.VerticalCenter
                    | TextFormatFlags.Left
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.SingleLine);
            return;
        }

        bool first = true;
        foreach (var (col, hr) in _header.Rects)
        {
            var cr = new Rectangle(hr.Left, r.Top, hr.Width, r.Height);
            int left = cr.Left + S(10);
            if (first)
            {
                left = Math.Max(left, x);
                if (hasIcon)
                {
                    GlyphPainter.DrawIcon(
                        g,
                        it.Image,
                        it.Glyph,
                        new Rectangle(left, r.Top, S(20), r.Height),
                        it.Enabled ? t.TextMuted : t.TextDisabled,
                        S(16f),
                        it.Enabled);
                    left += S(28);
                }
            }

            var text = col.Format(GetValue(it, col));
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | col.Alignment switch
            {
                HorizontalAlignment.Right => TextFormatFlags.Right,
                HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
                _ => TextFormatFlags.Left,
            };
            TextRenderer.DrawText(
                g,
                text,
                Font,
                Rectangle.FromLTRB(left, r.Top, cr.Right - S(10), r.Bottom),
                first ? fore : (it.Enabled ? ColorUtil.Blend(fore, t.TextMuted, 0.35f) : t.TextDisabled),
                flags);
            first = false;
        }
    }

    #endregion

    #region Mouse

    private Cell? HitCell(Point p)
    {
        if (p.Y < HeaderH || !Viewport.Contains(p))
        {
            return null;
        }

        EnsureLayout();
        int cy = p.Y - HeaderH + _scrollY;
        int cx = p.X + (_view == ListViewMode.Details ? _scrollX : 0);
        for (int i = FirstVisibleCell(); i < _cells.Count; i++)
        {
            var c = _cells[i];
            if (c.Bounds.Top > cy)
            {
                break;
            }

            if (c.Bounds.Contains(cx, cy))
            {
                return c;
            }
        }

        return null;
    }

    private Rectangle HeaderArea => new(0, 0, Viewport.Width, HeaderH);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragArmed != null && e.Button == MouseButtons.Left &&
            (Math.Abs(e.X - _dragStart.X) > SystemInformation.DragSize.Width
                || Math.Abs(e.Y - _dragStart.Y) > SystemInformation.DragSize.Height))
        {
            _dragArmed = null;
            _renameArmed = false;
            _deferredSelect = null;
            StartItemDrag();
            return;
        }

        if (HeaderH > 0 && _header.MouseMove(e, HeaderArea))
        {
            if (_hot != null)
            {
                _hot = null;
                Invalidate();
            }

            return;
        }

        Cursor = Cursors.Default;
        var c = HitCell(e.Location);
        var hot = c is { Kind: Kind.Item } ? c.Value.Item : null;
        var hotGroup = c is { Kind: Kind.Group } ? c.Value.Group : null;
        if (hot != _hot || hotGroup != _hotGroup)
        {
            _hot = hot;
            _hotGroup = hotGroup;
            Invalidate();
            var tip = hot == null
                ? null
                : hot.ToolTipText.Length > 0
                    ? hot.ToolTipText
                    : _view == ListViewMode.LargeIcons && hot.Description.Length > 0 ? hot.Description : null;
            if (tip != null)
            {
                (_tip ??= new XToolTip()).ShowAt(tip, this, new Point(e.X + S(14), e.Y + S(18)), 3000);
            }
            else
            {
                _tip?.Hide(this);
            }
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _header.MouseLeave();
        _hot = null;
        _hotGroup = null;
        _tip?.Hide(this);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        // a double-click that lands just after a slow-click rename began means "open", not "rename"
        if (_editor != null && e.Clicks >= 2 && Environment.TickCount64 - _editStartedAt <= SystemInformation.DoubleClickTime)
        {
            var ei = _editItem;
            CancelEdit();
            if (ei != null)
            {
                ItemActivate?.Invoke(this, new ListItemEventArgs(ei));
                return;
            }
        }

        CommitEdit();
        Focus();
        _renameArmed = false;
        _dragArmed = null;
        _deferredSelect = null;
        if (HeaderH > 0 && _header.MouseDown(e, HeaderArea))
        {
            return;
        }

        var c = HitCell(e.Location);
        if (c is { Kind: Kind.Group } gc)
        {
            if (e.Button == MouseButtons.Left)
            {
                SetGroupCollapsed(gc.Group, !_collapsed.Contains(gc.Group));
            }

            return;
        }

        if (c is not { Kind: Kind.Item } ic)
        {
            if (e.Button == MouseButtons.Left && !ModifierKeys.HasFlag(Keys.Control))
            {
                _selected.Clear();
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }

            return;
        }

        var it = ic.Item!;
        if (!it.Enabled)
        {
            return;
        }

        if (e.Button == MouseButtons.Right)
        {
            if (!_selected.Contains(it))
            {
                Select(it, false, false);
            }

            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_checkBoxes
            && CheckRect(ToClient(ic.Bounds)) is var cr
            && (Rectangle.Inflate(cr, S(3), S(3)).Contains(e.Location)
                || _view == ListViewMode.Tiles && e.X < ToClient(ic.Bounds).Left + S(30)))
        {
            it.Checked = !it.Checked;
            return;
        }

        bool shift = ModifierKeys.HasFlag(Keys.Shift);
        bool ctrl = ModifierKeys.HasFlag(Keys.Control);
        bool wasSole = _selected.Count == 1 && _selected.Contains(it) && _focused == it;
        // pressing on part of a multi-selection keeps it (so all of it can be dragged); a plain click selects on release
        if (_allowDrag && !shift && !ctrl && _selected.Count > 1 && _selected.Contains(it))
        {
            _deferredSelect = it;
        }
        else
        {
            Select(it, shift, ctrl);
        }

        if (e.Clicks >= 2)
        {
            ItemActivate?.Invoke(this, new ListItemEventArgs(it));
            return;
        }

        if (_allowDrag)
        {
            _dragArmed = it;
            _dragStart = e.Location;
        }

        if (_labelEdit && wasSole && !shift && !ctrl && TextBoundsOf(it).Contains(e.Location))
        {
            _renameArmed = true;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (HeaderH > 0)
        {
            _header.MouseUp(e, HeaderArea);
        }

        _dragArmed = null;
        if (_deferredSelect is { } ds)
        {
            _deferredSelect = null;
            Select(ds, false, false);
        }

        if (_renameArmed)
        {
            _renameArmed = false;
            if (_focused != null && TextBoundsOf(_focused).Contains(e.Location))
            {
                BeginEdit(_focused);
            }
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (ModifierKeys.HasFlag(Keys.Control) && _view is ListViewMode.LargeIcons)
        {
            IconSize += Math.Sign(e.Delta) * 16;
            return;
        }

        if (ModifierKeys.HasFlag(Keys.Shift) && _hbar.Visible)
        {
            _scrollX -= Math.Sign(e.Delta) * S(60);
        }
        else
        {
            _scrollY -= Math.Sign(e.Delta) * Math.Max(S(_rowHeight), CellSize().Height / 2) * Math.Max(
                1,
                SystemInformation.MouseWheelScrollLines / 2);
        }

        UpdateScrollBars();
        PositionEditor();
        Invalidate();
    }

    #endregion

    #region Selection & keyboard

    private void Select(XListItem it, bool extend, bool toggle)
    {
        EnsureLayout();
        if (extend && _multi && _anchor != null)
        {
            int a = _ordered.IndexOf(_anchor);
            int b = _ordered.IndexOf(it);
            if (!toggle)
            {
                _selected.Clear();
            }

            if (a >= 0 && b >= 0)
            {
                for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++)
                {
                    _selected.Add(_ordered[i]);
                }
            }
        }
        else if (toggle && _multi)
        {
            if (!_selected.Remove(it))
            {
                _selected.Add(it);
            }

            _anchor = it;
        }
        else
        {
            _selected.Clear();
            _selected.Add(it);
            _anchor = it;
        }

        _focused = it;
        EnsureVisible(it);
        Invalidate();
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SelectAll()
    {
        if (!_multi)
        {
            return;
        }

        _selected.Clear();
        foreach (var i in DisplayedItems)
        {
            _selected.Add(i);
        }

        Invalidate();
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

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
            || base.IsInputKey(keyData);

    /// <summary>
    /// The nearest item in a direction (geometric, so it works for grids, rows and groups).
    /// </summary>
    private XListItem? Neighbor(XListItem from, int dx, int dy)
    {
        var src = _cells.FirstOrDefault(c => c.Item == from).Bounds;
        if (src.IsEmpty)
        {
            return null;
        }

        var center = new Point(src.Left + src.Width / 2, src.Top + src.Height / 2);
        XListItem? best = null;
        long bestScore = long.MaxValue;
        foreach (var c in _cells)
        {
            if (c.Kind != Kind.Item || c.Item == from)
            {
                continue;
            }

            var cc = new Point(c.Bounds.Left + c.Bounds.Width / 2, c.Bounds.Top + c.Bounds.Height / 2);
            int ddx = cc.X - center.X;
            int ddy = cc.Y - center.Y;
            if (dx != 0 && (Math.Sign(ddx) != dx || Math.Abs(ddy) > src.Height / 2))
            {
                continue;
            }

            if (dy != 0 && Math.Sign(ddy) != dy)
            {
                continue;
            }

            long score = dx != 0 ? Math.Abs(ddx) : (long)Math.Abs(ddy) * 4 + Math.Abs(ddx);
            if (score < bestScore)
            {
                bestScore = score;
                best = c.Item;
            }
        }

        return best;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        EnsureLayout();
        if (_ordered.Count == 0)
        {
            return;
        }

        var visibleItems = _cells.Where(c => c.Kind == Kind.Item).Select(c => c.Item!).ToList();
        if (visibleItems.Count == 0)
        {
            return;
        }

        var cur = _focused != null && visibleItems.Contains(_focused) ? _focused : null;
        void Go(XListItem? it)
        {
            if (it != null)
            {
                Select(it, e.Shift, false);
            }
        }

        bool grid = _view is ListViewMode.LargeIcons or ListViewMode.Tiles;
        switch (e.KeyCode)
        {
            case Keys.Up:
                Go(cur == null ? visibleItems[0] : Neighbor(cur, 0, -1));
                break;
            case Keys.Down:
                Go(cur == null ? visibleItems[0] : Neighbor(cur, 0, 1));
                break;
            case Keys.Left when grid:
                Go(cur == null ? visibleItems[0] : Neighbor(cur, -1, 0));
                break;
            case Keys.Right when grid:
                Go(cur == null ? visibleItems[0] : Neighbor(cur, 1, 0));
                break;
            case Keys.Left or Keys.Right when _hbar.Visible:
                _scrollX += (e.KeyCode == Keys.Left ? -1 : 1) * S(40);
                UpdateScrollBars();
                Invalidate();
                break;
            case Keys.Home:
                Go(visibleItems[0]);
                break;
            case Keys.End:
                Go(visibleItems[^1]);
                break;
            case Keys.PageDown or Keys.PageUp:
                if (cur == null)
                {
                    Go(visibleItems[0]);
                    break;
                }

                var r = _cells.First(c => c.Item == cur).Bounds;
                int targetY = r.Top + (e.KeyCode == Keys.PageDown ? 1 : -1) * Viewport.Height;
                var target = _cells.Where(c => c.Kind == Kind.Item).OrderBy(c => Math.Abs(c.Bounds.Top - targetY) * 4 + Math.Abs(c.Bounds.Left - r.Left)).First().Item;
                Go(target);
                break;
            case Keys.Space when _checkBoxes && cur != null:
                foreach (var s in _selected.Count > 0 ? _selected.ToList() : [cur])
                {
                    s.Checked = !cur.Checked;
                }

                break;
            case Keys.Enter when cur != null:
                ItemActivate?.Invoke(this, new ListItemEventArgs(cur));
                break;
            case Keys.A when e.Control:
                SelectAll();
                break;
            case Keys.F2 when cur != null && _labelEdit:
                BeginEdit(cur);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (char.IsControl(e.KeyChar) || e.KeyChar == ' ' || _ordered.Count == 0)
        {
            return;
        }

        long now = Environment.TickCount64;
        _typeAhead = now - _typeAheadAt > 900 ? e.KeyChar.ToString() : _typeAhead + e.KeyChar;
        _typeAheadAt = now;
        var items = _cells.Where(c => c.Kind == Kind.Item).Select(c => c.Item!).ToList();
        int start = _focused == null ? 0 : items.IndexOf(_focused) + (_typeAhead.Length == 1 ? 1 : 0);
        for (int k = 0; k < items.Count; k++)
        {
            var cand = items[(Math.Max(0, start) + k) % items.Count];
            if (cand.Text.StartsWith(_typeAhead, StringComparison.CurrentCultureIgnoreCase))
            {
                Select(cand, false, false);
                break;
            }
        }

        e.Handled = true;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tip?.Dispose();
        }

        base.Dispose(disposing);
    }
}
