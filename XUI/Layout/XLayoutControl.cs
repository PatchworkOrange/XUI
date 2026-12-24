using System.ComponentModel;
using System.Globalization;
using System.Xml.Linq;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Layout;

/// <summary>
/// Form layout without coordinates: drop controls in and they are arranged in rows with their labels aligned in a
/// column, inside groups (framed, captioned, collapsible), tabbed groups, empty space, separators, label items and
/// splitters. Editors keep their height while grids and multiline boxes stretch; the tab order follows the layout;
/// when the window is too small the whole form scrolls with themed bars. Users can rearrange it at runtime
/// (<see cref="CustomizationMode"/>: drag items to any side of another, hide / restore, rename, undo) and the result
/// saves to XML (<see cref="SaveLayout"/> / <see cref="RestoreLayout"/>, or the designer-persisted <see cref="LayoutXml"/>).
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XLayoutDesigner, XUI")]
[DefaultEvent(nameof(LayoutChanged))]
[Description("Form layout with aligned labels, groups, tabs, splitters, runtime customization and saved layouts.")]
public partial class XLayoutControl : XControl
{
    private readonly Dictionary<Control, LayoutItem> _items = [];

    private readonly XScrollBar _vbar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private readonly XScrollBar _hbar = new()
    {
        Orientation = Orientation.Horizontal,
        Visible = false
    };

    private int _scrollX;
    private int _scrollY;
    private int _spacing = 8;
    private int _labelWidth;
    private int _updating;
    private bool _dirty = true;
    private bool _arranging;
    private bool _adding;
    private bool _autoTab = true;
    private string _labelSuffix = "";
    private LayoutLabelPosition _defaultLabel = LayoutLabelPosition.Left;
    private string? _pendingXml;
    private string? _defaultXml;
    private Font? _bold;
    private Font? _header;

    public XLayoutControl()
    {
        Root = new LayoutGroup(LayoutDirection.Vertical)
        {
            Name = "Root",
            Owner = this
        };
        SetStyle(ControlStyles.ContainerControl, true);
        _vbar.Scroll += (_, _) =>
        {
            _scrollY = _vbar.Value;
            Relayout();
        };
        _hbar.Scroll += (_, _) =>
        {
            _scrollX = _hbar.Value;
            Relayout();
        };
        _adding = true;
        Controls.Add(_vbar);
        Controls.Add(_hbar);
        _adding = false;
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(480, 360);

    #region Events

    /// <summary>
    /// The arrangement changed (customization, collapse, splitter, tab, restore).
    /// </summary>
    public event EventHandler? LayoutChanged;

    public event EventHandler<LayoutElementEventArgs>? ElementHidden;
    public event EventHandler<LayoutElementEventArgs>? ElementShown;
    public event EventHandler<LayoutElementEventArgs>? TabChanged;

    #endregion

    #region Properties

    /// <summary>
    /// The outermost group (vertical, no frame). Add items and groups here.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LayoutGroup Root { get; private set; }

    /// <summary>
    /// Elements taken out of the layout (shown in the customization panel; their controls are hidden).
    /// </summary>
    [Browsable(false)]
    public List<LayoutElement> HiddenElements { get; } = [];

    [Browsable(false)]
    public IReadOnlyCollection<LayoutItem> Items => _items.Values;

    [Category("Layout"), DefaultValue(8), Description("Gap between elements (96-DPI pixels).")]
    public int ItemSpacing
    {
        get => _spacing;
        set
        {
            _spacing = Math.Clamp(value, 0, 40);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(0), Description("Width of the label column (96-DPI pixels); 0 = as wide as the longest label in each column.")]
    public int LabelWidth
    {
        get => _labelWidth;
        set
        {
            _labelWidth = Math.Max(0, value);
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Appended to every label, e.g. \":\".")]
    public string LabelSuffix
    {
        get => _labelSuffix;
        set
        {
            _labelSuffix = value ?? "";
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(LayoutLabelPosition.Left), Description("Label position for items added from now on.")]
    public LayoutLabelPosition DefaultLabelPosition
    {
        get => _defaultLabel;
        set => _defaultLabel = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("Sets the controls' TabIndex in layout order (row by row, group by group).")]
    public bool AutoTabOrder
    {
        get => _autoTab;
        set
        {
            _autoTab = value;
            Relayout();
        }
    }

    /// <summary>
    /// The whole layout as XML; the designer stores it, so a layout arranged in Visual Studio survives.
    /// </summary>
    [Category("Layout"), Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible), DefaultValue(null), EditorBrowsable(EditorBrowsableState.Advanced)]
    public string? LayoutXml
    {
        get => _items.Count == 0 && Root.Children.Count == 0 ? null : SaveLayout();
        set
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            if (IsHandleCreated)
            {
                RestoreLayout(value);
            }
            else
            {
                _pendingXml = value;
            }
        }
    }

    #endregion

    #region Building

    public void BeginUpdate() => _updating++;

    public void EndUpdate()
    {
        if (_updating > 0 && --_updating == 0)
        {
            Relayout();
        }
    }

    /// <summary>
    /// Adds a control with a label (to the root, or to <paramref name="group"/>).
    /// </summary>
    public LayoutItem AddItem(Control control, string text = "", LayoutGroup? group = null)
    {
        if (_items.TryGetValue(control, out var existing))
        {
            return existing;
        }

        var item = new LayoutItem(control, text) { LabelPosition = _defaultLabel };
        (group ?? Root).Add(item);
        return item;
    }

    public LayoutGroup AddGroup(
        string text = "",
        LayoutDirection direction = LayoutDirection.Vertical,
        LayoutGroup? parent = null) => (parent ?? Root).AddGroup(text, direction);

    /// <summary>
    /// The item holding a control.
    /// </summary>
    public LayoutItem? FindItem(Control control) => _items.GetValueOrDefault(control);

    /// <summary>
    /// An element by Name (items: the control's Name), searched in the layout and the hidden list.
    /// </summary>
    public LayoutElement? FindElement(string name) => Root
        .Descendants()
        .Concat(HiddenElements)
        .Concat(HiddenElements.OfType<LayoutGroup>().SelectMany(g => g.Descendants()))
        .FirstOrDefault(e => e.Name == name);

    internal void Adopt(LayoutElement e)
    {
        e.Owner = this;
        if (e is LayoutItem item)
        {
            _items[item.Control] = item;
            if (item.Text.Length == 0 && item.LabelPosition != LayoutLabelPosition.None)
            {
                item.Text = LayoutText.Humanize(item.Control.Name);
            }

            if (item.Control.Parent != this)
            {
                _adding = true;
                try
                {
                    Controls.Add(item.Control);
                }
                finally
                {
                    _adding = false;
                }
            }
        }

        if (e is LayoutGroup g)
        {
            foreach (var c in g.Children)
            {
                Adopt(c);
            }
        }
    }

    /// <summary>
    /// Takes an element out of the layout; its controls are hidden until <see cref="ShowElement"/>.
    /// </summary>
    public void HideElement(LayoutElement e)
    {
        if (e == Root || e.Parent == null)
        {
            return;
        }

        var parent = e.Parent;
        parent.RemoveSilently(e);
        HiddenElements.Add(e);
        Prune(parent);
        Relayout();
        ElementHidden?.Invoke(this, new LayoutElementEventArgs(e));
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Puts a hidden element back (at the end of the root, or where you say).
    /// </summary>
    public void ShowElement(LayoutElement e, LayoutElement? target = null, LayoutDropSide side = LayoutDropSide.Bottom)
    {
        if (!HiddenElements.Contains(e))
        {
            return;
        }

        if (target != null)
        {
            MoveElement(e, target, side);
        }
        else
        {
            Root.Add(e);
        }

        ElementShown?.Invoke(this, new LayoutElementEventArgs(e));
    }

    /// <summary>
    /// Moves an element next to another (Left / Right / Top / Bottom) or into a group (Inside). When the target's
    /// group runs the other way, a new group is made around the two (and removed again when it empties).
    /// </summary>
    public bool MoveElement(LayoutElement e, LayoutElement target, LayoutDropSide side)
    {
        if (e == target || e == Root || target.IsDescendantOf(e))
        {
            return false;
        }

        if (target != Root && !target.Ancestors().Contains(Root))
        {
            return false; // not (or no longer) in this layout
        }

        bool wasHidden = HiddenElements.Remove(e);
        var oldParent = e.Parent;
        oldParent?.RemoveSilently(e);
        e.Parent = null;
        if (side == LayoutDropSide.Inside && target is LayoutGroup tg)
        {
            var into = tg is LayoutTabbedGroup tab ? tab.SelectedPage ?? tab.AddPage("Page") : tg;
            into._children.Add(e);
            e.Parent = into;
        }
        else
        {
            var parent = target.Parent ?? Root;
            if (target == Root)
            {
                parent = Root;
                target = Root.Children.LastOrDefault() ?? Root;
            }

            var axis = side is LayoutDropSide.Left or LayoutDropSide.Right ? LayoutDirection.Horizontal : LayoutDirection.Vertical;
            bool after = side is LayoutDropSide.Right or LayoutDropSide.Bottom;
            if (target == Root)
            {
                Root._children.Add(e);
                e.Parent = Root;
            }
            else if (parent.Direction == axis && parent is not LayoutTabbedGroup)
            {
                int i = parent._children.IndexOf(target) + (after ? 1 : 0);
                parent._children.Insert(i, e);
                e.Parent = parent;
            }
            else
            {
                // wrap the target in a new group running along the drop axis
                int i = parent._children.IndexOf(target);
                var wrap = new LayoutGroup(axis)
                {
                    Auto = true,
                    ShowBorder = false,
                    ShowCaption = false,
                    Owner = this,
                    Name = "Group" + Guid.NewGuid().ToString("N")[..6]
                };
                parent._children[i] = wrap;
                wrap.Parent = parent;
                target.Parent = wrap;
                wrap._children.Add(after ? target : e);
                wrap._children.Add(after ? e : target);
                e.Parent = wrap;
                wrap.Weight = target.Weight;
                target.Weight = 1;
            }
        }

        Adopt(e);
        if (oldParent != null)
        {
            Prune(oldParent);
        }

        Relayout();
        if (wasHidden)
        {
            ElementShown?.Invoke(this, new LayoutElementEventArgs(e));
        }

        LayoutChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Removes groups made by customization once they hold one element (or none).
    /// </summary>
    private void Prune(LayoutGroup g)
    {
        while (g is { Auto: true, Parent: { } p } && g.Children.Count <= 1)
        {
            int i = p._children.IndexOf(g);
            p._children.RemoveAt(i);
            if (g.Children.Count == 1)
            {
                var only = g._children[0];
                g._children.Clear();
                only.Parent = p;
                p._children.Insert(i, only);
            }

            g.Parent = null;
            g = p;
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (_adding || e.Control == null || IsInternal(e.Control) || _items.ContainsKey(e.Control))
        {
            return;
        }

        // a control dropped in (designer or code) joins the end of the layout
        AddItem(e.Control, "");
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control == null || _adding || !_items.TryGetValue(e.Control, out var item))
        {
            return;
        }

        _items.Remove(e.Control);
        var parent = item.Parent;
        parent?.RemoveSilently(item);
        HiddenElements.Remove(item);
        if (parent != null)
        {
            Prune(parent);
        }

        Relayout();
    }

    private bool IsInternal(Control c) => c == _vbar || c == _hbar || c == _overlay || c == _inline;

    #endregion

    #region Save / restore

    /// <summary>
    /// The layout as XML (groups, items by control Name, sizes, labels, hidden elements).
    /// </summary>
    public string SaveLayout()
    {
        var doc = new XElement("Layout", new XAttribute("Version", 1), Save(Root));
        if (HiddenElements.Count > 0)
        {
            doc.Add(new XElement("Hidden", HiddenElements.Select(Save)));
        }

        return doc.ToString(SaveOptions.DisableFormatting);
    }

    private static XElement Save(LayoutElement e)
    {
        var x = new XElement(e switch
        {
            LayoutTabbedGroup => "Tabs",
            LayoutGroup => "Group",
            LayoutItem => "Item",
            LayoutEmptySpace => "Empty",
            LayoutSeparator => "Separator",
            LayoutSplitter => "Splitter",
            LayoutLabel => "Label",
            _ => "Element"
        });
        if (e.Name.Length > 0)
        {
            x.SetAttributeValue("Name", e.Name);
        }

        if (e.Text.Length > 0)
        {
            x.SetAttributeValue("Text", e.Text);
        }

        if (e.Weight != 1f)
        {
            x.SetAttributeValue("Weight", e.Weight.ToString(CultureInfo.InvariantCulture));
        }

        if (e.FixedWidth > 0)
        {
            x.SetAttributeValue("FixedWidth", e.FixedWidth);
        }

        if (e.FixedHeight > 0)
        {
            x.SetAttributeValue("FixedHeight", e.FixedHeight);
        }

        switch (e)
        {
            case LayoutItem i:
                if (i.LabelPosition != LayoutLabelPosition.Left)
                {
                    x.SetAttributeValue("Label", i.LabelPosition);
                }

                if (i.SizeMode != LayoutSizeMode.Auto)
                {
                    x.SetAttributeValue("Size", i.SizeMode);
                }

                if (i.Height > 0)
                {
                    x.SetAttributeValue("Height", i.Height);
                }

                if (i.MinWidth > 0)
                {
                    x.SetAttributeValue("MinWidth", i.MinWidth);
                }

                if (i.Required)
                {
                    x.SetAttributeValue("Required", true);
                }

                break;
            case LayoutTabbedGroup t:
                x.SetAttributeValue("Selected", t.SelectedIndex);
                x.Add(t.Children.Select(Save));
                break;
            case LayoutGroup g:
                x.SetAttributeValue("Direction", g.Direction);
                if (g.ShowCaption)
                {
                    x.SetAttributeValue("Caption", true);
                }

                if (g.ShowBorder)
                {
                    x.SetAttributeValue("Border", true);
                }

                if (g.Collapsible)
                {
                    x.SetAttributeValue("Collapsible", true);
                }

                if (g.Collapsed)
                {
                    x.SetAttributeValue("Collapsed", true);
                }

                if (g.Auto)
                {
                    x.SetAttributeValue("Auto", true);
                }

                x.Add(g.Children.Select(Save));
                break;
            case LayoutLabel l when l.IsHeader:
                x.SetAttributeValue("Header", true);
                break;
        }

        return x;
    }

    /// <summary>
    /// Applies a saved layout. Items are matched to controls by Name; controls not mentioned stay where they are
    /// (appended at the end), names with no control are skipped. Throws FormatException on bad XML.
    /// </summary>
    public void RestoreLayout(string xml)
    {
        XElement doc;
        try
        {
            doc = XElement.Parse(xml);
        }
        catch (System.Xml.XmlException ex)
        {
            throw new FormatException("The layout isn't valid XML: " + ex.Message, ex);
        }

        if (doc.Name != "Layout" || doc.Element("Group") is not { } rootX)
        {
            throw new FormatException("That isn't an XLayoutControl layout.");
        }

        var byName = Controls
            .Cast<Control>()
            .Where(c => !IsInternal(c) && c.Name.Length > 0)
            .GroupBy(c => c.Name)
            .ToDictionary(g => g.Key, g => g.First());
        var used = new HashSet<Control>();
        var oldItems = _items.Values.ToDictionary(i => i.Control);
        BeginUpdate();
        try
        {
            _items.Clear();
            HiddenElements.Clear();
            var root = (LayoutGroup)Load(rootX, byName, used, oldItems)!;
            root.Name = "Root";
            Root = root;
            Adopt(Root);
            foreach (var hx in doc.Element("Hidden")?.Elements() ?? [])
            {
                if (Load(hx, byName, used, oldItems) is { } h)
                {
                    HiddenElements.Add(h);
                    Adopt(h);
                }
            }

            // controls the layout doesn't mention keep a place at the end
            foreach (var c in Controls.Cast<Control>().Where(c => !IsInternal(c) && !used.Contains(c)).ToList())
            {
                Root.Add(oldItems.TryGetValue(c, out var old) && old.Parent == null
                    ? old
                    : new LayoutItem(c, oldItems.GetValueOrDefault(c)?.Text ?? ""));
            }
        }
        finally
        {
            EndUpdate();
        }

        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    private LayoutElement? Load(XElement x, Dictionary<string, Control> byName, HashSet<Control> used, Dictionary<Control, LayoutItem> old)
    {
        string? A(string n) => x.Attribute(n)?.Value;
        int I(string n) => int.TryParse(A(n), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : 0;
        bool B(string n) => string.Equals(A(n), "true", StringComparison.OrdinalIgnoreCase);
        LayoutElement? e;
        switch (x.Name.LocalName)
        {
            case "Item":
                if (A("Name") is not { } name || !byName.TryGetValue(name, out var ctl) || !used.Add(ctl))
                {
                    return null;
                }

                var item = new LayoutItem(ctl) { DesignHeight = old.GetValueOrDefault(ctl)?.DesignHeight ?? 0 };
                item.SetSilently(A("Text") ?? "", Enum.TryParse<LayoutLabelPosition>(A("Label"), out var lp)
                    ? lp
                    : LayoutLabelPosition.Left,
                    Enum.TryParse<LayoutSizeMode>(A("Size"), out var sm)
                        ? sm
                        : LayoutSizeMode.Auto, I("Height"), I("MinWidth"), B("Required"));
                e = item;
                break;
            case "Tabs":
                var tabs = new LayoutTabbedGroup();
                foreach (var cx in x.Elements())
                {
                    if (Load(cx, byName, used, old) is LayoutGroup page)
                    {
                        page.Parent = tabs;
                        tabs._children.Add(page);
                    }
                }

                tabs.SetSelectedSilently(I("Selected"));
                e = tabs;
                break;
            case "Group":
                var g = new LayoutGroup(Enum.TryParse<LayoutDirection>(A("Direction"), out var d) ? d : LayoutDirection.Vertical);
                g.SetSilently(A("Text") ?? "", B("Caption"), B("Border"), B("Collapsible"), B("Collapsed"), B("Auto"));
                foreach (var cx in x.Elements())
                {
                    if (Load(cx, byName, used, old) is { } child)
                    {
                        child.Parent = g;
                        g._children.Add(child);
                    }
                }

                e = g;
                break;
            case "Empty":
                e = new LayoutEmptySpace();
                break;
            case "Separator":
                e = new LayoutSeparator();
                break;
            case "Splitter":
                e = new LayoutSplitter();
                break;
            case "Label":
                e = new LayoutLabel();
                ((LayoutLabel)e).SetHeaderSilently(B("Header"));
                break;
            default:
                return null;
        }

        if (e is not LayoutItem)
        {
            e.SetTextSilently(A("Text") ?? "");
        }

        if (A("Name") is { } nm)
        {
            e.Name = nm;
        }

        e.SetSizesSilently(
            float.TryParse(A("Weight"), NumberStyles.Float, CultureInfo.InvariantCulture, out var w) ? w : 1f,
            I("FixedWidth"),
            I("FixedHeight"));
        return e;
    }

    /// <summary>
    /// Makes the current arrangement the one <see cref="ResetLayout"/> returns to (done automatically at the first layout).
    /// </summary>
    public void CaptureDefaultLayout() => _defaultXml = SaveLayout();

    /// <summary>
    /// Back to the layout the form was designed with (captured at the first layout, or by <see cref="CaptureDefaultLayout"/>).
    /// </summary>
    public void ResetLayout()
    {
        if (_defaultXml != null)
        {
            RestoreLayout(_defaultXml);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_pendingXml != null)
        {
            var x = _pendingXml;
            _pendingXml = null;
            RestoreLayout(x);
        }
    }

    #endregion

    #region Layout engine

    internal void OnLayoutChanged()
    {
        if (_updating == 0)
        {
            Relayout();
        }
    }

    internal void RaiseTabChanged(LayoutTabbedGroup t)
    {
        TabChanged?.Invoke(this, new LayoutElementEventArgs(t));
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Relayout()
    {
        if (_updating > 0)
        {
            return;
        }

        _dirty = true;
        if (IsHandleCreated && !_arranging)
        {
            BeginInvokeLayout();
        }

        Invalidate();
    }

    private bool _layoutQueued;

    private void BeginInvokeLayout()
    {
        if (_layoutQueued)
        {
            return;
        }

        _layoutQueued = true;
        BeginInvoke(() =>
        {
            _layoutQueued = false;
            EnsureLayout();
        });
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _dirty = true;
        EnsureLayout();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _bold?.Dispose();
        _bold = null;
        _header?.Dispose();
        _header = null;
        Relayout();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Relayout();
    }

    private int Sp => S(_spacing);
    private int OuterPad => S(10);
    private int GroupPad => S(12);
    private int CaptionH => S(32);
    private int TabH => S(36);
    private int LabelGap => S(10);
    private int BarW => S(12);
    private Font BoldFont => _bold ??= new Font(Font, FontStyle.Bold);
    private Font HeaderFont => _header ??= new Font(Font.FontFamily, Font.Size * 1.25f, FontStyle.Bold);

    private readonly Dictionary<LayoutElement, (int MinW, int PrefH, bool Stretch)> _measure = [];
    private readonly Dictionary<LayoutItem, int> _labelCol = [];
    internal readonly Dictionary<LayoutItem, Rectangle> _labelRects = [];
    private readonly Dictionary<LayoutTabbedGroup, List<Rectangle>> _tabRects = [];

    /// <summary>
    /// Lays everything out now (normally done on resize and after changes).
    /// </summary>
    public void EnsureLayout()
    {
        if (!_dirty || _arranging || _updating > 0)
        {
            return;
        }

        _dirty = false;
        if (_defaultXml == null && Root.Children.Count > 0 && _pendingXml == null)
        {
            _defaultXml = SaveLayout();
        }

        _arranging = true;
        SuspendLayout();
        try
        {
            _measure.Clear();
            _labelCol.Clear();
            _labelRects.Clear();
            _tabRects.Clear();
            using (var g = CreateGraphics())
            {
                AssignLabels(g, Root);
            }

            var (minW, prefH, _) = Measure(Root);
            int w = Width;
            int h = Height;
            bool needV = prefH + OuterPad * 2 > h;
            bool needH = minW + OuterPad * 2 > w - (needV ? BarW : 0);
            if (needH && !needV)
            {
                needV = prefH + OuterPad * 2 > h - BarW;
            }

            int vw = w - (needV ? BarW : 0);
            int vh = h - (needH ? BarW : 0);
            _vbar.Visible = needV;
            _hbar.Visible = needH;
            int contentW = Math.Max(vw, minW + OuterPad * 2);
            int contentH = Math.Max(vh, prefH + OuterPad * 2);
            if (needV)
            {
                _vbar.SetBounds(w - BarW, 0, BarW, vh);
                _vbar.Maximum = contentH;
                _vbar.LargeChange = Math.Max(1, vh);
                _vbar.SmallChange = S(40);
            }

            if (needH)
            {
                _hbar.SetBounds(0, h - BarW, vw, BarW);
                _hbar.Maximum = contentW;
                _hbar.LargeChange = Math.Max(1, vw);
                _hbar.SmallChange = S(40);
            }

            _scrollY = needV ? Math.Clamp(_scrollY, 0, contentH - vh) : 0;
            _scrollX = needH ? Math.Clamp(_scrollX, 0, contentW - vw) : 0;
            if (needV)
            {
                _vbar.Value = _scrollY;
            }

            if (needH)
            {
                _hbar.Value = _scrollX;
            }

            var shown = new HashSet<Control>();
            Arrange(Root, new Rectangle(OuterPad - _scrollX, OuterPad - _scrollY, contentW - OuterPad * 2, contentH - OuterPad * 2), shown);
            foreach (var (c, _) in _items)
            {
                c.Visible = shown.Contains(c);
            }

            if (_autoTab && !DesignMode)
            {
                int tab = 0;
                foreach (var item in Root.Descendants().OfType<LayoutItem>())
                {
                    item.Control.TabIndex = tab++;
                }
            }

            _vbar.BringToFront();
            _hbar.BringToFront();
        }
        finally
        {
            ResumeLayout(false);
            _arranging = false;
        }

        OnArranged();
        Invalidate();
    }

    partial void OnArrangedPartial();
    private void OnArranged() => OnArrangedPartial();

    /// <summary>
    /// Label columns: in each vertical group, the left labels of its items (and of the first item of each row) share one width.
    /// </summary>
    private void AssignLabels(Graphics g, LayoutGroup group)
    {
        if (group.Direction == LayoutDirection.Vertical)
        {
            var column = new List<LayoutItem>();
            foreach (var c in group.Children)
            {
                var first = c;
                while (first is LayoutGroup { Direction: LayoutDirection.Horizontal } row and not LayoutTabbedGroup
                    && row.Children.Count > 0
                    && !row.ShowBorder)
                {
                    first = row.Children[0];
                }

                if (first is LayoutItem { LabelPosition: LayoutLabelPosition.Left } li)
                {
                    column.Add(li);
                }
            }

            int w = _labelWidth > 0 ? S(_labelWidth) : column.Count == 0 ? 0 : column.Max(i => LabelTextWidth(g, i));
            foreach (var i in column)
            {
                _labelCol[i] = w;
            }
        }

        foreach (var c in group.Children)
        {
            if (c is LayoutGroup sub)
            {
                AssignLabels(g, sub);
            }
            else if (c is LayoutItem { LabelPosition: LayoutLabelPosition.Left } li && !_labelCol.ContainsKey(li))
            {
                _labelCol[li] = _labelWidth > 0 ? S(_labelWidth) : LabelTextWidth(g, li);
            }
        }
    }

    private string LabelText(LayoutItem i) => i.Text + _labelSuffix;
    private int LabelTextWidth(Graphics g, LayoutItem i) => i.Text.Length == 0
        ? 0
        : TextRenderer.MeasureText(g, LabelText(i), Font, Size.Empty, TextFormatFlags.NoPadding).Width + (i.Required ? S(10) : 0);
    private int LabelW(LayoutItem i) => i.LabelPosition == LayoutLabelPosition.Left && i.Text.Length > 0
        ? _labelCol.GetValueOrDefault(i) + LabelGap
        : 0;
    private int TopLabelH(LayoutItem i) => i.LabelPosition == LayoutLabelPosition.Top && i.Text.Length > 0 ? Font.Height + S(4) : 0;

    private int ControlH(LayoutItem i)
    {
        // the designed height is read at the first real layout, after the form has been DPI-scaled
        if (i.DesignHeight == 0 && IsHandleCreated)
        {
            i.DesignHeight = Math.Max(16, (int)Math.Round(i.Control.Height * 96f / DeviceDpi));
        }

        int h = S(i.Height > 0 ? i.Height : Math.Max(16, i.DesignHeight));
        // single-line boxes can't be shorter than their text
        if (i.Control is TextBoxBase { Multiline: false } or ComboBox)
        {
            h = Math.Max(h, i.Control.PreferredSize.Height);
        }

        return h;
    }

    private bool IsTall(LayoutItem i)
    {
        if (i.DesignHeight == 0)
        {
            ControlH(i);
        }

        return i.SizeMode == LayoutSizeMode.Stretch || i.SizeMode == LayoutSizeMode.Auto && i.Height == 0 && i.DesignHeight > 72;
    }

    private (int MinW, int PrefH, bool Stretch) Measure(LayoutElement e)
    {
        if (_measure.TryGetValue(e, out var m))
        {
            return m;
        }

        (int, int, bool) r;
        switch (e)
        {
            case LayoutItem i:
                {
                    int minCtl = Math.Max(S(i.MinWidth > 0 ? i.MinWidth : 60), i.Control.MinimumSize.Width);
                    int lw = i.LabelPosition == LayoutLabelPosition.Top ? 0 : LabelW(i);
                    r = (lw + minCtl, TopLabelH(i) + ControlH(i), IsTall(i));
                    break;
                }

            case LayoutTabbedGroup t:
                {
                    var pages = t.Children.Select(Measure).ToList();
                    r = (pages.Count == 0
                        ? S(100)
                        : pages.Max(p => p.MinW) + GroupPad * 2, TabH + (pages.Count == 0
                            ? S(40)
                            : pages.Max(p => p.PrefH)) + GroupPad * 2, pages.Any(p => p.Stretch));
                    break;
                }

            case LayoutGroup g:
                {
                    int pad = g.ShowBorder ? GroupPad * 2 : 0;
                    int cap = g.ShowCaption || g.Collapsible ? CaptionH : g.ShowBorder ? S(4) : 0;
                    if (g.Collapsed)
                    {
                        r = (S(120), cap + (g.ShowBorder ? S(4) : 0), false);
                        break;
                    }

                    var kids = g.Children.Select(c => (c, Measure(c))).ToList();
                    if (kids.Count == 0)
                    {
                        r = (S(60) + pad, S(30) + pad + cap, false);
                        break;
                    }

                    int gaps = Sp * (kids.Count - 1);
                    if (g.Direction == LayoutDirection.Vertical)
                    {
                        r = (kids.Max(k => k.Item2.MinW) + pad, kids.Sum(k => k.c.FixedHeight > 0
                            ? S(k.c.FixedHeight)
                            : k.Item2.PrefH) + gaps + pad + cap, kids.Any(k => k.Item2.Stretch && k.c.FixedHeight == 0));
                    }
                    else
                    {
                        r = (kids.Sum(k => k.c.FixedWidth > 0
                            ? S(k.c.FixedWidth)
                            : k.Item2.MinW) + gaps + pad, kids.Max(k => k.Item2.PrefH) + pad + cap, kids.Any(k => k.Item2.Stretch));
                    }

                    break;
                }

            case LayoutEmptySpace:
                r = (0, e.FixedHeight > 0 ? S(e.FixedHeight) : 0, true);
                break;
            case LayoutSeparator:
                r = (S(9), S(9), false);
                break;
            case LayoutSplitter:
                r = (S(7), S(7), false);
                break;
            case LayoutLabel l:
                {
                    var f = l.IsHeader ? HeaderFont : Font;
                    using var g = CreateGraphics();
                    r = (Math.Min(
                        S(240),
                        TextRenderer.MeasureText(
                            g,
                            l.Text,
                            f,
                            Size.Empty,
                            TextFormatFlags.NoPadding).Width), f.Height + S(l.IsHeader ? 10 : 4), false);
                    break;
                }

            default:
                r = (0, 0, false);
                break;
        }

        _measure[e] = r;
        return r;
    }

    private bool IsSeparatorAlong(LayoutElement e, LayoutDirection dir) => e is LayoutSeparator or LayoutSplitter;

    private void Arrange(LayoutElement e, Rectangle r, HashSet<Control> shown)
    {
        e.Bounds = r;
        switch (e)
        {
            case LayoutItem i:
                ArrangeItem(i, r, shown);
                break;
            case LayoutTabbedGroup t:
                {
                    var tabs = new List<Rectangle>();
                    using (var g = CreateGraphics())
                    {
                        int x = r.Left + S(4);
                        foreach (var p in t.Children)
                        {
                            int w = TextRenderer.MeasureText(
                                g,
                                p.Text.Length > 0 ? p.Text : "Page",
                                Font,
                                Size.Empty,
                                TextFormatFlags.NoPadding).Width + S(28);
                            tabs.Add(new Rectangle(x, r.Top, w, TabH));
                            x += w;
                        }
                    }

                    _tabRects[t] = tabs;
                    if (t.SelectedPage is { } page)
                    {
                        Arrange(
                            page,
                            Rectangle.FromLTRB(r.Left + GroupPad, r.Top + TabH + GroupPad, r.Right - GroupPad, r.Bottom - GroupPad),
                            shown);
                    }

                    foreach (var p in t.Children.Where(p => p != t.SelectedPage))
                    {
                        p.Bounds = Rectangle.Empty;
                    }

                    break;
                }

            case LayoutGroup g:
                {
                    int cap = g.ShowCaption || g.Collapsible ? CaptionH : g.ShowBorder ? S(4) : 0;
                    if (g.Collapsed)
                    {
                        e.Bounds = new Rectangle(r.X, r.Y, r.Width, cap + (g.ShowBorder ? S(4) : 0));
                        foreach (var d in g.Descendants())
                        {
                            d.Bounds = Rectangle.Empty;
                        }

                        break;
                    }

                    var inner = g.ShowBorder
                        ? Rectangle.FromLTRB(r.Left + GroupPad, r.Top + cap + GroupPad - S(4), r.Right - GroupPad, r.Bottom - GroupPad)
                        : Rectangle.FromLTRB(r.Left, r.Top + cap, r.Right, r.Bottom);
                    var kids = g.Children.ToList();
                    if (kids.Count == 0)
                    {
                        break;
                    }

                    int gaps = Sp * (kids.Count - 1);
                    if (g.Direction == LayoutDirection.Vertical)
                    {
                        var hs = kids.Select(k => k.FixedHeight > 0 ? S(k.FixedHeight) : Measure(k).PrefH).ToArray();
                        int extra = inner.Height - hs.Sum() - gaps;
                        var stretchers = kids.Select((k, n) => (k, n)).Where(x => x.k.FixedHeight == 0 && Measure(x.k).Stretch).ToList();
                        if (extra > 0 && stretchers.Count > 0)
                        {
                            float tw = stretchers.Sum(x => x.k.Weight);
                            int given = 0;
                            for (int n = 0; n < stretchers.Count; n++)
                            {
                                int add = n == stretchers.Count - 1 ? extra - given : (int)(extra * stretchers[n].k.Weight / tw);
                                hs[stretchers[n].n] += add;
                                given += add;
                            }
                        }

                        int y = inner.Top;
                        for (int n = 0; n < kids.Count; n++)
                        {
                            Arrange(kids[n], new Rectangle(inner.Left, y, inner.Width, hs[n]), shown);
                            y += hs[n] + Sp;
                        }
                    }
                    else
                    {
                        var ws = new int[kids.Count];
                        int fixedSum = 0;
                        float weights = 0;
                        for (int n = 0; n < kids.Count; n++)
                        {
                            if (kids[n].FixedWidth > 0)
                            {
                                ws[n] = S(kids[n].FixedWidth);
                                fixedSum += ws[n];
                            }
                            else if (kids[n] is LayoutSeparator or LayoutSplitter)
                            {
                                ws[n] = Measure(kids[n]).MinW;
                                fixedSum += ws[n];
                            }
                            else
                            {
                                weights += kids[n].Weight;
                            }
                        }

                        int free = Math.Max(0, inner.Width - gaps - fixedSum);
                        // share by weight, but never below an element's minimum (the others give way)
                        var flex = Enumerable.Range(0, kids.Count).Where(n => ws[n] == 0).ToList();
                        var pinned = new HashSet<int>();
                        for (int pass = 0; pass < flex.Count; pass++)
                        {
                            float wsum = flex.Where(n => !pinned.Contains(n)).Sum(n => kids[n].Weight);
                            int left = free - pinned.Sum(n => ws[n]);
                            bool changed = false;
                            foreach (var n in flex.Where(n => !pinned.Contains(n)))
                            {
                                int share = wsum <= 0 ? 0 : (int)(left * kids[n].Weight / wsum);
                                if (share < Measure(kids[n]).MinW)
                                {
                                    ws[n] = Measure(kids[n]).MinW;
                                    pinned.Add(n);
                                    changed = true;
                                }
                            }

                            if (!changed)
                            {
                                var rest = flex.Where(n => !pinned.Contains(n)).ToList();
                                int given = 0;
                                for (int q = 0; q < rest.Count; q++)
                                {
                                    int share = q == rest.Count - 1
                                        ? left - given
                                        : (int)(left * kids[rest[q]].Weight / Math.Max(0.001f, wsum));
                                    ws[rest[q]] = share;
                                    given += share;
                                }

                                break;
                            }
                        }

                        int x = inner.Left;
                        for (int n = 0; n < kids.Count; n++)
                        {
                            var k = kids[n];
                            var (_, ph, st) = Measure(k);
                            int h = st || k is LayoutSeparator or LayoutSplitter or LayoutGroup ? inner.Height : Math.Min(ph, inner.Height);
                            Arrange(k, new Rectangle(x, inner.Top, ws[n], h), shown);
                            x += ws[n] + Sp;
                        }
                    }

                    break;
                }
        }
    }

    private void ArrangeItem(LayoutItem i, Rectangle r, HashSet<Control> shown)
    {
        int ch = IsTall(i) ? Math.Max(S(24), r.Height - TopLabelH(i)) : ControlH(i);
        Rectangle ctl;
        if (i.LabelPosition == LayoutLabelPosition.Top && i.Text.Length > 0)
        {
            _labelRects[i] = new Rectangle(r.Left, r.Top, r.Width, Font.Height + S(2));
            ctl = new Rectangle(r.Left, r.Top + TopLabelH(i), r.Width, ch);
        }
        else if (i.LabelPosition == LayoutLabelPosition.Left && i.Text.Length > 0)
        {
            int lw = LabelW(i);
            // the label lines up with the control's first line
            _labelRects[i] = new Rectangle(r.Left, r.Top, lw - LabelGap, Math.Min(ch, Math.Max(Font.Height + S(8), Math.Min(ch, S(36)))));
            ctl = new Rectangle(r.Left + lw, r.Top, Math.Max(S(20), r.Width - lw), ch);
        }
        else
        {
            ctl = new Rectangle(r.Left, r.Top, r.Width, ch);
        }

        if (i.Control.Bounds != ctl)
        {
            i.Control.Bounds = ctl;
        }

        shown.Add(i.Control);
    }

    #endregion

    #region Paint

    private Color Back => BackColor.A == 255 && BackColor != SystemColors.Control ? BackColor : Theme.Window;

    private Color GroupBack => ColorUtil.Blend(Back, Theme.Text, Theme.IsDark ? 0.035f : 0.025f);
    private Color GroupBorder => ColorUtil.Blend(Back, Theme.Text, Theme.IsDark ? 0.16f : 0.14f);

    private static void DrawText(Graphics g, string text, Font f, Rectangle r, Color c, TextFormatFlags flags) =>
        TextRenderer.DrawText(g, text, f, r, c, flags | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);

    protected override void PaintControl(PaintEventArgs e)
    {
        EnsureLayout();
        var g = e.Graphics;
        using (var b = new SolidBrush(Back))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        PaintElement(g, Theme, Root);
    }

    private void PaintElement(Graphics g, XTheme t, LayoutElement e)
    {
        var r = e.Bounds;
        if (r.IsEmpty || !r.IntersectsWith(ClientRectangle) && e is not LayoutGroup)
        {
            return;
        }

        switch (e)
        {
            case LayoutItem i when _labelRects.TryGetValue(i, out var lr):
                {
                    var flags = TextFormatFlags.SingleLine
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPadding
                        | (i.LabelPosition == LayoutLabelPosition.Top ? TextFormatFlags.Bottom : TextFormatFlags.VerticalCenter);
                    var color = i.Control.Enabled ? t.Text : t.TextDisabled;
                    int tw = TextRenderer.MeasureText(g, LabelText(i), Font, Size.Empty, TextFormatFlags.NoPadding).Width;
                    DrawText(g, LabelText(i), Font, lr, color, flags);
                    if (i.Required)
                    {
                        DrawText(
                            g,
                            "*",
                            BoldFont,
                            new Rectangle(lr.Left + Math.Min(tw, lr.Width) + S(2), lr.Top, S(10), lr.Height),
                            t.Danger,
                            flags);
                    }

                    break;
                }

            case LayoutTabbedGroup tg:
                {
                    var body = Rectangle.FromLTRB(r.Left, r.Top + TabH, r.Right, r.Bottom);
                    Painter.FillShape(g, GroupBack, body, S(6f), CornerShape);
                    Painter.DrawShape(g, GroupBorder, S(1f), RectangleF.Inflate(body, -0.5f, -0.5f), S(6f), CornerShape);
                    if (_tabRects.TryGetValue(tg, out var tabs))
                    {
                        for (int n = 0; n < tabs.Count && n < tg.Children.Count; n++)
                        {
                            bool sel = n == tg.SelectedIndex;
                            bool hot = Equals(_hot, (tg, n));
                            var tr = tabs[n];
                            if (hot && !sel)
                            {
                                Painter.FillShape(
                                    g,
                                    ColorUtil.Blend(Back, t.Text, 0.06f),
                                    Rectangle.Inflate(tr, -S(2), -S(4)),
                                    S(4f),
                                    CornerShape);
                            }

                            DrawText(
                                g,
                                tg.Children[n].Text.Length > 0 ? tg.Children[n].Text : "Page",
                                sel ? BoldFont : Font,
                                tr,
                                sel ? t.Text : t.TextMuted,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                            if (sel)
                            {
                                Painter.FillShape(
                                    g,
                                    t.Accent,
                                    new RectangleF(tr.Left + S(10), tr.Bottom - S(4), tr.Width - S(20), S(3f)),
                                    S(1.5f),
                                    CornerShape);
                            }
                        }
                    }

                    if (tg.SelectedPage is { } page)
                    {
                        PaintElement(g, t, page);
                    }

                    break;
                }

            case LayoutGroup grp:
                {
                    int cap = grp.ShowCaption || grp.Collapsible ? CaptionH : 0;
                    if (grp.ShowBorder)
                    {
                        Painter.FillShape(g, GroupBack, r, S(6f), CornerShape);
                        Painter.DrawShape(g, GroupBorder, S(1f), RectangleF.Inflate(r, -0.5f, -0.5f), S(6f), CornerShape);
                    }

                    if (cap > 0)
                    {
                        int x = r.Left + (grp.ShowBorder ? S(12) : 0);
                        if (grp.Collapsible)
                        {
                            Painter.Chevron(
                                g,
                                t.TextMuted,
                                new RectangleF(x - S(2), r.Top, S(16), cap),
                                S(8f),
                                grp.Collapsed ? ArrowDirection.Right : ArrowDirection.Down,
                                S(1.4f));
                            x += S(18);
                        }

                        DrawText(
                            g,
                            grp.Text,
                            BoldFont,
                            Rectangle.FromLTRB(x, r.Top, r.Right - S(8), r.Top + cap),
                            t.Text,
                            TextFormatFlags.Left
                                | TextFormatFlags.VerticalCenter
                                | TextFormatFlags.SingleLine
                                | TextFormatFlags.EndEllipsis);
                        if (!grp.ShowBorder)
                        {
                            int tw = TextRenderer.MeasureText(g, grp.Text, BoldFont, Size.Empty, TextFormatFlags.NoPadding).Width;
                            using var p = new Pen(GroupBorder);
                            g.DrawLine(p, x + tw + S(12), r.Top + cap / 2, r.Right, r.Top + cap / 2);
                        }
                    }

                    if (!grp.Collapsed)
                    {
                        foreach (var c in grp.Children)
                        {
                            PaintElement(g, t, c);
                        }
                    }

                    break;
                }

            case LayoutSeparator:
                {
                    using var p = new Pen(GroupBorder);
                    bool vertical = r.Height > r.Width;
                    if (vertical)
                    {
                        g.DrawLine(p, r.Left + r.Width / 2, r.Top + S(2), r.Left + r.Width / 2, r.Bottom - S(2));
                    }
                    else
                    {
                        g.DrawLine(p, r.Left, r.Top + r.Height / 2, r.Right, r.Top + r.Height / 2);
                    }

                    break;
                }

            case LayoutSplitter sp:
                {
                    bool vertical = r.Height > r.Width;
                    var c = Equals(_hot, sp) || _splitDrag == sp ? t.Accent : ColorUtil.Blend(Back, t.Text, 0.25f);
                    using var b = new SolidBrush(c);
                    for (int n = -1; n <= 1; n++)
                    {
                        if (vertical)
                        {
                            g.FillEllipse(b, r.Left + r.Width / 2f - S(1.5f), r.Top + r.Height / 2f + n * S(6) - S(1.5f), S(3f), S(3f));
                        }
                        else
                        {
                            g.FillEllipse(b, r.Left + r.Width / 2f + n * S(6) - S(1.5f), r.Top + r.Height / 2f - S(1.5f), S(3f), S(3f));
                        }
                    }

                    if (Equals(_hot, sp) || _splitDrag == sp)
                    {
                        using var p = new Pen(ColorUtil.WithAlpha(t.Accent, 120), S(2f));
                        if (vertical)
                        {
                            g.DrawLine(p, r.Left + r.Width / 2, r.Top, r.Left + r.Width / 2, r.Bottom);
                        }
                        else
                        {
                            g.DrawLine(p, r.Left, r.Top + r.Height / 2, r.Right, r.Top + r.Height / 2);
                        }
                    }

                    break;
                }

            case LayoutLabel l:
                DrawText(
                    g,
                    l.Text,
                    l.IsHeader ? HeaderFont : Font,
                    r,
                    l.IsHeader ? t.Text : t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                break;
        }
    }

    #endregion

    #region Mouse (normal mode)

    private object? _hot;

    private LayoutSplitter? _splitDrag;
    private Point _splitFrom;
    private int _splitStart;
    private LayoutElement? _splitTarget;

    private object? HitTest(Point p)
    {
        foreach (var (tg, tabs) in _tabRects)
        {
            for (int n = 0; n < tabs.Count; n++)
            {
                if (tabs[n].Contains(p) && !tg.Bounds.IsEmpty)
                {
                    return (tg, n);
                }
            }
        }

        foreach (var e in Root.Descendants())
        {
            if (e.Bounds.IsEmpty)
            {
                continue;
            }

            if (e is LayoutSplitter sp && Rectangle.Inflate(sp.Bounds, S(2), S(2)).Contains(p))
            {
                return sp;
            }

            if (e is LayoutGroup { Collapsible: true } g
                && new Rectangle(g.Bounds.Left, g.Bounds.Top, g.Bounds.Width, CaptionH).Contains(p))
            {
                return g;
            }

            if (e is LayoutItem i && _labelRects.TryGetValue(i, out var lr) && lr.Contains(p))
            {
                return i;
            }
        }

        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_splitDrag != null && e.Button == MouseButtons.Left)
        {
            DragSplitter(e.Location);
            return;
        }

        var hit = HitTest(e.Location);
        if (!Equals(hit, _hot))
        {
            _hot = hit;
            Invalidate();
        }

        Cursor = hit switch
        {
            LayoutSplitter sp => sp.Bounds.Height > sp.Bounds.Width ? Cursors.VSplit : Cursors.HSplit,
            LayoutGroup or ValueTuple<LayoutTabbedGroup, int> => Cursors.Hand,
            _ => Cursors.Default,
        };
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        switch (HitTest(e.Location))
        {
            case (LayoutTabbedGroup tg, int n):
                tg.SelectedIndex = n;
                break;
            case LayoutGroup g:
                g.Collapsed = !g.Collapsed;
                LayoutChanged?.Invoke(this, EventArgs.Empty);
                break;
            case LayoutItem i:
                if (i.Control.CanFocus)
                {
                    i.Control.Focus();
                }

                break;
            case LayoutSplitter sp:
                {
                    // the splitter resizes the element before it
                    var parent = sp.Parent;
                    int idx = parent?.Children.ToList().IndexOf(sp) ?? -1;
                    if (parent == null || idx <= 0)
                    {
                        break;
                    }

                    _splitTarget = parent.Children[idx - 1];
                    _splitDrag = sp;
                    _splitFrom = e.Location;
                    bool horizontal = parent.Direction == LayoutDirection.Horizontal;
                    _splitStart = (int)Math.Round((horizontal ? _splitTarget.Bounds.Width : _splitTarget.Bounds.Height) * 96f / DeviceDpi);
                    break;
                }
        }
    }

    private void DragSplitter(Point p)
    {
        if (_splitDrag?.Parent is not { } parent || _splitTarget == null)
        {
            return;
        }

        float k = 96f / DeviceDpi;
        if (parent.Direction == LayoutDirection.Horizontal)
        {
            _splitTarget.FixedWidth = Math.Max(40, _splitStart + (int)Math.Round((p.X - _splitFrom.X) * k));
        }
        else
        {
            _splitTarget.FixedHeight = Math.Max(30, _splitStart + (int)Math.Round((p.Y - _splitFrom.Y) * k));
        }

        EnsureLayout();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_vbar.Visible)
        {
            return;
        }

        _scrollY = Math.Clamp(_scrollY - Math.Sign(e.Delta) * S(60), 0, Math.Max(0, _vbar.Maximum - _vbar.LargeChange));
        Relayout();
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _bold?.Dispose();
            _header?.Dispose();
            EndCustomization();
        }

        base.Dispose(disposing);
    }
}
