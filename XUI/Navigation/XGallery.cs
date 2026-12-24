using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// Image gallery: a grid of picture (or glyph) tiles with captions, collapsible groups, hover zoom, None / Single /
/// Multiple / Check selection, filtering, keyboard navigation and smooth pixel scrolling. Columns fit the width
/// automatically (or set ColumnCount); spare width is shared between the columns so the grid stays centered.
/// Like the gallery in Office's ribbon drop-downs and the DevExpress/Telerik gallery controls, as a standalone control.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ItemClick)), DefaultProperty(nameof(ItemsText))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(ItemsText), nameof(SelectionMode), nameof(ItemSize), nameof(ShowCaptions), nameof(ShowDescriptions), nameof(ShowGroups), nameof(HoverZoom), nameof(ColumnCount), nameof(AllowReorder))]
[Docking(DockingBehavior.Ask)]
[Description("Grid of image tiles with captions, groups, hover zoom, selection or check boxes, and filtering.")]
public partial class XGallery : XControl
{
    private readonly List<Cell> _cells = [];
    private readonly List<XGalleryItem> _ordered = [];
    private readonly HashSet<XGalleryItem> _selected = [];
    private readonly HashSet<string> _collapsed = new(StringComparer.CurrentCultureIgnoreCase);
    private readonly XScrollBar _vbar = new() { Orientation = Orientation.Vertical };
    private readonly AnimatedValue _scrollAnim;
    private readonly AnimatedValue _hotAnim;
    private readonly AnimatedValue _coldAnim;
    private XGalleryItem? _focused;
    private XGalleryItem? _anchor;
    private XGalleryItem? _hot;
    private XGalleryItem? _cold;
    private XGalleryItem? _pressed;
    private string? _hotGroup;
    private GallerySelectionMode _mode = GallerySelectionMode.Single;
    private Size _itemSize = new(96, 72);
    private bool _captions = true;
    private bool _descriptions;
    private bool _groups = true;
    private bool _hoverZoom = true;
    private bool _layoutPending = true;
    private int _columnCount;
    private int _contentH;
    private int _scrollTarget;
    private int _cols = 1;
    private int _spacing = 8;
    private float _zoom = 1.08f;
    private string _filter = "";
    private string _itemsText = "";
    private string _emptyText = "No items";
    private XToolTip? _tip;
    private XGalleryItem? _tipItem;

    public XGallery()
    {
        Items = new XGalleryItemCollection(this);
        SetStyle(ControlStyles.Selectable, true);
        _scrollAnim = CreateAnimation();
        _hotAnim = CreateAnimation();
        _coldAnim = CreateAnimation();
        _vbar.Scroll += (_, _) =>
        {
            _scrollTarget = _vbar.Value;
            _scrollAnim.Snap(_vbar.Value);
            Invalidate();
        };
        _vbar.Cursor = Cursors.Default;
        Controls.Add(_vbar);
    }

    protected override Size DefaultSize => new(460, 320);

    #region Events

    public event EventHandler<GalleryItemEventArgs>? ItemClick;

    public event EventHandler<GalleryItemEventArgs>? ItemDoubleClick;
    public event EventHandler? SelectionChanged;
    public event EventHandler<GalleryItemEventArgs>? ItemChecked;

    /// <summary>
    /// The item under the mouse changed (null when the mouse leaves every item) — for live previews.
    /// </summary>
    public event EventHandler<GalleryHotItemEventArgs>? HotItemChanged;

    /// <summary>
    /// The item under the mouse, or null.
    /// </summary>
    [Browsable(false)]
    public XGalleryItem? HotItem => _hot;

    #endregion

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XGalleryItemCollection Items { get; }

    [Category("Behavior"), DefaultValue(GallerySelectionMode.Single), Description("None, Single, Multiple (Ctrl/Shift) or Check (check boxes on the tiles).")]
    public GallerySelectionMode SelectionMode
    {
        get => _mode;
        set
        {
            _mode = value;
            if (value is GallerySelectionMode.None or GallerySelectionMode.Check && _selected.Count > 0)
            {
                _selected.Clear();
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
            else if (value == GallerySelectionMode.Single && _selected.Count > 1)
            {
                var keep = _focused ?? _selected.First();
                _selected.Clear();
                _selected.Add(keep);
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }

            Invalidate();
        }
    }

    [Category("Layout"), Description("Size of each tile's image area (96-DPI pixels); captions are added below.")]
    public Size ItemSize
    {
        get => _itemSize;
        set
        {
            _itemSize = new Size(Math.Clamp(value.Width, 16, 1024), Math.Clamp(value.Height, 16, 1024));
            OnItemsChanged();
        }
    }

    private bool ShouldSerializeItemSize() => _itemSize != new Size(96, 72);
    private void ResetItemSize() => ItemSize = new Size(96, 72);

    [Category("Layout"), DefaultValue(0), Description("Columns; 0 fits as many as the width allows.")]
    public int ColumnCount
    {
        get => _columnCount;
        set
        {
            _columnCount = Math.Clamp(value, 0, 64);
            OnItemsChanged();
        }
    }

    [Category("Layout"), DefaultValue(8), Description("Gap between tiles (96-DPI pixels).")]
    public int ItemSpacing
    {
        get => _spacing;
        set
        {
            _spacing = Math.Clamp(value, 0, 64);
            OnItemsChanged();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowCaptions
    {
        get => _captions;
        set
        {
            _captions = value;
            OnItemsChanged();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("A second, muted line under each caption.")]
    public bool ShowDescriptions
    {
        get => _descriptions;
        set
        {
            _descriptions = value;
            OnItemsChanged();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Group headers (items' Group); click one to collapse it.")]
    public bool ShowGroups
    {
        get => _groups;
        set
        {
            _groups = value;
            OnItemsChanged();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Images grow slightly under the mouse.")]
    public bool HoverZoom
    {
        get => _hoverZoom;
        set
        {
            _hoverZoom = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(1.08f), Description("Scale of a hovered image (1.0 to 1.3).")]
    public float HoverZoomFactor
    {
        get => _zoom;
        set
        {
            _zoom = Math.Clamp(value, 1f, 1.3f);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(""), Description("Shows only items whose caption, description or group contains this.")]
    public string FilterText
    {
        get => _filter;
        set
        {
            _filter = value ?? "";
            _scrollTarget = 0;
            _scrollAnim.Snap(0);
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
    /// Designer-friendly items: one per line, "Caption|glyph|description|group".
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true)]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [Description("Items, one per line: Caption|glyph|description|group")]
    public string ItemsText
    {
        get => _itemsText;
        set
        {
            _itemsText = value ?? "";
            var list = new List<XGalleryItem>();
            foreach (var line in _itemsText.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0))
            {
                var p = line.Split('|');
                list.Add(new XGalleryItem(p[0].Trim(), p.Length > 1 ? p[1].Trim() : "")
                {
                    Description = p.Length > 2 ? p[2].Trim() : "",
                    Group = p.Length > 3 ? p[3].Trim() : ""
                });
            }

            Items.Clear();
            Items.AddRange(list);
        }
    }

    [Browsable(false)]
    public IReadOnlyCollection<XGalleryItem> SelectedItems => _ordered.Where(_selected.Contains).ToList();

    [Browsable(false)]
    public IEnumerable<XGalleryItem> CheckedItems => Items.Where(i => i.Checked);

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XGalleryItem? SelectedItem
    {
        get => _focused != null && _selected.Contains(_focused) ? _focused : _selected.FirstOrDefault();
        set
        {
            if (value == null)
            {
                ClearSelection();
            }
            else
            {
                Select(value, false, false);
            }
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XGalleryItem? FocusedItem
    {
        get => _focused;
        set
        {
            _focused = value;
            if (value != null)
            {
                EnsureVisible(value);
            }

            Invalidate();
        }
    }

    /// <summary>
    /// Visible items in display order (filtered and grouped; collapsed groups included).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<XGalleryItem> DisplayedItems
    {
        get
        {
            EnsureLayout();
            return _ordered;
        }
    }

    /// <summary>
    /// Number of columns in the current layout.
    /// </summary>
    [Browsable(false)]
    public int ColumnsShown
    {
        get
        {
            EnsureLayout();
            return _cols;
        }
    }

    #endregion

    #region Structure / layout

    internal void OnItemsChanged()
    {
        _layoutPending = true;
        Invalidate();
    }

    internal void OnItemChanged(bool layout)
    {
        if (layout)
        {
            _layoutPending = true;
        }

        Invalidate();
    }

    internal void OnItemCheckedChanged(XGalleryItem item) => ItemChecked?.Invoke(this, new GalleryItemEventArgs(item));

    internal void OnItemRemoved(XGalleryItem? item, bool keepSelection = false)
    {
        bool changed = false;
        if (item == null && !keepSelection)
        {
            changed = _selected.Count > 0;
            _selected.Clear();
            _focused = _anchor = _hot = _cold = _pressed = null;
        }
        else if (item != null)
        {
            changed = _selected.Remove(item);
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

            if (_cold == item)
            {
                _cold = null;
            }
        }

        _selected.RemoveWhere(i => i.Owner != this);
        OnItemsChanged();
        if (changed)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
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

    private int BarW => S(12);
    private int GroupH => S(34);
    private int Pad => S(8);
    private int Scroll => (int)Math.Round(_scrollAnim.Value);

    private bool Matches(XGalleryItem it) =>
        it.Visible && (_filter.Length == 0 || it.Caption.Contains(_filter, StringComparison.CurrentCultureIgnoreCase)
        || it.Description.Contains(
            _filter,
            StringComparison.CurrentCultureIgnoreCase) || it.Group.Contains(_filter, StringComparison.CurrentCultureIgnoreCase));

    private Size CellSize()
    {
        int textH = (_captions ? Font.Height : 0) + (_captions && _descriptions ? Font.Height : 0);
        return new Size(S(_itemSize.Width) + S(12), S(_itemSize.Height) + S(12) + (textH > 0 ? textH + S(6) : 0));
    }

    private void EnsureLayout()
    {
        if (!_layoutPending)
        {
            return;
        }

        _layoutPending = false;
        var items = Items.Where(Matches).ToList();
        bool groups = _groups && items.Any(i => i.Group.Length > 0);
        var grouped = groups
            ? items.GroupBy(i => i.Group, StringComparer.CurrentCultureIgnoreCase).Select(g => (Name: g.Key, Items: g.ToList())).ToList()
            : [("", items)];
        _ordered.Clear();
        _ordered.AddRange(grouped.SelectMany(g => g.Items));

        var size = CellSize();
        int gap = S(_spacing);
        int pad = Pad;
        for (int pass = 0; pass < 2; pass++)
        {
            _cells.Clear();
            int width = Width - (pass == 1 ? BarW : 0);
            int avail = Math.Max(0, width - pad * 2);
            int cols = _columnCount > 0 ? _columnCount : Math.Max(1, (avail + gap) / (size.Width + gap));
            // share spare width between the columns (tiles grow up to 25%, the rest becomes margin)
            int cw = size.Width;
            if (_columnCount > 0)
            {
                cw = Math.Max(S(24), (avail - gap * (cols - 1)) / cols);
            }
            else if (cols > 1)
            {
                cw = Math.Min(size.Width * 5 / 4, (avail - gap * (cols - 1)) / cols);
            }

            int used = cols * cw + (cols - 1) * gap;
            int left = pad + Math.Max(0, (avail - used) / 2);
            int y = pad;
            foreach (var (name, list) in grouped)
            {
                if (groups)
                {
                    _cells.Add(new Cell(null, name, new Rectangle(pad, y, width - pad * 2, GroupH)));
                    y += GroupH + S(4);
                    if (_collapsed.Contains(name))
                    {
                        continue;
                    }
                }

                for (int i = 0; i < list.Count; i++)
                {
                    int c = i % cols;
                    if (i > 0 && c == 0)
                    {
                        y += size.Height + gap;
                    }

                    _cells.Add(new Cell(list[i], name, new Rectangle(left + c * (cw + gap), y, cw, size.Height)));
                }

                if (list.Count > 0)
                {
                    y += size.Height + gap;
                }

                y += S(4);
            }

            _cols = cols;
            _contentH = y + pad;
            if (pass == 0 && (_contentH <= Height || HideScrollBar))
            {
                _vbar.Visible = false;
                break;
            }

            _vbar.Visible = true;
        }

        UpdateScrollBar();
    }

    private int MaxScroll => Math.Max(0, _contentH - Height);

    /// <summary>
    /// No scroll bar (the host scrolls with its own buttons: the drop-down gallery's in-place row).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool HideScrollBar { get; set; }

    /// <summary>
    /// Current scroll offset (pixels) and the height of one row of tiles.
    /// </summary>
    [Browsable(false)]
    public int ScrollOffset => _scrollTarget;

    internal int RowStep
    {
        get
        {
            EnsureLayout();
            return CellSize().Height + S(_spacing);
        }
    }

    internal int ContentHeight
    {
        get
        {
            EnsureLayout();
            return _contentH;
        }
    }

    private void UpdateScrollBar()
    {
        _vbar.SetBounds(Width - BarW, 0, BarW, Height);
        _vbar.Maximum = Math.Max(0, _contentH);
        _vbar.LargeChange = Math.Max(1, Height);
        _vbar.SmallChange = Math.Max(1, CellSize().Height / 3);
        _scrollTarget = _vbar.Visible || HideScrollBar ? Math.Clamp(_scrollTarget, 0, MaxScroll) : 0;
        if (_scrollAnim.Target > MaxScroll || !_vbar.Visible && !HideScrollBar)
        {
            _scrollAnim.Snap(_scrollTarget);
        }

        _vbar.Value = _scrollTarget;
    }

    /// <summary>
    /// Scrolls the content to a vertical offset (pixels).
    /// </summary>
    public void ScrollTo(int y, bool animate = true)
    {
        EnsureLayout();
        _scrollTarget = Math.Clamp(y, 0, MaxScroll);
        _vbar.Value = _scrollTarget;
        if (animate && AnimationDuration > 0)
        {
            _scrollAnim.AnimateTo(_scrollTarget, 180);
        }
        else
        {
            _scrollAnim.Snap(_scrollTarget);
        }

        Invalidate();
    }

    private Rectangle ToClient(Rectangle r) => new(r.X, r.Y - Scroll, r.Width, r.Height);

    public Rectangle GetItemBounds(XGalleryItem item)
    {
        EnsureLayout();
        var c = _cells.FirstOrDefault(c => c.Item == item);
        return c.Item == null ? Rectangle.Empty : ToClient(c.Bounds);
    }

    public void EnsureVisible(XGalleryItem item)
    {
        EnsureLayout();
        var c = _cells.FirstOrDefault(c => c.Item == item);
        if (c.Item == null)
        {
            return;
        }

        if (c.Bounds.Top - Pad < _scrollTarget)
        {
            ScrollTo(c.Bounds.Top - Pad);
        }
        else if (c.Bounds.Bottom + Pad > _scrollTarget + Height)
        {
            ScrollTo(c.Bounds.Bottom + Pad - Height);
        }
    }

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

    /// <summary>
    /// The item under a client point, or null.
    /// </summary>
    public XGalleryItem? HitTest(Point p)
    {
        EnsureLayout();
        int y = p.Y + Scroll;
        foreach (var c in _cells)
        {
            if (c.Item != null && c.Bounds.Contains(p.X, y))
            {
                return c.Item;
            }
        }

        return null;
    }

    private string? GroupAt(Point p)
    {
        int y = p.Y + Scroll;
        foreach (var c in _cells)
        {
            if (c.Item == null && c.Bounds.Contains(p.X, y))
            {
                return c.Group;
            }
        }

        return null;
    }

    #endregion

    #region Selection

    public void ClearSelection()
    {
        if (_selected.Count == 0)
        {
            return;
        }

        _selected.Clear();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Selects an item (Shift extends a range, Ctrl toggles, when SelectionMode is Multiple).
    /// </summary>
    public void Select(XGalleryItem item, bool extend, bool toggle)
    {
        _focused = item;
        if (_mode is GallerySelectionMode.None or GallerySelectionMode.Check)
        {
            EnsureVisible(item);
            Invalidate();
            return;
        }

        var before = _selected.ToList();
        bool multi = _mode == GallerySelectionMode.Multiple;
        if (multi && extend && _anchor != null)
        {
            int a = _ordered.IndexOf(_anchor);
            int b = _ordered.IndexOf(item);
            if (a >= 0 && b >= 0)
            {
                if (!toggle)
                {
                    _selected.Clear();
                }

                for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++)
                {
                    if (_ordered[i].Enabled)
                    {
                        _selected.Add(_ordered[i]);
                    }
                }
            }
        }
        else if (multi && toggle)
        {
            if (!_selected.Remove(item))
            {
                _selected.Add(item);
            }

            _anchor = item;
        }
        else
        {
            _selected.Clear();
            _selected.Add(item);
            _anchor = item;
        }

        EnsureVisible(item);
        Invalidate();
        if (before.Count != _selected.Count || before.Any(i => !_selected.Contains(i)))
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SelectAll()
    {
        if (_mode == GallerySelectionMode.Check)
        {
            foreach (var i in _ordered.Where(i => i.Enabled))
            {
                i.Checked = true;
            }

            return;
        }

        if (_mode != GallerySelectionMode.Multiple)
        {
            return;
        }

        EnsureLayout();
        _selected.Clear();
        foreach (var i in _ordered.Where(i => i.Enabled))
        {
            _selected.Add(i);
        }

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion

    #region Mouse / keyboard

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (ReorderMouseMove(e))
        {
            return;
        }

        var hit = HitTest(e.Location);
        var grp = hit == null ? GroupAt(e.Location) : null;
        if (hit != _hot)
        {
            if (_hot != null)
            {
                _cold = _hot;
                _coldAnim.Snap(_hotAnim.Value);
                _coldAnim.AnimateTo(0, AnimationDuration);
            }

            _hot = hit;
            if (hit == _cold)
            {
                _hotAnim.Snap(_coldAnim.Value);
                _cold = null;
            }
            else
            {
                _hotAnim.Snap(0);
            }

            _hotAnim.AnimateTo(hit != null ? 1 : 0, AnimationDuration);
            Invalidate();
            HotItemChanged?.Invoke(this, new GalleryHotItemEventArgs(hit));
        }

        if (grp != _hotGroup)
        {
            _hotGroup = grp;
            Invalidate();
        }

        Cursor = hit != null && hit.Enabled || grp != null ? Cursors.Hand : Cursors.Default;
        if (hit != _tipItem)
        {
            _tipItem = hit;
            var tip = hit == null
                ? null
                : hit.ToolTip.Length > 0 ? hit.ToolTip : !_descriptions && hit.Description.Length > 0 ? hit.Description : null;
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
        if (_hot != null)
        {
            _cold = _hot;
            _coldAnim.Snap(_hotAnim.Value);
            _coldAnim.AnimateTo(0, AnimationDuration);
            _hot = null;
            HotItemChanged?.Invoke(this, new GalleryHotItemEventArgs(null));
        }

        _hotGroup = null;
        _tipItem = null;
        _tip?.Hide(this);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        _pressed = null;
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (GroupAt(e.Location) is { } g)
        {
            SetGroupCollapsed(g, !IsGroupCollapsed(g));
            return;
        }

        var hit = HitTest(e.Location);
        if (hit == null || !hit.Enabled)
        {
            return;
        }

        if (e.Clicks >= 2)
        {
            ItemDoubleClick?.Invoke(this, new GalleryItemEventArgs(hit));
            return;
        }

        _pressed = hit;
        _pressPoint = e.Location;
        if (_mode == GallerySelectionMode.Check)
        {
            _focused = hit;
            hit.Checked = !hit.Checked;
        }
        else
        {
            Select(hit, ModifierKeys.HasFlag(Keys.Shift), ModifierKeys.HasFlag(Keys.Control));
        }

        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (ReorderMouseUp(e))
        {
            return;
        }

        var p = _pressed;
        _pressed = null;
        if (p != null && HitTest(e.Location) == p)
        {
            ItemClick?.Invoke(this, new GalleryItemEventArgs(p));
        }

        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_vbar.Visible)
        {
            return;
        }

        int step = Math.Max(S(40), CellSize().Height / 2) * SystemInformation.MouseWheelScrollLines / 3;
        ScrollTo(_scrollTarget - Math.Sign(e.Delta) * Math.Max(step, S(24)));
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
            or Keys.Space
            || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        EnsureLayout();
        var visible = _cells.Where(c => c.Item != null).ToList();
        if (visible.Count == 0)
        {
            return;
        }

        int i = _focused == null ? -1 : visible.FindIndex(c => c.Item == _focused);
        int target = i;
        int perPage = Math.Max(1, Height / Math.Max(1, CellSize().Height + S(_spacing))) * _cols;
        switch (e.KeyCode)
        {
            case Keys.Left:
                target = Math.Max(0, i - 1);
                break;
            case Keys.Right:
                target = Math.Min(visible.Count - 1, i + 1);
                break;
            case Keys.Up:
                target = i < 0 ? 0 : Nearest(visible, i, -1);
                break;
            case Keys.Down:
                target = i < 0 ? 0 : Nearest(visible, i, 1);
                break;
            case Keys.Home:
                target = 0;
                break;
            case Keys.End:
                target = visible.Count - 1;
                break;
            case Keys.PageUp:
                target = Math.Max(0, i - perPage);
                break;
            case Keys.PageDown:
                target = Math.Min(visible.Count - 1, i + perPage);
                break;
            case Keys.Space when _focused != null && _focused.Enabled:
                if (_mode == GallerySelectionMode.Check)
                {
                    _focused.Checked = !_focused.Checked;
                }
                else
                {
                    Select(_focused, false, e.Control);
                }

                e.Handled = true;
                return;
            case Keys.Enter when _focused != null && _focused.Enabled:
                ItemClick?.Invoke(this, new GalleryItemEventArgs(_focused));
                e.Handled = true;
                return;
            case Keys.A when e.Control:
                SelectAll();
                e.Handled = true;
                return;
            default:
                return;
        }

        e.Handled = true;
        if (target < 0 || target == i && i >= 0)
        {
            return;
        }

        var item = visible[target].Item!;
        if (_mode is GallerySelectionMode.Single or GallerySelectionMode.Multiple && !(e.Control && !e.Shift))
        {
            Select(item, e.Shift, false);
        }
        else
        {
            _focused = item;
            EnsureVisible(item);
            Invalidate();
        }
    }

    /// <summary>
    /// The tile in the previous/next row closest horizontally (rows can differ across groups).
    /// </summary>
    private static int Nearest(List<Cell> cells, int from, int dir)
    {
        var cur = cells[from].Bounds;
        int best = from;
        int bestDx = int.MaxValue;
        int rowY = int.MinValue;
        for (int j = from + dir; j >= 0 && j < cells.Count; j += dir)
        {
            var b = cells[j].Bounds;
            if (b.Top == cur.Top)
            {
                continue;
            }

            if (rowY == int.MinValue)
            {
                rowY = b.Top;
            }

            if (b.Top != rowY)
            {
                break;
            }

            int dx = Math.Abs(b.Left + b.Width / 2 - (cur.Left + cur.Width / 2));
            if (dx < bestDx)
            {
                bestDx = dx;
                best = j;
            }
        }

        return best;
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

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        EnsureLayout();
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(BackColor.A == 255 && BackColor != SystemColors.Control ? BackColor : t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        bool focused = Focused;
        int scroll = Scroll;
        var clip = new Rectangle(0, 0, Width - (_vbar.Visible ? BarW : 0), Height);
        g.SetClip(clip);
        using var bold = new Font(Font, FontStyle.Bold);
        foreach (var c in _cells)
        {
            var r = new Rectangle(c.Bounds.X, c.Bounds.Y - scroll, c.Bounds.Width, c.Bounds.Height);
            if (r.Bottom < 0 || r.Top > Height)
            {
                continue;
            }

            if (c.Item == null)
            {
                PaintGroup(g, c.Group, r, bold);
                continue;
            }

            PaintItem(g, c.Item, r, focused);
        }

        PaintReorderMarker(g, scroll);
        g.ResetClip();
        if (_cells.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                _filter.Length > 0
                    ? "No matching items"
                    : DesignMode && Items.Count == 0 ? "XGallery: set ItemsText in the smart tag" : _emptyText,
                Font,
                clip,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private void PaintGroup(Graphics g, string name, Rectangle r, Font bold)
    {
        var t = Theme;
        bool collapsed = _collapsed.Contains(name);
        if (_hotGroup == name)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 14), r, S(4f), CornerShape);
        }

        Painter.Chevron(
            g,
            t.TextMuted,
            new RectangleF(r.Left + S(4), r.Top, S(16), r.Height),
            S(7f),
            collapsed ? ArrowDirection.Right : ArrowDirection.Down,
            S(1.4f));
        int count = _ordered.Count(i => string.Equals(i.Group, name, StringComparison.CurrentCultureIgnoreCase));
        string text = name.Length == 0 ? "Other" : name;
        var tr = Rectangle.FromLTRB(r.Left + S(24), r.Top, r.Right - S(8), r.Bottom);
        TextRenderer.DrawText(
            g,
            text,
            bold,
            tr,
            t.Text,
            TextFormatFlags.VerticalCenter
                | TextFormatFlags.Left
                | TextFormatFlags.SingleLine
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.EndEllipsis);
        int tw = TextRenderer.MeasureText(g, text, bold, Size.Empty, TextFormatFlags.NoPrefix).Width;
        TextRenderer.DrawText(
            g,
            count.ToString(),
            Font,
            Rectangle.FromLTRB(tr.Left + tw + S(2), r.Top, r.Right, r.Bottom),
            t.TextMuted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
        int lx = tr.Left + tw + S(12) + TextRenderer.MeasureText(g, count.ToString(), Font).Width;
        if (lx < r.Right - S(8))
        {
            using (var p = new Pen(ColorUtil.WithAlpha(t.Text, 30)))
            {
                g.DrawLine(p, lx, r.Top + r.Height / 2, r.Right - S(8), r.Top + r.Height / 2);
            }
        }
    }

    private void PaintItem(Graphics g, XGalleryItem it, Rectangle r, bool focused)
    {
        var t = Theme;
        bool sel = _selected.Contains(it);
        bool check = _mode == GallerySelectionMode.Check;
        float hot = it == _hot ? _hotAnim.Value : it == _cold ? _coldAnim.Value : 0f;
        var tile = Rectangle.Inflate(r, -S(1), -S(1));
        if (sel)
        {
            Painter.FillShape(g, focused ? ColorUtil.WithAlpha(t.Accent, 50) : ColorUtil.WithAlpha(t.Text, 26), tile, S(6f), CornerShape);
        }
        else if (check && it.Checked)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 30), tile, S(6f), CornerShape);
        }
        else if (hot > 0 && it.Enabled)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, (int)(18 * hot)), tile, S(6f), CornerShape);
        }

        if (sel && focused || check && it.Checked)
        {
            Painter.DrawShape(g, t.Accent, S(1.5f), tile, S(6f), CornerShape);
        }
        else if (it == _focused && focused)
        {
            Painter.DrawShape(g, ColorUtil.WithAlpha(t.Accent, 150), S(1f), tile, S(6f), CornerShape);
        }

        // image area (zooms under the mouse; clipped to the tile so neighbours never overlap)
        var img = new Rectangle(r.Left + S(6), r.Top + S(6), r.Width - S(12), S(_itemSize.Height));
        float zoom = _hoverZoom && it.Enabled ? 1f + (_zoom - 1f) * hot : 1f;
        var oldClip = g.Clip;
        g.SetClip(Rectangle.Inflate(img, S(4), S(4)), CombineMode.Intersect);
        if (it.Image != null)
        {
            var fit = Fit(it.Image.Size, img, zoom);
            var mode = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (it.Enabled)
            {
                g.DrawImage(it.Image, fit);
            }
            else
            {
                using (var ia = new System.Drawing.Imaging.ImageAttributes())
                {
                    ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = 0.4f });
                    g.DrawImage(it.Image, Rectangle.Round(fit), 0, 0, it.Image.Width, it.Image.Height, GraphicsUnit.Pixel, ia);
                }
            }

            g.InterpolationMode = mode;
        }
        else if (it.Glyph.Length > 0)
        {
            float px = Math.Min(img.Width, img.Height) * 0.5f * zoom;
            GlyphPainter.DrawIcon(
                g,
                null,
                it.Glyph,
                img,
                it.Enabled ? (sel || it.Checked ? t.Accent : t.TextMuted) : t.TextDisabled,
                px,
                it.Enabled);
        }
        else
        {
            var ph = Rectangle.Inflate(img, -S(4), -S(4));
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 14), ph, S(4f), CornerShape);
        }

        g.Clip = oldClip;
        oldClip.Dispose();

        if (check)
        {
            var box = new Rectangle(r.Right - S(24), r.Top + S(8), S(16), S(16));
            Painter.FillShape(g, it.Checked ? t.Accent : t.Window, box, S(3f), CornerShape);
            Painter.DrawShape(g, it.Checked ? t.Accent : t.Border, S(1f), box, S(3f), CornerShape);
            if (it.Checked)
            {
                using (var p = new Pen(t.AccentText, S(1.6f))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                })
                {
                    g.DrawLines(
                        p,
                        [
                            new PointF(box.Left + box.Width * 0.24f, box.Top + box.Height * 0.52f),
                            new PointF(box.Left + box.Width * 0.43f, box.Top + box.Height * 0.70f),
                            new PointF(box.Left + box.Width * 0.77f, box.Top + box.Height * 0.32f)]);
                }
            }
        }

        if (!_captions)
        {
            return;
        }

        int ty = img.Bottom + S(6);
        var flags = TextFormatFlags.HorizontalCenter
            | TextFormatFlags.Top
            | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis
            | TextFormatFlags.NoPrefix;
        var cr = new Rectangle(r.Left + S(4), ty, r.Width - S(8), Font.Height);
        TextRenderer.DrawText(g, it.Caption, Font, cr, it.Enabled ? t.Text : t.TextDisabled, flags);
        if (_descriptions && it.Description.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                it.Description,
                Font,
                new Rectangle(cr.Left, cr.Bottom, cr.Width, Font.Height),
                it.Enabled ? t.TextMuted : t.TextDisabled,
                flags);
        }
    }

    /// <summary>
    /// Fits an image into an area keeping its aspect ratio, then zooms around the centre.
    /// </summary>
    private static RectangleF Fit(Size src, Rectangle area, float zoom)
    {
        if (src.Width <= 0 || src.Height <= 0)
        {
            return area;
        }

        float s = Math.Min((float)area.Width / src.Width, (float)area.Height / src.Height);
        float w = src.Width * s * zoom;
        float h = src.Height * s * zoom;
        return new RectangleF(area.Left + (area.Width - w) / 2f, area.Top + (area.Height - h) / 2f, w, h);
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
