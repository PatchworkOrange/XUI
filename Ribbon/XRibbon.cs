using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Drawing2D;
using System.Media;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using XUI.Controls;
using XUI.Design;
using XUI.Drawing;
using XUI.Editors;
using XUI.Forms;
using XUI.Icons;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Ribbon;

[ToolboxItem(true)]
[Designer(typeof(XRibbonDesigner))]
[DefaultEvent("ItemClick")]
[Description("Office-style ribbon with pages, groups, large/small buttons and a Quick Access Toolbar.")]
public partial class XRibbon : XControl
{
    private XRibbonPage? _selected;

    private bool _minimized;

    private bool _showApp = true;

    private string _appText = "File";

    private ContextMenuStrip? _appMenu;

    private int _tabHeight = 30;

    private int _panelHeight = 98;

    private RibbonTabStyle _tabStyle = RibbonTabStyle.Classic;

    private Color _appBack;

    private Color _appFore;

    private Color _tabStripBack;

    private Color _panelBack;

    private Color _tabFore;

    private Color _selTabFore;

    private Color _caption;

    private Color _separator;

    private Color _border;

    private Color _indicator;

    private readonly StateColors _itemColors;

    private Rectangle _appRect;

    private Rectangle _panelRect;

    private readonly List<(XRibbonPage Page, Rectangle Bounds)> _tabRects = new List<(XRibbonPage, Rectangle)>();

    private readonly List<(XRibbonGroup Group, Rectangle Bounds, Rectangle Launcher)> _groupRects = new List<(XRibbonGroup, Rectangle, Rectangle)>();

    private readonly List<(XRibbonItem Item, Rectangle Bounds)> _itemRects = new List<(XRibbonItem, Rectangle)>();

    private readonly List<(XRibbonItem Item, Rectangle Bounds)> _qatRects = new List<(XRibbonItem, Rectangle)>();

    private object? _hover;

    private object? _pressed;

    private XToolTip? _tip;

    private XBackstageView? _backstage;

    private readonly Dictionary<XRibbonItem, ItemMode> _modes = new Dictionary<XRibbonItem, ItemMode>();

    private readonly Dictionary<XRibbonGroup, int> _stages = new Dictionary<XRibbonGroup, int>();

    private readonly List<(CollapsedGroup Group, Rectangle Bounds)> _collapsedRects = new List<(CollapsedGroup, Rectangle)>();

    private readonly Dictionary<XRibbonGroup, CollapsedGroup> _collapsedKeys = new Dictionary<XRibbonGroup, CollapsedGroup>();

    private bool _adaptive = true;

    private XRibbonGroup? _openGroupPopup;

    private ToolStripDropDown? _groupPopupHost;

    private readonly Dictionary<XRibbonItem, SplitPart> _splitKeys = new Dictionary<XRibbonItem, SplitPart>();

    private ToolStripDropDown? _colorHost;

    private Rectangle _collapseRect;

    private bool _showCollapse = true;

    private bool _showSearch;

    private string _searchPlaceholder = "Tell me what you want to do";

    private int _searchWidth = 230;

    private XTextBox? _searchBox;

    private Rectangle _searchRect;

    private RibbonSearchList? _searchList;

    private readonly ConditionalWeakTable<object, string> _autoKeys = new ConditionalWeakTable<object, string>();

    internal string? _designedLayout;

    private readonly Dictionary<XRibbonGallery, int> _galleryRow = new Dictionary<XRibbonGallery, int>();

    private RibbonGalleryItem? _previewItem;

    private XRibbonGallery? _previewGallery;

    private ToolStripDropDown? _galleryHost;

    private bool _keyTipsEnabled = true;

    private bool _inKeyTips;

    private int _ktLevel;

    private string _ktPrefix = "";

    private string _appKeyTip = "F";

    private readonly List<(string Key, object Element, Point Anchor)> _tips = new List<(string, object, Point)>();

    private KeyTipFilter? _filter;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonCollection<XRibbonPage> Pages
 { get; }

    [Category("Behavior")]
    [DefaultValue(null)]
    [Description("The selected page.")]
    public XRibbonPage? SelectedPage
    {
        get
        {
            return _selected;
        }
        set
        {
            if (_selected != value)
            {
                _selected = value;
                OnModelChanged();
                SelectedPageChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    [Category("Behavior")]
    [DefaultValue(false)]
    [Description("Shows only the tabs. Double-click a tab to toggle.")]
    public bool Minimized
    {
        get
        {
            return _minimized;
        }
        set
        {
            if (_minimized != value)
            {
                _minimized = value;
                UpdateHeight();
                MinimizedChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    [Category("Application Button")]
    [DefaultValue(true)]
    public bool ShowApplicationButton
    {
        get
        {
            return _showApp;
        }
        set
        {
            _showApp = value;
            OnModelChanged();
        }
    }

    [Category("Application Button")]
    [DefaultValue("File")]
    [Localizable(true)]
    public string ApplicationButtonText
    {
        get
        {
            return _appText;
        }
        set
        {
            _appText = value ?? "";
            OnModelChanged();
        }
    }

    [Category("Application Button")]
    [DefaultValue(null)]
    [Description("Menu shown when the application button is clicked.")]
    public ContextMenuStrip? ApplicationMenu
    {
        get
        {
            return _appMenu;
        }
        set
        {
            _appMenu = value;
        }
    }

    [Category("Layout")]
    [DefaultValue(30)]
    public int TabHeight
    {
        get
        {
            return _tabHeight;
        }
        set
        {
            _tabHeight = Math.Clamp(value, 18, 80);
            UpdateHeight();
        }
    }

    [Category("Layout")]
    [DefaultValue(98)]
    public int PanelHeight
    {
        get
        {
            return _panelHeight;
        }
        set
        {
            _panelHeight = Math.Clamp(value, 40, 300);
            UpdateHeight();
        }
    }

    [Category("Appearance")]
    [DefaultValue(RibbonTabStyle.Classic)]
    public RibbonTabStyle TabStyle
    {
        get
        {
            return _tabStyle;
        }
        set
        {
            _tabStyle = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color ApplicationButtonColor
    {
        get
        {
            return _appBack;
        }
        set
        {
            _appBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color ApplicationButtonForeColor
    {
        get
        {
            return _appFore;
        }
        set
        {
            _appFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TabStripColor
    {
        get
        {
            return _tabStripBack;
        }
        set
        {
            _tabStripBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color PanelColor
    {
        get
        {
            return _panelBack;
        }
        set
        {
            _panelBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TabForeColor
    {
        get
        {
            return _tabFore;
        }
        set
        {
            _tabFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color SelectedTabForeColor
    {
        get
        {
            return _selTabFore;
        }
        set
        {
            _selTabFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color GroupCaptionColor
    {
        get
        {
            return _caption;
        }
        set
        {
            _caption = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color GroupSeparatorColor
    {
        get
        {
            return _separator;
        }
        set
        {
            _separator = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color BorderColor
    {
        get
        {
            return _border;
        }
        set
        {
            _border = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TabIndicatorColor
    {
        get
        {
            return _indicator;
        }
        set
        {
            _indicator = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Description("Item background per state (Pressed is also used for checked items).")]
    public StateColors ItemColors => _itemColors;

    [Browsable(false)]
    public IEnumerable<XRibbonItem> QuickAccessItems => from i in Pages
        .SelectMany((XRibbonPage p) => p.Groups)
        .SelectMany((XRibbonGroup g) => g.Items)
                                                        where i.ShowInQuickAccessToolbar
                                                            && i.Visible
                                                            && i.Style != RibbonItemStyle.Separator
                                                            && !(i is XRibbonEditItem)
                                                        select i;

    [DefaultValue(DockStyle.Top)]
    public override DockStyle Dock
    {
        get
        {
            return base.Dock;
        }
        set
        {
            base.Dock = value;
        }
    }

    protected override Size DefaultSize => new Size(600, 128);

    internal int PanelHeightPx => S(_panelHeight);

    [Category("Application Button")]
    [DefaultValue(null)]
    public XBackstageView? Backstage
    {
        get
        {
            return _backstage;
        }
        set
        {
            if (_backstage != value)
            {
                if (_backstage != null)
                {
                    _backstage.Closed -= Backstage_Closed;
                }

                _backstage = value;
                if (_backstage != null)
                {
                    _backstage.Closed += Backstage_Closed;
                }
            }
        }
    }

    [Browsable(false)]
    public bool IsBackstageOpen => _backstage?.IsOpen ?? false;

    private bool QatInTabStrip => !(FindForm() is XRibbonForm);

    private int ComputedHeight => S(_tabHeight) + ((!_minimized) ? S(_panelHeight) : 0);

    [Category("Layout")]
    [DefaultValue(true)]
    [Description("Shrink groups as the ribbon narrows: large → small → icons → a single button that opens the group.")]
    public bool AdaptiveLayout
    {
        get
        {
            return _adaptive;
        }
        set
        {
            _adaptive = value;
            LayoutRibbon();
            Invalidate();
        }
    }

    private int CaptionH => S(22);

    private int ContentTop => _panelRect.Top + S(4);

    private int ContentH => _panelRect.Height - CaptionH - S(6);

    private XToolTip Tip => _tip ?? (_tip = new XToolTip());

    [Category("Behavior")]
    [DefaultValue(true)]
    [Description("A small \u02c4 button at the right of the panel collapses the ribbon to its tabs (double-click a tab, Ctrl+F1 or the ribbon menu work too).")]
    public bool ShowCollapseButton
    {
        get
        {
            return _showCollapse;
        }
        set
        {
            _showCollapse = value;
            LayoutRibbon();
            Invalidate();
        }
    }

    [Category("Behavior")]
    [DefaultValue(true)]
    [Description("Right-click → Customize the ribbon… lets users rename, hide and reorder tabs and groups and pick Quick Access Toolbar commands.")]
    public bool AllowCustomization { get; set; } = true;

    [Category("Behavior")]
    [DefaultValue(false)]
    [Description("A \"Tell me\" box in the tab strip that finds any ribbon command by name (Alt+Q).")]
    public bool ShowSearch
    {
        get
        {
            return _showSearch;
        }
        set
        {
            _showSearch = value;
            LayoutRibbon();
            Invalidate();
        }
    }

    [Category("Appearance")]
    [DefaultValue("Tell me what you want to do")]
    [Localizable(true)]
    public string SearchPlaceholder
    {
        get
        {
            return _searchPlaceholder;
        }
        set
        {
            _searchPlaceholder = value ?? "";
            if (_searchBox != null)
            {
                _searchBox.PlaceholderText = _searchPlaceholder;
            }

            Invalidate();
        }
    }

    [Category("Layout")]
    [DefaultValue(230)]
    public int SearchWidth
    {
        get
        {
            return _searchWidth;
        }
        set
        {
            _searchWidth = Math.Clamp(value, 100, 500);
            LayoutRibbon();
            Invalidate();
        }
    }

    [Browsable(false)]
    public XRibbonGallery? OpenGallery
 { get; private set; }

    [Category("Behavior")]
    [DefaultValue(true)]
    [Description("Press and release Alt (or F10) to show key tips for keyboard access.")]
    public bool EnableKeyTips
    {
        get
        {
            return _keyTipsEnabled;
        }
        set
        {
            _keyTipsEnabled = value;
            if (!value)
            {
                ExitKeyTips();
            }
        }
    }

    [Category("Application Button")]
    [DefaultValue("F")]
    public string ApplicationKeyTip
    {
        get
        {
            return _appKeyTip;
        }
        set
        {
            _appKeyTip = (value ?? "").ToUpperInvariant();
        }
    }

    [Browsable(false)]
    public bool IsShowingKeyTips => _inKeyTips;

    [Browsable(false)]
    public IReadOnlyList<(string Key, object Element)> CurrentKeyTips => (from t in _tips
                                                                          where t.Key.StartsWith(_ktPrefix, StringComparison.Ordinal)
                                                                          select (Key: t.Key, Element: t.Element)).ToList();

    public event EventHandler? SelectedPageChanged;

    public event EventHandler? ApplicationButtonClick;

    public event EventHandler<RibbonItemEventArgs>? ItemClick;

    public event EventHandler? MinimizedChanged;

    internal event EventHandler? QuickAccessChanged;

    public event EventHandler? BackstageOpened;

    public event EventHandler? BackstageClosed;

    public XRibbon()
    {
        Pages = new RibbonCollection<XRibbonPage>((XRibbonPage p) =>
        {
            p._ribbon = this;
        }, (XRibbonPage p) =>
        {
            if (p._ribbon == this)
            {
                p._ribbon = null;
            }
        }, OnModelChanged);
        _itemColors = NewColors();
        Dock = DockStyle.Top;
        SetStyle(ControlStyles.Selectable, value: false);
    }

    private bool ShouldSerializeItemColors()
    {
        return _itemColors.IsCustomized;
    }

    private void ResetItemColors()
    {
        _itemColors.Reset();
    }

    private bool ShouldSerializeApplicationButtonColor()
    {
        return !_appBack.IsEmpty;
    }

    private bool ShouldSerializeApplicationButtonForeColor()
    {
        return !_appFore.IsEmpty;
    }

    private bool ShouldSerializeTabStripColor()
    {
        return !_tabStripBack.IsEmpty;
    }

    private bool ShouldSerializePanelColor()
    {
        return !_panelBack.IsEmpty;
    }

    private bool ShouldSerializeTabForeColor()
    {
        return !_tabFore.IsEmpty;
    }

    private bool ShouldSerializeSelectedTabForeColor()
    {
        return !_selTabFore.IsEmpty;
    }

    private bool ShouldSerializeGroupCaptionColor()
    {
        return !_caption.IsEmpty;
    }

    private bool ShouldSerializeGroupSeparatorColor()
    {
        return !_separator.IsEmpty;
    }

    private bool ShouldSerializeBorderColor()
    {
        return !_border.IsEmpty;
    }

    private bool ShouldSerializeTabIndicatorColor()
    {
        return !_indicator.IsEmpty;
    }

    private void ResetApplicationButtonColor()
    {
        ApplicationButtonColor = Color.Empty;
    }

    private void ResetApplicationButtonForeColor()
    {
        ApplicationButtonForeColor = Color.Empty;
    }

    private void ResetTabStripColor()
    {
        TabStripColor = Color.Empty;
    }

    private void ResetPanelColor()
    {
        PanelColor = Color.Empty;
    }

    private void ResetTabForeColor()
    {
        TabForeColor = Color.Empty;
    }

    private void ResetSelectedTabForeColor()
    {
        SelectedTabForeColor = Color.Empty;
    }

    private void ResetGroupCaptionColor()
    {
        GroupCaptionColor = Color.Empty;
    }

    private void ResetGroupSeparatorColor()
    {
        GroupSeparatorColor = Color.Empty;
    }

    private void ResetBorderColor()
    {
        BorderColor = Color.Empty;
    }

    private void ResetTabIndicatorColor()
    {
        TabIndicatorColor = Color.Empty;
    }

    public void ShowBackstage()
    {
        if (_backstage != null)
        {
            Form form = FindForm();
            if (form != null && !DesignMode)
            {
                ExitKeyTips();
                int y = form.PointToClient(PointToScreen(Point.Empty)).Y;
                _backstage.Open(form, Math.Max(0, y));
                BackstageOpened?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public void HideBackstage()
    {
        _backstage?.Close();
    }

    private void Backstage_Closed(object? sender, EventArgs e)
    {
        BackstageClosed?.Invoke(this, EventArgs.Empty);
    }

    public XRibbonPage AddPage(string text)
    {
        XRibbonPage xRibbonPage = new XRibbonPage(text);
        Pages.Add(xRibbonPage);
        return xRibbonPage;
    }

    internal void OnModelChanged()
    {
        if (_selected != null && (!Pages.Contains(_selected) || !_selected.Visible))
        {
            _selected = null;
        }

        if (_selected == null)
        {
            _selected = Pages.FirstOrDefault((XRibbonPage p) => p.Visible);
        }

        LayoutRibbon();
        Invalidate();
        QuickAccessChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void OnQuickAccessChanged()
    {
        QuickAccessChanged?.Invoke(this, EventArgs.Empty);
        LayoutRibbon();
        Invalidate();
    }

    internal void RaiseItemClick(XRibbonItem item)
    {
        ItemClick?.Invoke(this, new RibbonItemEventArgs(item));
    }

    private void UpdateHeight()
    {
        if (Height != ComputedHeight)
        {
            Height = ComputedHeight;
        }

        LayoutRibbon();
        Invalidate();
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        base.SetBoundsCore(x, y, width, ComputedHeight, specified);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutRibbon();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        LayoutRibbon();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateHeight();
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        LayoutRibbon();
    }

    public int GetGroupStage(XRibbonGroup group)
    {
        int value;
        return _stages.TryGetValue(group, out value) ? value : 0;
    }

    private void LayoutRibbon()
    {
        _tabRects.Clear();
        _groupRects.Clear();
        _itemRects.Clear();
        _qatRects.Clear();
        _collapsedRects.Clear();
        _modes.Clear();
        _stages.Clear();
        int num = S(_tabHeight);
        int num2 = 0;
        using Graphics graphics = CreateGraphics();
        TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        _appRect = Rectangle.Empty;
        if (_showApp)
        {
            int num3 = TextRenderer.MeasureText(graphics, _appText, Font, Size.Empty, flags).Width + S(30);
            _appRect = new Rectangle(0, 0, num3, num);
            num2 = num3 + S(4);
        }

        foreach (XRibbonPage page in Pages)
        {
            if (page.Visible)
            {
                int num4 = TextRenderer.MeasureText(graphics, page.Text, Font, Size.Empty, flags).Width + S(24);
                _tabRects.Add((page, new Rectangle(num2, 0, num4, num)));
                num2 += num4;
            }
        }

        if (QatInTabStrip)
        {
            int num5 = Width - S(6);
            foreach (XRibbonItem item3 in QuickAccessItems.Reverse())
            {
                int num6 = S(26);
                num5 -= num6;
                _qatRects.Add((item3, new Rectangle(num5, (num - num6) / 2, num6, num6)));
            }
        }

        _panelRect = (_minimized ? Rectangle.Empty : new Rectangle(0, num, Width, S(_panelHeight)));
        LayoutSearch();
        LayoutCollapseButton();
        if (_selected == null || _minimized)
        {
            SyncEditors();
            return;
        }

        List<XRibbonGroup> list = _selected.Groups.Where((XRibbonGroup gr) => gr.Visible).ToList();
        foreach (XRibbonGroup item4 in list)
        {
            _stages[item4] = 0;
        }

        if (_adaptive && !DesignMode)
        {
            Fit(graphics, list);
        }

        int num7 = S(4);
        foreach (XRibbonGroup item5 in list)
        {
            int width = LayoutGroup(graphics, item5, _stages[item5], num7, ContentTop, ContentH, _itemRects, _modes);
            Rectangle item = new Rectangle(num7, _panelRect.Top, width, _panelRect.Height);
            if (_stages[item5] == 3)
            {
                if (!_collapsedKeys.TryGetValue(item5, out CollapsedGroup value))
                {
                    value = (_collapsedKeys[item5] = new CollapsedGroup(item5));
                }

                _collapsedRects.Add((value, Rectangle.Inflate(
                    new Rectangle(item.Left, item.Top + S(4), item.Width, item.Height - S(8)),
                    -S(2),
                    0)));
                _groupRects.Add((item5, item, Rectangle.Empty));
            }
            else
            {
                Rectangle item2 = (item5.ShowDialogLauncher
                    ? new Rectangle(item.Right - S(18), item.Bottom - CaptionH + S(3), S(14), S(14))
                    : Rectangle.Empty);
                _groupRects.Add((item5, item, item2));
            }

            num7 = item.Right + S(1);
        }

        SyncEditors();
    }

    private void Fit(Graphics g, List<XRibbonGroup> groups)
    {
        int num = Width - S(8);
        Dictionary<XRibbonGroup, int> widths = groups.ToDictionary(
            (XRibbonGroup gr) => gr,
            (XRibbonGroup gr) => LayoutGroup(g, gr, 0, 0, 0, ContentH, null, null));
        if (Total() <= num)
        {
            return;
        }

        List<(XRibbonGroup, int, int)> list = (from s in groups.Select((
            XRibbonGroup gr,
            int i) => (gr: gr, i: i)).SelectMany(((XRibbonGroup gr, int i) x) => from stage in Enumerable.Range(1, 3)
                                                                                                                                                              select (gr: x.gr, i: x.i, stage: stage))
                                               orderby s.stage - s.gr.ReducePriority, s.gr.ReducePriority descending, s.i descending, s.stage
                                               select s).ToList();
        foreach (var (xRibbonGroup, _, num2) in list)
        {
            if (Total() <= num)
            {
                break;
            }

            if (_stages[xRibbonGroup] < num2 && (num2 != 3 || xRibbonGroup.AllowCollapse))
            {
                int num3 = LayoutGroup(g, xRibbonGroup, num2, 0, 0, ContentH, null, null);
                if (num3 >= widths[xRibbonGroup] && num2 < 3)
                {
                    _stages[xRibbonGroup] = num2;
                    continue;
                }

                _stages[xRibbonGroup] = num2;
                widths[xRibbonGroup] = num3;
            }
        }

        int Total()
        {
            return widths.Values.Sum() + groups.Count * S(1);
        }
    }

    internal int LayoutGroup(
        Graphics g,
        XRibbonGroup grp,
        int stage,
        int gx,
        int top,
        int contentH,
        List<(XRibbonItem Item, Rectangle Bounds)>? items,
        Dictionary<XRibbonItem, ItemMode>? modes,
        bool galleriesAsButtons = false)
    {
        TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        if (stage >= 3)
        {
            return CollapsedWidth(g, grp);
        }

        int num = gx + S(4);
        int ix = num;
        int num2 = items?.Count ?? 0;
        List<(XRibbonItem Item, ItemMode Mode)> column = new List<(XRibbonItem, ItemMode)>();
        foreach (XRibbonItem item3 in grp.Items)
        {
            if (!item3.Visible)
            {
                continue;
            }

            if (item3.Style == RibbonItemStyle.Separator)
            {
                Flush();
                items?.Add((item3, new Rectangle(ix, top, S(9), contentH)));
                ix += S(9);
                continue;
            }

            if (item3 is XRibbonGallery g2 && !galleriesAsButtons)
            {
                Flush();
                int num3 = GalleryWidth(g2, GalleryColumns(g2, stage));
                items?.Add((item3, new Rectangle(ix, top + S(2), num3, contentH - S(4))));
                if (modes != null)
                {
                    modes[item3] = ItemMode.Gallery;
                }

                ix += num3 + S(4);
                continue;
            }

            ItemMode itemMode = (((item3.Size != RibbonItemSize.Large || (stage >= 1 && item3.AllowReduce)) && !(item3 is XRibbonGallery))
                ? ItemMode.Small
                : ItemMode.Large);
            if (itemMode == ItemMode.Small && stage >= 2 && item3.HasIcon && item3.Style != RibbonItemStyle.CheckBox)
            {
                itemMode = ItemMode.IconOnly;
            }

            if (itemMode == ItemMode.Large)
            {
                Flush();
                int num4 = MeasureLarge(g, item3);
                items?.Add((item3, new Rectangle(ix, top, num4, contentH)));
                if (modes != null)
                {
                    modes[item3] = ItemMode.Large;
                }

                ix += num4 + S(2);
            }
            else
            {
                column.Add((item3, itemMode));
                if (column.Count == 3)
                {
                    Flush();
                }
            }
        }

        Flush();
        int val = TextRenderer.MeasureText(g, grp.Text, Font, Size.Empty, flags).Width + S(16) + (grp.ShowDialogLauncher ? S(18) : 0);
        int num5 = ix - gx + S(2);
        int num6 = Math.Max(num5, val);
        if (items != null && num6 > num5)
        {
            int x = (num6 - num5) / 2;
            for (int i = num2; i < items.Count; i++)
            {
                var (item, item2) = items[i];
                item2.Offset(x, 0);
                items[i] = (item, item2);
            }
        }

        return num6;
        void Flush()
        {
            if (column.Count != 0)
            {
                int num7 = column.Max(((XRibbonItem Item, ItemMode Mode) c) =>
                {
                    int result = ((c.Item is XRibbonEditItem e)
                        ? EditItemWidth(g, e, c.Mode)
                        : ((c.Mode == ItemMode.IconOnly) ? S(28) : MeasureSmall(g, c.Item)));
                    return result;
                });
                int num8 = contentH / 3;
                for (int num9 = 0; num9 < column.Count; num9++)
                {
                    items?.Add((column[num9].Item, new Rectangle(ix, top + num9 * num8, num7, num8)));
                    if (modes != null)
                    {
                        modes[column[num9].Item] = column[num9].Mode;
                    }
                }

                ix += num7 + S(2);
                column.Clear();
            }
        }
    }

    private int CollapsedWidth(Graphics g, XRibbonGroup grp)
    {
        (string l1, string l2) tuple = SplitLarge(g, grp.Text);
        string item = tuple.l1;
        string item2 = tuple.l2;
        int width = TextRenderer.MeasureText(g, item, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        int val = TextRenderer.MeasureText(g, item2, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(12);
        return Math.Max(S(52), Math.Max(width, val) + S(16));
    }

    internal static Image? GroupImage(XRibbonGroup grp, int px = 32)
    {
        return grp.Image ?? ((GlyphPainter.Resolve(grp.Glyph).Length > 0)
            ? XIcons.GetImage(grp.Glyph, px, ThemeManager.Current.Text)
            : null) ?? grp.Items.Select((XRibbonItem i) => i.LargeIcon(px)).FirstOrDefault((Image i) => i != null);
    }

    private int MeasureSmall(Graphics g, XRibbonItem i)
    {
        int num = S(6) + S(16) + S(6) + TextRenderer.MeasureText(g, i.Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(8);
        if (IsDropDown(i))
        {
            num += S(12);
        }

        return num;
    }

    private static bool IsDropDown(XRibbonItem i)
    {
        RibbonItemStyle style = i.Style;
        return style == RibbonItemStyle.DropDown || style == RibbonItemStyle.SplitButton || i is XRibbonGallery;
    }

    private (string l1, string l2) SplitLarge(Graphics g, string text)
    {
        if (!text.Contains(' ') || TextRenderer.MeasureText(g, text, Font, Size.Empty, TextFormatFlags.NoPadding).Width <= S(46))
        {
            return (l1: text, l2: "");
        }

        int num = -1;
        int num2 = int.MaxValue;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == ' ')
            {
                int num3 = Math.Abs(text.Length - 2 * i);
                if (num3 < num2)
                {
                    num = i;
                    num2 = num3;
                }
            }
        }

        return (l1: text.Substring(0, num), l2: text.Substring(num + 1));
    }

    private int MeasureLarge(Graphics g, XRibbonItem i)
    {
        (string l1, string l2) tuple = SplitLarge(g, i.Text);
        string item = tuple.l1;
        string item2 = tuple.l2;
        int width = TextRenderer.MeasureText(g, item, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        int val = TextRenderer.MeasureText(g, item2, Font, Size.Empty, TextFormatFlags.NoPadding).Width + (IsDropDown(i) ? S(12) : 0);
        return Math.Max(S(44), Math.Max(width, val) + S(12));
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        int height = S(_tabHeight);
        Color color = _tabStripBack.Or(theme.RibbonTabStripBack);
        Color color2 = _panelBack.Or(theme.RibbonBack);
        Color color3 = _border.Or(theme.RibbonGroupSeparator);
        using (SolidBrush brush = new SolidBrush(color))
        {
            graphics.FillRectangle(brush, 0, 0, Width, height);
        }

        if (!_appRect.IsEmpty)
        {
            Color color4 = _appBack.Or(theme.RibbonAppButton);
            if (object.Equals(_hover, "app"))
            {
                color4 = ColorUtil.Lighten(color4, 0.1f);
            }

            if (object.Equals(_pressed, "app"))
            {
                color4 = ColorUtil.Darken(color4, 0.1f);
            }

            Painter.FillShape(
                graphics,
                color4,
                theme.AccentGradientEnd.IsEmpty ? Color.Empty : theme.AccentGradientEnd,
                0f,
                new RectangleF(_appRect.X, _appRect.Y, _appRect.Width, _appRect.Height),
                0f,
                CornerShape);
            TextRenderer.DrawText(
                graphics,
                _appText,
                Font,
                _appRect,
                _appFore.Or(theme.RibbonAppButtonText),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
        }

        if (!_panelRect.IsEmpty)
        {
            using SolidBrush brush2 = new SolidBrush(color2);
            graphics.FillRectangle(brush2, _panelRect);
            using Pen pen = new Pen(color3);
            graphics.DrawLine(pen, 0, _panelRect.Top, Width, _panelRect.Top);
            graphics.DrawLine(pen, 0, _panelRect.Bottom - 1, Width, _panelRect.Bottom - 1);
        }

        foreach (var (page, r) in _tabRects)
        {
            PaintTab(graphics, page, r, color2, color3);
        }

        foreach (var (item, r2) in _qatRects)
        {
            PaintItemBackground(graphics, item, r2, _hover, _pressed);
        }

        foreach (var (item2, r3) in _qatRects)
        {
            PaintSmallContent(graphics, item2, r3, iconOnly: true);
        }

        if (!_minimized)
        {
            Color captionColor = _caption.Or(theme.RibbonGroupCaption);
            Color color5 = _separator.Or(theme.RibbonGroupSeparator);
            foreach (var (xRibbonGroup, r4, launcher) in _groupRects)
            {
                using (Pen pen2 = new Pen(color5))
                {
                    graphics.DrawLine(pen2, r4.Right, r4.Top + S(6), r4.Right, r4.Bottom - S(6));
                }

                if (GetGroupStage(xRibbonGroup) != 3)
                {
                    PaintGroupCaption(graphics, xRibbonGroup, r4, launcher, captionColor, _hover == xRibbonGroup);
                }
            }

            foreach (var (cg, r5) in _collapsedRects)
            {
                PaintCollapsedGroup(graphics, cg, r5);
            }

            foreach (var (xRibbonItem, r6) in _itemRects)
            {
                PaintItem(
                    graphics,
                    xRibbonItem,
                    r6,
                    _modes.TryGetValue(xRibbonItem, out var value) ? value : ItemMode.Large,
                    _hover,
                    _pressed,
                    color5);
            }
        }

        PaintSearchStandIn(graphics);
        PaintCollapseButton(graphics);
        PaintKeyTips(graphics);
    }

    internal void PaintGroupCaption(Graphics g, XRibbonGroup grp, Rectangle r, Rectangle launcher, Color captionColor, bool launcherHot)
    {
        XTheme theme = XControl.Theme;
        Rectangle bounds = new Rectangle(r.Left, r.Bottom - CaptionH - S(2), r.Width - ((!launcher.IsEmpty) ? S(16) : 0), CaptionH);
        TextRenderer.DrawText(
            g,
            grp.Text,
            Font,
            bounds,
            captionColor,
            TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
        if (launcher.IsEmpty)
        {
            return;
        }

        if (launcherHot)
        {
            Painter.FillShape(
                g,
                _itemColors.Get(VisualState.Hover, theme.SurfaceHover, theme.SurfaceHover, theme.SurfacePressed, theme.SurfaceAlt),
                launcher,
                S(3f),
                CornerShape);
        }

        using Pen pen = new Pen(captionColor, 1f);
        int num = launcher.Left + S(3);
        int num2 = launcher.Top + S(3);
        int num3 = launcher.Width - S(6);
        g.DrawLine(pen, num, num2, num + num3, num2 + num3);
        g.DrawLine(pen, num + num3, num2 + num3, num + num3 - S(4), num2 + num3);
        g.DrawLine(pen, num + num3, num2 + num3, num + num3, num2 + num3 - S(4));
    }

    private void PaintCollapsedGroup(Graphics g, CollapsedGroup cg, Rectangle r)
    {
        XTheme theme = XControl.Theme;
        bool flag = _hover == cg;
        if (_openGroupPopup == cg.Group || _pressed == cg)
        {
            Painter.FillShape(
                g,
                _itemColors.Get(VisualState.Pressed, theme.SurfacePressed, theme.SurfaceHover, theme.SurfacePressed, theme.SurfaceAlt),
                r,
                S(4f),
                CornerShape);
        }
        else if (flag)
        {
            Painter.FillShape(
                g,
                _itemColors.Get(VisualState.Hover, theme.SurfaceHover, theme.SurfaceHover, theme.SurfacePressed, theme.SurfaceAlt),
                r,
                S(4f),
                CornerShape);
        }

        int num = S(32);
        Rectangle r2 = new Rectangle(r.Left + (r.Width - num) / 2, r.Top + S(6), num, num);
        Image image = GroupImage(cg.Group, r2.Width);
        if (image != null)
        {
            Painter.DrawImage(g, image, r2, enabled: true);
        }
        else
        {
            using Pen pen = new Pen(theme.TextMuted, S(1.5f));
            g.DrawRectangle(pen, r2.X + S(6), r2.Y + S(6), num - S(12), num - S(12));
        }

        (string l1, string l2) tuple = SplitLarge(g, cg.Group.Text);
        string item = tuple.l1;
        string item2 = tuple.l2;
        int num2 = r2.Bottom + S(4);
        int height = Font.Height;
        TextRenderer.DrawText(
            g,
            item,
            Font,
            new Rectangle(r.Left, num2, r.Width, height),
            theme.Text,
            TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        int num3 = ((item2.Length != 0) ? TextRenderer.MeasureText(g, item2, Font, Size.Empty, TextFormatFlags.NoPadding).Width : 0);
        int num4 = r.Left + (r.Width - num3 - S(12)) / 2;
        if (item2.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                item2,
                Font,
                new Point(num4, num2 + height),
                theme.Text,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        Painter.Chevron(
            g,
            theme.Text,
            new RectangleF(num4 + num3 + S(2), num2 + height, S(10), height),
            S(7f),
            ArrowDirection.Down,
            S(1.2f));
    }

    internal void PaintItem(Graphics g, XRibbonItem item, Rectangle r, ItemMode mode, object? hover, object? pressed, Color sepColor)
    {
        if (item.Style == RibbonItemStyle.Separator)
        {
            using (Pen pen = new Pen(sepColor))
            {
                g.DrawLine(pen, r.Left + r.Width / 2, r.Top + S(4), r.Left + r.Width / 2, r.Bottom - S(4));
                return;
            }
        }

        if (mode == ItemMode.Gallery && item is XRibbonGallery gal)
        {
            PaintGallery(g, gal, r);
            return;
        }

        if (item is XRibbonEditItem e)
        {
            PaintEditItem(g, e, r, mode);
            return;
        }

        if (item.Style == RibbonItemStyle.SplitButton && mode != ItemMode.IconOnly)
        {
            PaintSplitBackground(g, item, r, mode, hover, pressed);
        }
        else
        {
            PaintItemBackground(g, item, r, hover, pressed);
        }

        if (mode == ItemMode.Large)
        {
            PaintLargeContent(g, item, r);
        }
        else
        {
            PaintSmallContent(g, item, r, mode == ItemMode.IconOnly);
        }
    }

    private void PaintTab(Graphics g, XRibbonPage page, Rectangle r, Color panelBack, Color border)
    {
        XTheme theme = XControl.Theme;
        bool flag = page == _selected && !_minimized;
        bool flag2 = _hover == page;
        Color foreColor = (flag
            ? _selTabFore.Or((_tabStyle == RibbonTabStyle.Classic) ? theme.Text : theme.Accent)
            : _tabFore.Or(theme.Text));
        if (!page.ContextColor.IsEmpty)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(page.ContextColor, 60), new RectangleF(r.X, r.Y, r.Width, r.Height), 0f, CornerShape);
            Painter.FillShape(g, page.ContextColor, new RectangleF(r.X, r.Y, r.Width, S(3f)), 0f, CornerShape);
            if (!flag)
            {
                foreColor = page.ContextColor;
            }
        }

        if (_tabStyle == RibbonTabStyle.Classic)
        {
            if (flag)
            {
                Rectangle rect = new Rectangle(r.Left + S(2), r.Top + S(4), r.Width - S(4), r.Height - S(4) + 1);
                using SolidBrush brush = new SolidBrush(panelBack);
                g.FillRectangle(brush, rect);
                using Pen pen = new Pen(border);
                InlineArray4<Point> buffer = default;
                buffer[0] = new Point(rect.Left, rect.Bottom);
                buffer[1] = new Point(rect.Left, rect.Top);
                buffer[2] = new Point(rect.Right, rect.Top);
                buffer[3] = new Point(rect.Right, rect.Bottom);
                g.DrawLines(pen, buffer);
            }
            else if (flag2)
            {
                Painter.FillShape(
                    g,
                    ColorUtil.WithAlpha(theme.Text, 18),
                    new RectangleF(r.Left + S(2), r.Top + S(4), r.Width - S(4), r.Height - S(6)),
                    S(3f),
                    CornerShape);
            }
        }
        else
        {
            if (flag2 && !flag)
            {
                Painter.FillShape(
                    g,
                    ColorUtil.WithAlpha(theme.Text, 18),
                    new RectangleF(r.Left + S(2), r.Top + S(4), r.Width - S(4), r.Height - S(8)),
                    S(4f),
                    CornerShape);
            }

            if (flag)
            {
                Painter.FillShape(
                    g,
                    _indicator.Or(page.ContextColor.Or(theme.Accent)),
                    new RectangleF(r.Left + S(10), r.Bottom - S(4), r.Width - S(20), S(3f)),
                    S(1.5f),
                    CornerShape);
            }
        }

        TextRenderer.DrawText(
            g,
            page.Text,
            Font,
            new Rectangle(r.X, r.Y + S(2), r.Width, r.Height - S(2)),
            foreColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
    }

    private void PaintItemBackground(Graphics g, XRibbonItem item, Rectangle r, object? hoverEl, object? pressedEl)
    {
        XTheme theme = XControl.Theme;
        bool flag = hoverEl == item && item.Enabled;
        bool flag2 = flag && pressedEl == item;
        bool flag3 = item.Checked && item.Style == RibbonItemStyle.Toggle;
        Color color = Color.Empty;
        if (flag2)
        {
            color = _itemColors.Get(VisualState.Pressed, theme.SurfacePressed, theme.SurfaceHover, theme.SurfacePressed, theme.SurfaceAlt);
        }
        else if (flag3)
        {
            color = _itemColors.Pressed.Or(ColorUtil.WithAlpha(theme.Accent, 60));
        }
        else if (flag)
        {
            color = _itemColors.Get(VisualState.Hover, theme.SurfaceHover, theme.SurfaceHover, theme.SurfacePressed, theme.SurfaceAlt);
        }

        if (!color.IsEmpty)
        {
            Painter.FillShape(g, color, new RectangleF(r.X, r.Y, r.Width, r.Height), S(4f), CornerShape);
        }

        if (flag3)
        {
            Painter.DrawShape(
                g,
                ColorUtil.WithAlpha(theme.Accent, 160),
                S(1f),
                new RectangleF(r.X, r.Y, r.Width, r.Height),
                S(4f),
                CornerShape);
        }
    }

    private void PaintLargeContent(Graphics g, XRibbonItem item, Rectangle r)
    {
        XTheme theme = XControl.Theme;
        Color color = (item.Enabled ? theme.Text : theme.TextDisabled);
        int num = S(32);
        Image image = item.LargeIcon(num);
        Rectangle rectangle = new Rectangle(r.Left + (r.Width - num) / 2, r.Top + S(4), num, num);
        if (image != null)
        {
            Painter.DrawImage(g, image, rectangle, item.Enabled);
        }
        else if (item is XRibbonColorItem)
        {
            GlyphPainter.Draw(
                g,
                "E8D3",
                Rectangle.FromLTRB(rectangle.Left, rectangle.Top, rectangle.Right, rectangle.Bottom - S(6)),
                color,
                S(22));
        }

        if (item is XRibbonColorItem c)
        {
            PaintColorBar(g, c, rectangle);
        }

        (string l1, string l2) tuple = SplitLarge(g, item.Text);
        string item2 = tuple.l1;
        string item3 = tuple.l2;
        int height = Font.Height;
        int num2 = rectangle.Bottom + S(4);
        TextFormatFlags flags = TextFormatFlags.HorizontalCenter
            | TextFormatFlags.NoPrefix
            | TextFormatFlags.SingleLine
            | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(g, item2, Font, new Rectangle(r.Left, num2, r.Width, height), color, flags);
        bool flag = IsDropDown(item);
        if ((item3.Length > 0) | flag)
        {
            int num3 = ((item3.Length != 0) ? TextRenderer.MeasureText(g, item3, Font, Size.Empty, TextFormatFlags.NoPadding).Width : 0);
            int num4 = num3 + (flag ? S(12) : 0);
            int num5 = r.Left + (r.Width - num4) / 2;
            if (item3.Length > 0)
            {
                TextRenderer.DrawText(
                    g,
                    item3,
                    Font,
                    new Point(num5, num2 + height),
                    color,
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            if (flag)
            {
                Painter.Chevron(
                    g,
                    color,
                    new RectangleF(num5 + num3 + S(2), num2 + height, S(10), height),
                    S(7f),
                    ArrowDirection.Down,
                    S(1.2f));
            }
        }
    }

    private void PaintSmallContent(Graphics g, XRibbonItem item, Rectangle r, bool iconOnly)
    {
        XTheme theme = XControl.Theme;
        Color color = (item.Enabled ? theme.Text : theme.TextDisabled);
        int num = S(16);
        int x = (iconOnly ? (r.Left + (r.Width - num) / 2) : (r.Left + S(6)));
        Rectangle rectangle = new Rectangle(x, r.Top + (r.Height - num) / 2, num, num);
        if (item.Style == RibbonItemStyle.CheckBox)
        {
            Painter.DrawShape(
                g,
                item.Checked ? theme.Accent : theme.Border,
                S(1f),
                new RectangleF(rectangle.X + S(1), rectangle.Y + S(1), num - S(2), num - S(2)),
                S(3f),
                CornerShape);
            if (item.Checked)
            {
                Painter.FillShape(
                    g,
                    theme.Accent,
                    new RectangleF(rectangle.X + S(1), rectangle.Y + S(1), num - S(2), num - S(2)),
                    S(3f),
                    CornerShape);
                using Pen pen = new Pen(theme.AccentText, S(1.6f));
                InlineArray3<PointF> buffer = default;
                buffer[0] = new PointF((float)rectangle.X + (float)num * 0.28f, (float)rectangle.Y + (float)num * 0.52f);
                buffer[1] = new PointF((float)rectangle.X + (float)num * 0.45f, (float)rectangle.Y + (float)num * 0.68f);
                buffer[2] = new PointF((float)rectangle.X + (float)num * 0.74f, (float)rectangle.Y + (float)num * 0.34f);
                g.DrawLines(pen, buffer);
            }
        }
        else
        {
            Image image = item.SmallIcon(num);
            if (image != null)
            {
                Painter.DrawImage(g, image, rectangle, item.Enabled);
            }
            else if (item is XRibbonColorItem)
            {
                GlyphPainter.Draw(
                    g,
                    "E8D3",
                    Rectangle.FromLTRB(rectangle.Left, rectangle.Top - S(2), rectangle.Right, rectangle.Bottom - S(3)),
                    color,
                    S(13));
            }
            else if (iconOnly)
            {
                TextRenderer.DrawText(
                    g,
                    (item.Text.Length > 0) ? item.Text.Substring(0, 1) : "?",
                    Font,
                    r,
                    color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        if (item is XRibbonColorItem c)
        {
            PaintColorBar(g, c, rectangle);
        }

        if (iconOnly)
        {
            if (IsDropDown(item))
            {
                Painter.Chevron(g, color, new RectangleF(r.Right - S(9), r.Bottom - S(10), S(8), S(8)), S(5f), ArrowDirection.Down, S(1f));
            }

            return;
        }

        int left = rectangle.Right + S(6);
        int num2 = r.Right - S(4);
        if (IsDropDown(item))
        {
            Painter.Chevron(g, color, new RectangleF(r.Right - S(14), r.Top, S(10), r.Height), S(7f), ArrowDirection.Down, S(1.2f));
            num2 -= S(12);
        }

        TextRenderer.DrawText(
            g,
            item.Text,
            Font,
            Rectangle.FromLTRB(left, r.Top, num2, r.Bottom),
            color,
            TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.NoPadding);
    }

    internal object? HitTestElement(Point p)
    {
        if (_appRect.Contains(p))
        {
            return "app";
        }

        if (_collapseRect.Contains(p))
        {
            return "collapse";
        }

        foreach (var (result, rectangle) in _tabRects)
        {
            if (rectangle.Contains(p))
            {
                return result;
            }
        }

        foreach (var (result2, rectangle2) in _qatRects)
        {
            if (rectangle2.Contains(p))
            {
                return result2;
            }
        }

        if (_minimized)
        {
            return null;
        }

        foreach (var (result3, rectangle3) in _collapsedRects)
        {
            if (rectangle3.Contains(p))
            {
                return result3;
            }
        }

        foreach (var (result4, _, rectangle4) in _groupRects)
        {
            if (rectangle4.Contains(p))
            {
                return result4;
            }
        }

        foreach (var (xRibbonItem, r) in _itemRects)
        {
            if (r.Contains(p) && xRibbonItem.Style != RibbonItemStyle.Separator)
            {
                ItemMode itemMode = (_modes.TryGetValue(xRibbonItem, out var value) ? value : ItemMode.Large);
                if (xRibbonItem.Style == RibbonItemStyle.SplitButton
                    && itemMode != ItemMode.IconOnly
                    && SplitArrowBounds(r, itemMode).Contains(p))
                {
                    return SplitKey(xRibbonItem);
                }

                return (xRibbonItem is XRibbonGallery gal && itemMode == ItemMode.Gallery) ? GalleryHit(gal, r, p) : xRibbonItem;
            }
        }

        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        object obj = HitTestElement(e.Location);
        if (object.Equals(obj, _hover))
        {
            return;
        }

        _hover = obj;
        Invalidate();
        UpdateGalleryPreview(obj);
        if (obj is GalleryPart)
        {
            GalleryPart part = (GalleryPart)obj;
            if (part.Kind == GalleryPartKind.Item)
            {
                RibbonGalleryItem item = part.Item;
                if (item != null)
                {
                    string text;
                    if (item.ToolTip.Length > 0)
                    {
                        text = item.ToolTip;
                    }
                    else
                    {
                        text = ((item.Description.Length > 0) ? (item.Caption + "\n" + item.Description) : item.Caption);
                    }

                    Rectangle item2 = _itemRects.First(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == part.Gallery).Bounds;
                    if (text.Length > 0)
                    {
                        Tip.ShowAt(text, this, new Point(e.X + S(12), item2.Bottom + S(4)));
                    }
                    else
                    {
                        _tip?.Hide(this);
                    }

                    return;
                }
            }
        }

        object obj2 = obj;
        if (1 == 0)
        {
        }

        string text2;
        if (obj2 is XRibbonItem xRibbonItem)
        {
            string toolTipText = xRibbonItem.ToolTipText;
            if (toolTipText != null)
            {
                int length = toolTipText.Length;
                if (length > 0)
                {
                    XRibbonItem xRibbonItem2 = xRibbonItem;
                    text2 = xRibbonItem2.ToolTipText;
                    goto IL_01d3;
                }
            }

            string text3 = xRibbonItem.Text;
            if (text3 != null)
            {
                int length2 = text3.Length;
                if (length2 > 0)
                {
                    XRibbonItem xRibbonItem3 = xRibbonItem;
                    if (_modes.TryGetValue(xRibbonItem3, out var value) && value == ItemMode.IconOnly)
                    {
                        text2 = xRibbonItem3.Text;
                        goto IL_01d3;
                    }
                }
            }
        }

        text2 = null;
        goto IL_01d3;
    IL_01d3:
        if (1 == 0)
        {
        }

        string text4 = text2;
        if (text4 != null)
        {
            XRibbonItem item3 = obj as XRibbonItem;
            if (item3 != null)
            {
                Rectangle item4 = _itemRects.Concat(_qatRects).First(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == item3).Bounds;
                Tip.ShowAt(text4, this, new Point(item4.Left, item4.Bottom + S(4)));
                return;
            }
        }

        _tip?.Hide(this);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = (_pressed = null);
        _tip?.Hide(this);
        UpdateGalleryPreview(null);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        ExitKeyTips();
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        object obj = HitTestElement(e.Location);
        if (DesignMode)
        {
            DesignSelect(obj);
        }
        else if (obj is XRibbonPage selectedPage)
        {
            if (e.Clicks >= 2)
            {
                Minimized = !Minimized;
                return;
            }

            if (_minimized)
            {
                Minimized = false;
            }

            SelectedPage = selectedPage;
        }
        else
        {
            _pressed = obj;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right && !DesignMode)
        {
            ShowRibbonMenu(HitTestElement(e.Location), e.Location);
            return;
        }

        object pressed = _pressed;
        _pressed = null;
        Invalidate();
        if (pressed != null && !DesignMode && object.Equals(HitTestElement(e.Location), pressed))
        {
            _tip?.Hide(this);
            Activate(pressed);
        }
    }

    private void Activate(object element)
    {
        switch (element as string)
        {
            case null:
                if (!(element is XRibbonPage selectedPage))
                {
                    SplitPart splitPart = element as SplitPart;
                    if ((object)splitPart == null)
                    {
                        if (!(element is XRibbonEditItem xRibbonEditItem))
                        {
                            if (!(element is XRibbonGroup xRibbonGroup))
                            {
                                if (!(element is CollapsedGroup collapsedGroup))
                                {
                                    if (!(element is GalleryPart part))
                                    {
                                        if (!(element is XRibbonGallery gallery))
                                        {
                                            XRibbonItem xRibbonItem = element as XRibbonItem;
                                            if (xRibbonItem != null)
                                            {
                                                Rectangle item = _itemRects.Concat(_qatRects).FirstOrDefault(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == xRibbonItem).Bounds;
                                                if (xRibbonItem.Style == RibbonItemStyle.DropDown && xRibbonItem.DropDownMenu != null)
                                                {
                                                    xRibbonItem.DropDownMenu.Show(this, new Point(item.Left, item.Bottom));
                                                }

                                                xRibbonItem.PerformClick();
                                            }
                                        }
                                        else
                                        {
                                            ShowGalleryDropDown(gallery);
                                        }
                                    }
                                    else
                                    {
                                        ActivateGalleryPart(part);
                                    }
                                }
                                else
                                {
                                    ShowGroupPopup(collapsedGroup.Group);
                                }
                            }
                            else
                            {
                                xRibbonGroup.RaiseDialogLauncher();
                            }
                        }
                        else
                        {
                            xRibbonEditItem.FocusEditor();
                        }
                    }
                    else
                    {
                        ShowSplitDropDown(
                            splitPart.Item,
                            this,
                            _itemRects.Concat(_qatRects).FirstOrDefault(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == splitPart.Item).Bounds);
                    }
                }
                else
                {
                    if (_minimized)
                    {
                        Minimized = false;
                    }

                    SelectedPage = selectedPage;
                }

                break;
            case "app":
                ApplicationButtonClick?.Invoke(this, EventArgs.Empty);
                if (_backstage != null)
                {
                    ShowBackstage();
                }
                else
                {
                    _appMenu?.Show(this, new Point(_appRect.Left, _appRect.Bottom));
                }

                break;
            case "collapse":
                Minimized = !_minimized;
                break;
        }
    }

    public void ShowGroupPopup(XRibbonGroup group)
    {
        Rectangle item = _collapsedRects.FirstOrDefault(((CollapsedGroup Group, Rectangle Bounds) c) => c.Group.Group == group).Bounds;
        if (item.IsEmpty)
        {
            return;
        }

        _groupPopupHost?.Close();
        RibbonGroupPopup ribbonGroupPopup = new RibbonGroupPopup(this, group);
        XEditBase.PopupHost host = new XEditBase.PopupHost(ribbonGroupPopup);
        _openGroupPopup = group;
        _groupPopupHost = host;
        host.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            if (_groupPopupHost == host)
            {
                _groupPopupHost = null;
                _openGroupPopup = null;
                Invalidate();
            }

            SyncEditors();
            BeginInvoke(host.Dispose);
        };
        ribbonGroupPopup.CloseRequested += (object? _, EventArgs _) =>
        {
            host.Close();
        };
        host.Show(this, new Point(item.Left, _panelRect.Bottom - S(2)));
        Invalidate();
    }

    private void DesignSelect(object? hit)
    {
        if (hit is XRibbonPage selectedPage)
        {
            SelectedPage = selectedPage;
        }

        if (hit is IComponent component && GetService(typeof(ISelectionService)) is ISelectionService selectionService)
        {
            selectionService.SetSelectedComponents(new IComponent[1] { component }, SelectionTypes.Click);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tip?.Dispose();
        }

        base.Dispose(disposing);
    }

    private SplitPart SplitKey(XRibbonItem i)
    {
        SplitPart result;
        if (!_splitKeys.TryGetValue(i, out SplitPart value))
        {
            SplitPart splitPart = (_splitKeys[i] = new SplitPart(i));
            result = splitPart;
        }
        else
        {
            result = value;
        }

        return result;
    }

    private int EditItemWidth(Graphics g, XRibbonEditItem e, ItemMode mode)
    {
        int num = 0;
        if (e.ShowCaption)
        {
            bool hasIcon = e.HasIcon;
            num = ((mode != ItemMode.IconOnly)
                ? ((hasIcon ? S(26) : S(6)) + ((e.Text.Length > 0)
                    ? (TextRenderer.MeasureText(g, e.Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(6))
                    : 0))
                : (hasIcon ? S(26) : 0));
        }

        return num + S(e.EditWidth) + S(4);
    }

    internal Rectangle EditorBounds(XRibbonEditItem e, Rectangle r)
    {
        int num = Math.Min(r.Height - S(2), Math.Max(S(24), Font.Height + S(10)));
        return new Rectangle(r.Right - S(e.EditWidth) - S(2), r.Top + (r.Height - num) / 2, S(e.EditWidth), num);
    }

    private void PaintEditItem(Graphics g, XRibbonEditItem e, Rectangle r, ItemMode mode)
    {
        XTheme theme = XControl.Theme;
        Color color = (e.Enabled ? theme.Text : theme.TextDisabled);
        Rectangle rectangle = EditorBounds(e, r);
        if (e.ShowCaption)
        {
            int num = r.Left + S(4);
            Image image = e.SmallIcon(S(16));
            if (image != null)
            {
                Painter.DrawImage(g, image, new Rectangle(num, r.Top + (r.Height - S(16)) / 2, S(16), S(16)), e.Enabled);
                num += S(22);
            }

            if (mode != ItemMode.IconOnly && e.Text.Length > 0)
            {
                TextRenderer.DrawText(
                    g,
                    e.Text,
                    Font,
                    Rectangle.FromLTRB(num, r.Top, rectangle.Left - S(4), r.Bottom),
                    color,
                    TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPrefix
                        | TextFormatFlags.SingleLine
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.NoPadding);
            }
        }

        Control editor = e._editor;
        if (editor == null || !editor.Visible || e._editor.Parent != this)
        {
            Painter.FillShape(g, theme.InputBack, rectangle, S(4), CornerShape);
            Painter.DrawShape(g, theme.InputBorder, 1f, rectangle, S(4), CornerShape);
            bool flag = e is XRibbonComboBox || e is XRibbonSpinner;
            TextRenderer.DrawText(
                g,
                (e.DisplayValue.Length > 0) ? e.DisplayValue : ((e as XRibbonTextBox)?.PlaceholderText ?? ""),
                Font,
                Rectangle.FromLTRB(rectangle.Left + S(6), rectangle.Top, rectangle.Right - (flag ? S(20) : S(4)), rectangle.Bottom),
                (e.DisplayValue.Length > 0) ? color : theme.TextMuted,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
            if (e is XRibbonComboBox)
            {
                Painter.Chevron(
                    g,
                    color,
                    new RectangleF(rectangle.Right - S(18), rectangle.Top, S(14), rectangle.Height),
                    S(7f),
                    ArrowDirection.Down,
                    S(1.2f));
            }

            if (e is XRibbonSpinner)
            {
                Painter.Chevron(
                    g,
                    color,
                    new RectangleF(rectangle.Right - S(18), rectangle.Top + S(2), S(14), (float)rectangle.Height / 2f - (float)S(2)),
                    S(6f),
                    ArrowDirection.Up,
                    S(1.1f));
                Painter.Chevron(
                    g,
                    color,
                    new RectangleF(
                        rectangle.Right - S(18),
                        (float)rectangle.Top + (float)rectangle.Height / 2f,
                        S(14),
                        (float)rectangle.Height / 2f - (float)S(2)),
                    S(6f),
                    ArrowDirection.Down,
                    S(1.1f));
            }
        }
    }

    internal Rectangle SplitArrowBounds(Rectangle r, ItemMode mode)
    {
        return (mode == ItemMode.Large)
            ? Rectangle.FromLTRB(r.Left, r.Top + S(4) + S(32) + S(2), r.Right, r.Bottom)
            : Rectangle.FromLTRB(r.Right - S(14), r.Top, r.Right, r.Bottom);
    }

    private void PaintSplitBackground(Graphics g, XRibbonItem item, Rectangle r, ItemMode mode, object? hoverEl, object? pressedEl)
    {
        XTheme theme = XControl.Theme;
        bool flag = hoverEl == item;
        bool flag2 = hoverEl is SplitPart splitPart && splitPart.Item == item;
        if (!item.Enabled || (!flag && !flag2))
        {
            return;
        }

        Rectangle rectangle = SplitArrowBounds(r, mode);
        Rectangle rectangle2 = ((mode == ItemMode.Large)
            ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, rectangle.Top)
            : Rectangle.FromLTRB(r.Left, r.Top, rectangle.Left, r.Bottom));
        Color color = _itemColors.Get(VisualState.Hover, theme.SurfaceHover, theme.SurfaceHover, theme.SurfacePressed, theme.SurfaceAlt);
        Color color2 = _itemColors.Get(
            VisualState.Pressed,
            theme.SurfacePressed,
            theme.SurfaceHover,
            theme.SurfacePressed,
            theme.SurfaceAlt);
        Color color3 = ColorUtil.Blend(color, _panelBack.Or(theme.RibbonBack), 0.5f);
        bool flag3 = pressedEl != null && object.Equals(pressedEl, hoverEl);
        Graphics g2 = g;
        Color color4;
        if (flag)
        {
            color4 = (flag3 ? color2 : color);
        }
        else
        {
            color4 = color3;
        }

        Painter.FillShape(g2, color4, rectangle2, S(4f), CornerShape);
        Graphics g3 = g;
        Color color5;
        if (flag2)
        {
            color5 = (flag3 ? color2 : color);
        }
        else
        {
            color5 = color3;
        }

        Painter.FillShape(g3, color5, rectangle, S(4f), CornerShape);
        using Pen pen = new Pen(ColorUtil.Blend(color, theme.Text, 0.2f));
        if (mode == ItemMode.Large)
        {
            g.DrawLine(pen, r.Left + S(3), rectangle.Top, r.Right - S(3), rectangle.Top);
        }
        else
        {
            g.DrawLine(pen, rectangle.Left, r.Top + S(3), rectangle.Left, r.Bottom - S(3));
        }
    }

    private void PaintColorBar(Graphics g, XRibbonColorItem c, Rectangle icon)
    {
        Color selectedColor = c.SelectedColor;
        Rectangle rect = new Rectangle(
            icon.Left,
            icon.Bottom - Math.Max(S(3), icon.Height / 6),
            icon.Width,
            Math.Max(S(3), icon.Height / 6));
        if (selectedColor.IsEmpty)
        {
            using (Pen pen = new Pen(XControl.Theme.TextMuted))
            {
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                return;
            }
        }

        using SolidBrush brush = new SolidBrush(selectedColor);
        g.FillRectangle(brush, rect);
    }

    private void SyncEditors()
    {
        if (DesignMode)
        {
            return;
        }

        HashSet<XRibbonEditItem> hashSet = new HashSet<XRibbonEditItem>();
        foreach (var (xRibbonItem, itemRect) in _itemRects)
        {
            if (xRibbonItem is XRibbonEditItem xRibbonEditItem && xRibbonItem.Visible)
            {
                HostEditor(xRibbonEditItem, this, itemRect);
                hashSet.Add(xRibbonEditItem);
            }
        }

        foreach (XRibbonEditItem item in Pages
            .SelectMany((XRibbonPage p) => p.Groups)
            .SelectMany((XRibbonGroup gr) => gr.Items)
            .OfType<XRibbonEditItem>())
        {
            if (hashSet.Contains(item))
            {
                continue;
            }

            Control editor = item._editor;
            if (editor != null
                && !editor.IsDisposed
                && (_groupPopupHost == null || editor.Parent == this || editor.Parent == null || editor.Parent.IsDisposed))
            {
                if (editor.Parent != this)
                {
                    editor.Parent?.Controls.Remove(editor);
                    Controls.Add(editor);
                }

                editor.Visible = false;
            }
        }
    }

    internal void HostEditor(XRibbonEditItem e, Control host, Rectangle itemRect)
    {
        Control control = e._editor ?? (e._editor = e.CreateEditor());
        control.Font = Font;
        if (control is ComboBox comboBox)
        {
            int num = EditorBounds(e, itemRect).Height - S(6);
            if (comboBox.ItemHeight != num)
            {
                comboBox.ItemHeight = Math.Max(Font.Height, num);
            }
        }

        control.Enabled = e.Enabled;
        if (control.Parent != host)
        {
            control.Parent?.Controls.Remove(control);
            host.Controls.Add(control);
        }

        Rectangle rectangle = EditorBounds(e, itemRect);
        control.SetBounds(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
        control.Visible = true;
        control.BringToFront();
    }

    public void OpenDropDown(XRibbonItem item)
    {
        Rectangle item2 = _itemRects.Concat(_qatRects).FirstOrDefault(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == item).Bounds;
        if (!item2.IsEmpty)
        {
            if (item is XRibbonGallery gallery)
            {
                ShowGalleryDropDown(gallery);
            }
            else if (item is XRibbonColorItem || item.Style == RibbonItemStyle.SplitButton)
            {
                ShowSplitDropDown(item, this, item2);
            }
            else
            {
                item.DropDownMenu?.Show(this, new Point(item2.Left, item2.Bottom));
            }
        }
    }

    internal void ShowSplitDropDown(XRibbonItem item, Control anchor, Rectangle r)
    {
        XRibbonColorItem color = item as XRibbonColorItem;
        if (color != null)
        {
            RibbonColorPalette ribbonColorPalette = new RibbonColorPalette(color, Font);
            ToolStripDropDown host = (_colorHost = new XEditBase.PopupHost(ribbonColorPalette));
            ribbonColorPalette.Picked += (object? _, Color c) =>
            {
                host.Close();
                if (!(c == Color.Transparent))
                {
                    color.SelectedColor = c;
                    color.PerformClick();
                }
            };
            host.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
            {
                BeginInvoke(host.Dispose);
            };
            host.Show(anchor, new Point(r.Left, r.Bottom));
        }
        else
        {
            item.DropDownMenu?.Show(anchor, new Point(r.Left, r.Bottom));
        }
    }

    private void LayoutCollapseButton()
    {
        _collapseRect = Rectangle.Empty;
        if (_showCollapse)
        {
            int num = S(_tabHeight);
            _collapseRect = (_minimized
                ? new Rectangle((_searchRect.IsEmpty ? QatLeft() : _searchRect.Left) - S(30), (num - S(22)) / 2, S(22), S(22))
                : new Rectangle(Width - S(28), _panelRect.Bottom - S(24), S(22), S(20)));
        }
    }

    private int QatLeft()
    {
        return (_qatRects.Count > 0) ? (_qatRects.Min(((XRibbonItem Item, Rectangle Bounds) q) => q.Bounds.Left) - S(6)) : (Width - S(6));
    }

    private void PaintCollapseButton(Graphics g)
    {
        if (!_collapseRect.IsEmpty)
        {
            XTheme theme = XControl.Theme;
            if (object.Equals(_hover, "collapse"))
            {
                Painter.FillShape(
                    g,
                    _itemColors.Get(VisualState.Hover, theme.SurfaceHover, theme.SurfaceHover, theme.SurfacePressed, theme.SurfaceAlt),
                    _collapseRect,
                    S(4f),
                    CornerShape);
            }

            Painter.Chevron(g, theme.Text, _collapseRect, S(8f), (!_minimized) ? ArrowDirection.Up : ArrowDirection.Down, S(1.3f));
        }
    }

    private void ShowRibbonMenu(object? hit, Point p)
    {
        XContextMenuStrip menu = new XContextMenuStrip();
        if (1 == 0)
        {
        }

        XRibbonItem xRibbonItem2;
        if (hit is XRibbonItem xRibbonItem)
        {
            xRibbonItem2 = xRibbonItem;
        }
        else
        {
            xRibbonItem2 = ((!(hit is SplitPart splitPart)) ? null : splitPart.Item);
        }

        if (1 == 0)
        {
        }

        XRibbonItem item = xRibbonItem2;
        if (item != null && !(item is XRibbonEditItem) && item.Style != RibbonItemStyle.Separator)
        {
            bool inQat = item.ShowInQuickAccessToolbar;
            menu.Items.Add(new ToolStripMenuItem(inQat
                ? "Remove from Quick Access Toolbar"
                : "Add to Quick Access Toolbar", null, (object? _, EventArgs _) =>
            {
                item.ShowInQuickAccessToolbar = !inQat;
            }));
            menu.Items.Add(new ToolStripSeparator());
        }

        menu.Items.Add(new ToolStripMenuItem("Customize the ribbon…", null, (object? _, EventArgs _) =>
        {
            ShowCustomizeDialog();
        })
        {
            Enabled = AllowCustomization
        });
        menu.Items.Add(new ToolStripMenuItem(_minimized ? "Show the ribbon" : "Collapse the ribbon", null, (object? _, EventArgs _) =>
        {
            Minimized = !_minimized;
        })
        {
            ShortcutKeyDisplayString = "Ctrl+F1"
        });
        menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            BeginInvoke(menu.Dispose);
        };
        menu.Show(this, p);
    }

    private void LayoutSearch()
    {
        _searchRect = Rectangle.Empty;
        if (!_showSearch)
        {
            if (_searchBox != null)
            {
                _searchBox.Visible = false;
            }

            return;
        }

        int num = S(_tabHeight);
        int num2 = Math.Min(num - S(6), Math.Max(S(26), Font.Height + S(10)));
        int num3 = (QatInTabStrip ? QatLeft() : (Width - S(8)));
        int num4;
        if (_tabRects.Count <= 0)
        {
            num4 = S(80);
        }
        else
        {
            List<(XRibbonPage Page, Rectangle Bounds)> tabRects = _tabRects;
            num4 = tabRects[tabRects.Count - 1].Bounds.Right + S(12);
        }

        int num5 = num4;
        int num6 = Math.Min(S(_searchWidth), num3 - num5 - ((_showCollapse && _minimized) ? S(34) : 0));
        if (num6 < S(90))
        {
            if (_searchBox != null)
            {
                _searchBox.Visible = false;
            }

            return;
        }

        _searchRect = new Rectangle(num3 - num6, (num - num2) / 2, num6, num2);
        if (DesignMode)
        {
            return;
        }

        if (_searchBox == null)
        {
            _searchBox = new XTextBox
            {
                PlaceholderText = _searchPlaceholder,
                ShowClearButton = true
            };
            _searchBox.TextChanged += (object? _, EventArgs _) =>
            {
                UpdateSearchResults();
            };
            _searchBox.KeyDown += SearchKeyDown;
            _searchBox.LostFocus += (object? _, EventArgs _) =>
            {
                BeginInvoke(() =>
                {
                    if (_searchList != null && !_searchList.ContainsFocus)
                    {
                        XTextBox? searchBox = _searchBox;
                        if (searchBox == null || !searchBox.ContainsFocus)
                        {
                            CloseSearch(keepText: true);
                        }
                    }
                });
            };
            _searchBox.GotFocus += (object? _, EventArgs _) =>
            {
                if (_searchBox.Text.Length > 0)
                {
                    UpdateSearchResults();
                }
            };
            Controls.Add(_searchBox);
        }

        _searchBox.Font = Font;
        _searchBox.SetBounds(_searchRect.X, _searchRect.Y, _searchRect.Width, _searchRect.Height);
        _searchBox.Visible = true;
    }

    private void PaintSearchStandIn(Graphics g)
    {
        if (!_searchRect.IsEmpty)
        {
            XTextBox searchBox = _searchBox;
            if (searchBox == null || !searchBox.Visible)
            {
                XTheme theme = XControl.Theme;
                Painter.FillShape(g, theme.InputBack, _searchRect, S(4), CornerShape);
                Painter.DrawShape(g, theme.InputBorder, 1f, _searchRect, S(4), CornerShape);
                GlyphPainter.Draw(
                    g,
                    "E721",
                    new Rectangle(_searchRect.Left + S(4), _searchRect.Top, S(22), _searchRect.Height),
                    theme.TextMuted,
                    S(12));
                TextRenderer.DrawText(
                    g,
                    _searchPlaceholder,
                    Font,
                    Rectangle.FromLTRB(_searchRect.Left + S(28), _searchRect.Top, _searchRect.Right - S(4), _searchRect.Bottom),
                    theme.TextMuted,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
            }
        }
    }

    public void FocusSearch()
    {
        XTextBox searchBox = _searchBox;
        if (searchBox != null && searchBox.Visible)
        {
            searchBox.Focus();
        }
    }

    public List<XRibbonItem> FindCommands(string query, int max = 12)
    {
        query = query.Trim();
        if (query.Length == 0)
        {
            return new List<XRibbonItem>();
        }

        IEnumerable<(XRibbonItem, XRibbonGroup, XRibbonPage)> source = from x in Pages.SelectMany((XRibbonPage p) => p.Groups.SelectMany((XRibbonGroup gr) => gr.Items.Select((XRibbonItem i) => (Item: i, Group: gr, Page: p))))
                                                                       where x.Item.Style != RibbonItemStyle.Separator
                                                                           && x.Item.Text.Length > 0
                                                                           && x.Page.Visible
                                                                           && x.Group.Visible
                                                                           && x.Item.Visible
                                                                       select x;
        return (from x in (from x in source.Select(((XRibbonItem Item, XRibbonGroup Group, XRibbonPage Page) x) => (Item: x.Item, S: Score(x)))
                           where x.S < 99
                           orderby x.S, x.Item.Text.Length
                           select x).Take(max)
                select x.Item).ToList();
        int Score((XRibbonItem Item, XRibbonGroup Group, XRibbonPage Page) x)
        {
            StringComparison c = StringComparison.CurrentCultureIgnoreCase;
            if (x.Item.Text.StartsWith(query, c))
            {
                return 0;
            }

            if (x.Item.Text.Split(' ').Any((string w) => w.StartsWith(query, c)))
            {
                return 1;
            }

            if (x.Item.Text.Contains(query, c))
            {
                return 2;
            }

            if (x.Item.ToolTipText.Contains(query, c))
            {
                return 3;
            }

            if (x.Group.Text.Contains(query, c) || x.Page.Text.Contains(query, c))
            {
                return 4;
            }

            return 99;
        }
    }

    private void UpdateSearchResults()
    {
        XTextBox searchBox = _searchBox;
        if (searchBox == null)
        {
            return;
        }

        Form form = FindForm();
        if (form == null)
        {
            return;
        }

        List<XRibbonItem> list = FindCommands(searchBox.Text);
        if (list.Count == 0)
        {
            CloseSearch(keepText: true);
            return;
        }

        if (_searchList == null || _searchList.IsDisposed)
        {
            _searchList = new RibbonSearchList(this)
            {
                Font = Font
            };
            _searchList.Picked += (object? _, XRibbonItem item) =>
            {
                RunSearchResult(item);
            };
            form.Controls.Add(_searchList);
        }

        _searchList.SetItems(list);
        Point point = form.PointToClient(searchBox.PointToScreen(new Point(0, searchBox.Height + S(2))));
        _searchList.SetBounds(point.X, point.Y, Math.Max(searchBox.Width, S(300)), _searchList.PreferredHeight);
        _searchList.Visible = true;
        _searchList.BringToFront();
    }

    private void SearchKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            default:
                return;
            case Keys.Down:
                {
                    RibbonSearchList searchList = _searchList;
                    if (searchList == null || !searchList.Visible)
                    {
                        return;
                    }

                    _searchList.Move(1);
                    break;
                }

            case Keys.Up:
                {
                    RibbonSearchList searchList = _searchList;
                    if (searchList == null || !searchList.Visible)
                    {
                        return;
                    }

                    _searchList.Move(-1);
                    break;
                }

            case Keys.Return:
                {
                    RibbonSearchList searchList = _searchList;
                    if (searchList != null && searchList.Visible)
                    {
                        XRibbonItem selected = searchList.Selected;
                        if (selected == null)
                        {
                            return;
                        }

                        RunSearchResult(selected);
                        break;
                    }

                    return;
                }

            case Keys.Escape:
                CloseSearch();
                Parent?.Focus();
                break;
        }

        bool handled = (e.SuppressKeyPress = true);
        e.Handled = handled;
    }

    private void CloseSearch(bool keepText = false)
    {
        if (_searchList != null)
        {
            _searchList.Parent?.Controls.Remove(_searchList);
            _searchList.Dispose();
            _searchList = null;
        }

        if (!keepText && _searchBox != null)
        {
            _searchBox.Text = "";
        }
    }

    public void RunSearchResult(XRibbonItem item)
    {
        CloseSearch();
        XRibbonPage xRibbonPage = item.Group?.Page;
        if (xRibbonPage != null)
        {
            if (_minimized)
            {
                Minimized = false;
            }

            SelectedPage = xRibbonPage;
        }

        BeginInvoke(() =>
        {
            if (item is XRibbonEditItem xRibbonEditItem)
            {
                xRibbonEditItem.FocusEditor();
            }
            else
            {
                Rectangle item2 = _itemRects.FirstOrDefault(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == item).Bounds;
                if (item is XRibbonGallery gallery)
                {
                    ShowGalleryDropDown(gallery);
                }
                else
                {
                    if (item.Style == RibbonItemStyle.DropDown && item.DropDownMenu != null)
                    {
                        item.DropDownMenu.Show(
                            this,
                            item2.IsEmpty ? new Point(_searchRect.Left, _searchRect.Bottom) : new Point(item2.Left, item2.Bottom));
                    }

                    if (item is XRibbonColorItem && !item2.IsEmpty)
                    {
                        ShowSplitDropDown(item, this, item2);
                    }
                    else
                    {
                        item.PerformClick();
                    }
                }
            }
        });
    }

    private string AutoKey(object o, Func<string> make)
    {
        return _autoKeys.GetValue(o, (object _) => make());
    }

    private string KeyOf(XRibbonPage p)
    {
        return (p.Key.Length > 0) ? p.Key : AutoKey(p, () => p.Text);
    }

    private string KeyOf(XRibbonGroup g)
    {
        return (g.Key.Length > 0) ? g.Key : AutoKey(g, () => ((g.Page != null) ? KeyOf(g.Page) : "") + "/" + g.Text);
    }

    private string KeyOf(XRibbonItem i)
    {
        return (i.Key.Length > 0) ? i.Key : AutoKey(i, () => ((i.Group != null) ? KeyOf(i.Group) : "") + "/" + i.Text);
    }

    public string SaveLayout()
    {
        XElement xElement = new XElement("RibbonLayout", new XAttribute("minimized", _minimized));
        foreach (XRibbonPage page in Pages)
        {
            xElement.Add(new XElement(
                "Page",
                new XAttribute("key", KeyOf(page)),
                new XAttribute("text", page.Text),
                new XAttribute("visible", page.Visible),
                page.Groups.Select((XRibbonGroup g) => new XElement(
                    "Group",
                    new XAttribute("key", KeyOf(g)),
                    new XAttribute("text", g.Text),
                    new XAttribute("visible", g.Visible)))));
        }

        xElement.Add(new XElement("Qat", from i in Pages.SelectMany((XRibbonPage p) => p.Groups).SelectMany((XRibbonGroup g) => g.Items)
                                         where i.ShowInQuickAccessToolbar
                                         select new XElement("Item", new XAttribute("key", KeyOf(i)))));
        return xElement.ToString(SaveOptions.DisableFormatting);
    }

    public void RestoreLayout(string xml)
    {
        CaptureDesigned();
        XElement xElement = XElement.Parse(xml);
        Dictionary<string, XRibbonPage> dictionary = Pages.ToDictionary(KeyOf);
        List<XRibbonPage> list = new List<XRibbonPage>();
        foreach (XElement item in xElement.Elements("Page"))
        {
            if (!dictionary.TryGetValue(((string?)item.Attribute("key")) ?? "", out var value))
            {
                continue;
            }

            value.Text = ((string?)item.Attribute("text")) ?? value.Text;
            value.Visible = ((bool?)item.Attribute("visible")) ?? true;
            list.Add(value);
            Dictionary<string, XRibbonGroup> dictionary2 = value.Groups.ToDictionary(KeyOf);
            List<XRibbonGroup> list2 = new List<XRibbonGroup>();
            foreach (XElement item2 in item.Elements("Group"))
            {
                if (dictionary2.TryGetValue(((string?)item2.Attribute("key")) ?? "", out var value2))
                {
                    value2.Text = ((string?)item2.Attribute("text")) ?? value2.Text;
                    value2.Visible = ((bool?)item2.Attribute("visible")) ?? true;
                    list2.Add(value2);
                }
            }

            foreach (XRibbonGroup item3 in value.Groups.ToList())
            {
                if (!list2.Contains(item3))
                {
                    list2.Add(item3);
                }
            }

            value.Groups.Reorder(list2);
        }

        foreach (XRibbonPage item4 in Pages.ToList())
        {
            if (!list.Contains(item4))
            {
                list.Add(item4);
            }
        }

        Pages.Reorder(list);
        HashSet<string> hashSet = xElement.Element("Qat")?.Elements("Item")
            .Select((XElement e) => (string?)e.Attribute("key"))
            .ToHashSet() ?? new HashSet<string>();
        foreach (XRibbonItem item5 in Pages.SelectMany((XRibbonPage p) => p.Groups).SelectMany((XRibbonGroup g) => g.Items))
        {
            item5.ShowInQuickAccessToolbar = hashSet.Contains(KeyOf(item5));
        }

        Minimized = (bool?)xElement.Attribute("minimized") == true;
        OnModelChanged();
    }

    public void ResetLayout()
    {
        CaptureDesigned();
        if (_designedLayout != null)
        {
            RestoreLayout(_designedLayout);
        }
    }

    private void CaptureDesigned()
    {
        if (!DesignMode && _designedLayout == null)
        {
            _designedLayout = SaveLayout();
        }
    }

    internal void ResetLayoutCapture()
    {
        CaptureDesigned();
    }

    public void ShowCustomizeDialog()
    {
        if (!AllowCustomization || DesignMode)
        {
            return;
        }

        CaptureDesigned();
        using RibbonCustomizeForm ribbonCustomizeForm = new RibbonCustomizeForm(this);
        ribbonCustomizeForm.ShowDialog(FindForm());
    }

    internal static int GalleryColumns(XRibbonGallery g, int stage)
    {
        if (1 == 0)
        {
        }

        int result = stage switch
        {
            0 => g.MaxColumns,
            1 => Math.Max(g.MinColumns, (g.MinColumns + g.MaxColumns + 1) / 2),
            _ => g.MinColumns,
        };
        if (1 == 0)
        {
        }

        return result;
    }

    internal int GalleryWidth(XRibbonGallery g, int cols)
    {
        return cols * S(g.ItemSize.Width) + S(16) + S(8);
    }

    private (Rectangle Items, int Cols, int Rows, int CellW, int CellH, Rectangle Up, Rectangle Down, Rectangle More) GalleryGeometry(
        XRibbonGallery g,
        Rectangle r)
    {
        int num = S(3);
        int num2 = S(16);
        Rectangle item = Rectangle.FromLTRB(r.Left + num, r.Top + num, r.Right - num2 - num, r.Bottom - num);
        int val = S(g.ItemSize.Width);
        int num3 = Math.Max(1, item.Width / Math.Max(1, val));
        val = item.Width / num3;
        int num4 = Math.Max(1, item.Height / Math.Max(1, S(g.ItemSize.Height)));
        int item2 = item.Height / num4;
        int x = r.Right - num2 - S(1);
        int num5 = (r.Height - S(2)) / 3;
        return (Items: item, Cols: num3, Rows: num4, CellW: val, CellH: item2, Up: new Rectangle(
            x,
            r.Top + S(1),
            num2,
            num5), Down: new Rectangle(
            x,
            r.Top + S(1) + num5,
            num2,
            num5), More: new Rectangle(
            x,
            r.Top + S(1) + 2 * num5,
            num2,
            r.Height - S(2) - 2 * num5));
    }

    private int GalleryTotalRows(XRibbonGallery g, int cols)
    {
        return (g.VisibleItems.Count + cols - 1) / Math.Max(1, cols);
    }

    private int GetGalleryRow(XRibbonGallery g, int cols, int rows)
    {
        int max = Math.Max(0, GalleryTotalRows(g, cols) - rows);
        int num = (_galleryRow.TryGetValue(g, out var value) ? value : (-1));
        if (num < 0)
        {
            int num2 = ((g.SelectedItem == null) ? (-1) : g.VisibleItems.ToList().IndexOf(g.SelectedItem));
            num = ((num2 >= 0) ? (num2 / cols) : 0);
        }

        num = Math.Clamp(num, 0, max);
        _galleryRow[g] = num;
        return num;
    }

    public bool ScrollGallery(XRibbonGallery gallery, int rows)
    {
        Rectangle item = _itemRects.FirstOrDefault(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == gallery).Bounds;
        if (item.IsEmpty)
        {
            return false;
        }

        (Rectangle, int, int, int, int, Rectangle, Rectangle, Rectangle) tuple = GalleryGeometry(gallery, item);
        int galleryRow = GetGalleryRow(gallery, tuple.Item2, tuple.Item3);
        _galleryRow[gallery] = galleryRow + rows;
        int galleryRow2 = GetGalleryRow(gallery, tuple.Item2, tuple.Item3);
        Invalidate();
        return galleryRow2 != galleryRow;
    }

    private void PaintGallery(Graphics g, XRibbonGallery gal, Rectangle r)
    {
        XTheme theme = XControl.Theme;
        (Rectangle, int, int, int, int, Rectangle, Rectangle, Rectangle) tuple = GalleryGeometry(gal, r);
        Painter.FillShape(g, ColorUtil.Blend(_panelBack.Or(theme.RibbonBack), theme.InputBack, 0.6f), r, S(4f), CornerShape);
        Painter.DrawShape(g, ColorUtil.WithAlpha(theme.Border, 200), S(1f), RectangleF.Inflate(r, -0.5f, -0.5f), S(4f), CornerShape);
        IReadOnlyList<RibbonGalleryItem> visibleItems = gal.VisibleItems;
        int num = GetGalleryRow(gal, tuple.Item2, tuple.Item3) * tuple.Item2;
        GraphicsState gstate = g.Save();
        g.SetClip(tuple.Item1, CombineMode.Intersect);
        for (int i = num; i < Math.Min(visibleItems.Count, num + tuple.Item2 * tuple.Item3); i++)
        {
            int num2 = i - num;
            Rectangle rect = new Rectangle(
                tuple.Item1.Left + num2 % tuple.Item2 * tuple.Item4,
                tuple.Item1.Top + num2 / tuple.Item2 * tuple.Item5,
                tuple.Item4,
                tuple.Item5);
            GalleryPart galleryPart = new GalleryPart(gal, GalleryPartKind.Item, visibleItems[i]);
            PaintGalleryCell(
                g,
                gal,
                visibleItems[i],
                Rectangle.Inflate(rect, -S(1), -S(1)),
                object.Equals(_hover, galleryPart),
                object.Equals(_pressed, galleryPart),
                gal.ShowItemCaptions && tuple.Item5 >= S(44));
        }

        g.Restore(gstate);
        int galleryRow = GetGalleryRow(gal, tuple.Item2, tuple.Item3);
        int num3 = GalleryTotalRows(gal, tuple.Item2);
        PaintGalleryButton(g, gal, GalleryPartKind.Up, tuple.Item6, galleryRow > 0 && gal.Enabled);
        PaintGalleryButton(g, gal, GalleryPartKind.Down, tuple.Item7, galleryRow + tuple.Item3 < num3 && gal.Enabled);
        PaintGalleryButton(g, gal, GalleryPartKind.More, tuple.Item8, gal.Enabled);
        using Pen pen = new Pen(ColorUtil.WithAlpha(theme.Border, 150));
        g.DrawLine(pen, tuple.Item6.Left - S(1), r.Top + S(3), tuple.Item6.Left - S(1), r.Bottom - S(3));
    }

    private void PaintGalleryButton(Graphics g, XRibbonGallery gal, GalleryPartKind kind, Rectangle r, bool enabled)
    {
        XTheme theme = XControl.Theme;
        GalleryPart galleryPart = new GalleryPart(gal, kind, null);
        if (enabled && object.Equals(_hover, galleryPart))
        {
            Painter.FillShape(
                g,
                object.Equals(_pressed, galleryPart) ? theme.SurfacePressed : theme.SurfaceHover,
                Rectangle.Inflate(r, -S(1), -S(1)),
                S(3f),
                CornerShape);
        }

        Color color = (enabled ? theme.Text : theme.TextDisabled);
        RectangleF r2 = new RectangleF(r.Left, r.Top, r.Width, r.Height);
        switch (kind)
        {
            case GalleryPartKind.Up:
                Painter.Chevron(g, color, r2, S(7f), ArrowDirection.Up, S(1.2f));
                return;
            case GalleryPartKind.Down:
                Painter.Chevron(g, color, r2, S(7f), ArrowDirection.Down, S(1.2f));
                return;
        }

        using (Pen pen = new Pen(color, S(1.2f)))
        {
            g.DrawLine(
                pen,
                (float)r.Left + (float)r.Width / 2f - S(3.5f),
                (float)r.Top + (float)r.Height / 2f - S(4f),
                (float)r.Left + (float)r.Width / 2f + S(3.5f),
                (float)r.Top + (float)r.Height / 2f - S(4f));
        }

        Painter.Chevron(g, color, new RectangleF(r.Left, (float)r.Top + S(2f), r.Width, r.Height), S(7f), ArrowDirection.Down, S(1.2f));
    }

    internal void PaintGalleryCell(
        Graphics g,
        XRibbonGallery gal,
        RibbonGalleryItem item,
        Rectangle cell,
        bool hot,
        bool pressed,
        bool caption)
    {
        XTheme theme = XControl.Theme;
        bool flag = gal.AllowSelection && gal.SelectedItem == item;
        bool flag2 = gal.Enabled && item.Enabled;
        if (pressed & flag2)
        {
            Painter.FillShape(g, theme.SurfacePressed, cell, S(4f), CornerShape);
        }
        else if (flag)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(theme.Accent, 50), cell, S(4f), CornerShape);
        }
        else if (hot & flag2)
        {
            Painter.FillShape(g, theme.SurfaceHover, cell, S(4f), CornerShape);
        }

        if (flag)
        {
            Painter.DrawShape(g, theme.Accent, S(1.5f), RectangleF.Inflate(cell, 0f - S(0.75f), 0f - S(0.75f)), S(4f), CornerShape);
        }
        else if (hot & flag2)
        {
            Painter.DrawShape(g, ColorUtil.WithAlpha(theme.Accent, 140), S(1f), RectangleF.Inflate(cell, -0.5f, -0.5f), S(4f), CornerShape);
        }

        int num = (caption ? (Font.Height + S(2)) : 0);
        Rectangle bounds = Rectangle.FromLTRB(cell.Left + S(4), cell.Top + S(4), cell.Right - S(4), cell.Bottom - S(3) - num);
        Image image = item.Image;
        if (image != null && bounds.Width > 0 && bounds.Height > 0)
        {
            float num2 = Math.Min((float)bounds.Width / (float)image.Width, (float)bounds.Height / (float)image.Height);
            int num3 = (int)((float)image.Width * num2);
            int num4 = (int)((float)image.Height * num2);
            Painter.DrawImage(
                g,
                image,
                new Rectangle(bounds.Left + (bounds.Width - num3) / 2, bounds.Top + (bounds.Height - num4) / 2, num3, num4),
                flag2);
        }
        else if (item.Glyph.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                GlyphPainter.Resolve(item.Glyph),
                GlyphPainter.GetFontFor(GlyphPainter.Resolve(item.Glyph), (float)Math.Min(bounds.Height, bounds.Width) * 0.7f),
                bounds,
                flag2 ? theme.Text : theme.TextDisabled,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        else if (!caption)
        {
            TextRenderer.DrawText(
                g,
                item.Caption,
                Font,
                bounds,
                flag2 ? theme.Text : theme.TextDisabled,
                TextFormatFlags.EndEllipsis
                    | TextFormatFlags.HorizontalCenter
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.WordBreak);
        }

        if (caption)
        {
            TextRenderer.DrawText(
                g,
                item.Caption,
                Font,
                new Rectangle(cell.Left + S(2), cell.Bottom - num - S(2), cell.Width - S(4), num),
                flag2 ? theme.Text : theme.TextDisabled,
                TextFormatFlags.EndEllipsis
                    | TextFormatFlags.HorizontalCenter
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.SingleLine
                    | TextFormatFlags.VerticalCenter);
        }
    }

    private object? GalleryHit(XRibbonGallery gal, Rectangle r, Point p)
    {
        (Rectangle, int, int, int, int, Rectangle, Rectangle, Rectangle) tuple = GalleryGeometry(gal, r);
        if (tuple.Item6.Contains(p))
        {
            return new GalleryPart(gal, GalleryPartKind.Up, null);
        }

        if (tuple.Item7.Contains(p))
        {
            return new GalleryPart(gal, GalleryPartKind.Down, null);
        }

        if (tuple.Item8.Contains(p))
        {
            return new GalleryPart(gal, GalleryPartKind.More, null);
        }

        if (!tuple.Item1.Contains(p))
        {
            return gal;
        }

        int num = (p.X - tuple.Item1.Left) / tuple.Item4;
        int num2 = (p.Y - tuple.Item1.Top) / tuple.Item5;
        if (num >= tuple.Item2 || num2 >= tuple.Item3)
        {
            return gal;
        }

        int num3 = GetGalleryRow(gal, tuple.Item2, tuple.Item3) * tuple.Item2 + num2 * tuple.Item2 + num;
        IReadOnlyList<RibbonGalleryItem> visibleItems = gal.VisibleItems;
        return (num3 < visibleItems.Count) ? ((object)new GalleryPart(gal, GalleryPartKind.Item, visibleItems[num3])) : gal;
    }

    private void UpdateGalleryPreview(object? hover)
    {
        RibbonGalleryItem ribbonGalleryItem2;
        XRibbonGallery xRibbonGallery;
        if (hover is GalleryPart { Kind: GalleryPartKind.Item } galleryPart)
        {
            RibbonGalleryItem item = galleryPart.Item;
            if (item != null && item.Enabled && galleryPart.Gallery.Enabled)
            {
                XRibbonGallery gallery = galleryPart.Gallery;
                RibbonGalleryItem ribbonGalleryItem = item;
                ribbonGalleryItem2 = ribbonGalleryItem;
                xRibbonGallery = gallery;
                goto IL_0050;
            }
        }

        xRibbonGallery = null;
        ribbonGalleryItem2 = null;
        goto IL_0050;
    IL_0050:
        if (xRibbonGallery != _previewGallery || ribbonGalleryItem2 != _previewItem)
        {
            if (_previewGallery != null && _previewGallery != xRibbonGallery)
            {
                _previewGallery.RaiseHover(null);
            }

            _previewGallery = xRibbonGallery;
            _previewItem = ribbonGalleryItem2;
            xRibbonGallery?.RaiseHover(ribbonGalleryItem2);
        }
    }

    private bool ActivateGalleryPart(GalleryPart part)
    {
        switch (part.Kind)
        {
            case GalleryPartKind.Item:
                if (part.Item == null)
                {
                    break;
                }

                UpdateGalleryPreview(null);
                part.Gallery.PerformItemClick(part.Item);
                return true;
            case GalleryPartKind.Up:
                ScrollGallery(part.Gallery, -1);
                return true;
            case GalleryPartKind.Down:
                ScrollGallery(part.Gallery, 1);
                return true;
        }

        ShowGalleryDropDown(part.Gallery);
        return true;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        foreach (var (xRibbonItem, rectangle) in _itemRects)
        {
            if (xRibbonItem is XRibbonGallery gallery && rectangle.Contains(e.Location))
            {
                ScrollGallery(gallery, -Math.Sign(e.Delta));
                break;
            }
        }
    }

    public Control? ShowGalleryDropDown(XRibbonGallery gallery, Control? anchor = null, Rectangle? anchorBounds = null)
    {
        if (!gallery.Enabled || !gallery.RaiseDropDownOpening())
        {
            return null;
        }

        _galleryHost?.Close();
        UpdateGalleryPreview(null);
        RibbonGalleryPopup ribbonGalleryPopup = new RibbonGalleryPopup(this, gallery);
        XEditBase.PopupHost host = new XEditBase.PopupHost(ribbonGalleryPopup);
        ribbonGalleryPopup.Host = host;
        _galleryHost = host;
        OpenGallery = gallery;
        host.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            gallery.RaiseHover(null);
            if (_galleryHost == host)
            {
                _galleryHost = null;
                OpenGallery = null;
                Invalidate();
            }

            BeginInvoke(host.Dispose);
        };
        Control control = anchor ?? this;
        Rectangle item = _itemRects.FirstOrDefault(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == gallery).Bounds;
        Point position;
        if (anchorBounds.HasValue)
        {
            Rectangle valueOrDefault = anchorBounds.GetValueOrDefault();
            if (true)
            {
                position = new Point(valueOrDefault.Left, valueOrDefault.Bottom);
                goto IL_01a6;
            }
        }

        if (anchor == null && !item.IsEmpty && _modes.TryGetValue(gallery, out var value) && value == ItemMode.Gallery)
        {
            position = item.Location;
        }
        else
        {
            Rectangle item2 = _itemRects.Concat(_qatRects).FirstOrDefault(((XRibbonItem Item, Rectangle Bounds) x) => x.Item == gallery).Bounds;
            position = (item2.IsEmpty ? new Point(S(8), _panelRect.Bottom) : new Point(item2.Left, item2.Bottom));
        }

        goto IL_01a6;
    IL_01a6:
        host.Show(control, position);
        ribbonGalleryPopup.FocusGallery();
        Invalidate();
        return ribbonGalleryPopup;
    }

    public void CloseGalleryDropDown()
    {
        _galleryHost?.Close();
    }

    public void ShowKeyTips()
    {
        if (_keyTipsEnabled && !DesignMode && Visible)
        {
            _inKeyTips = true;
            _ktLevel = 0;
            _ktPrefix = "";
            BuildTips();
            Invalidate();
        }
    }

    public void ExitKeyTips()
    {
        if (_inKeyTips)
        {
            _inKeyTips = false;
            _ktPrefix = "";
            _tips.Clear();
            Invalidate();
        }
    }

    public bool ProcessKeyTip(Keys key)
    {
        if (!_inKeyTips)
        {
            return false;
        }

        int num;
        switch (key)
        {
            case Keys.Escape:
                if (_ktPrefix.Length > 0)
                {
                    _ktPrefix = "";
                }
                else if (_ktLevel > 0)
                {
                    _ktLevel = 0;
                    BuildTips();
                }
                else
                {
                    ExitKeyTips();
                }

                Invalidate();
                return true;
            case Keys.Back:
                if (_ktPrefix.Length > 0)
                {
                    string ktPrefix = _ktPrefix;
                    _ktPrefix = ktPrefix.Substring(0, ktPrefix.Length - 1);
                }

                Invalidate();
                return true;
            default:
                num = ((key >= Keys.D0 && key <= Keys.D9)
                    ? ((ushort)(48 + (key - 48)))
                    : ((key >= Keys.NumPad0 && key <= Keys.NumPad9) ? ((ushort)(48 + (key - 96))) : 0));
                break;
            case Keys.A:
            case Keys.B:
            case Keys.C:
            case Keys.D:
            case Keys.E:
            case Keys.F:
            case Keys.G:
            case Keys.H:
            case Keys.I:
            case Keys.J:
            case Keys.K:
            case Keys.L:
            case Keys.M:
            case Keys.N:
            case Keys.O:
            case Keys.P:
            case Keys.Q:
            case Keys.R:
            case Keys.S:
            case Keys.T:
            case Keys.U:
            case Keys.V:
            case Keys.W:
            case Keys.X:
            case Keys.Y:
            case Keys.Z:
                num = (ushort)(65 + (key - 65));
                break;
        }

        char c = (char)num;
        if (c == '\0')
        {
            ExitKeyTips();
            return key != Keys.ShiftKey && key != Keys.ControlKey && key != Keys.Menu;
        }

        string next = _ktPrefix + c;
        List<(string, object, Point)> list = _tips
            .Where(((string Key, object Element, Point Anchor) t) => t.Key.StartsWith(next, StringComparison.Ordinal))
            .ToList();
        if (list.Count == 0)
        {
            SystemSounds.Beep.Play();
            return true;
        }

        (string, object, Point) tuple = list.FirstOrDefault(((string Key, object Element, Point Anchor) t) => t.Key == next);
        if (tuple.Item2 != null && list.Count == 1)
        {
            Execute(tuple.Item2);
            return true;
        }

        _ktPrefix = next;
        Invalidate();
        return true;
    }

    private void Execute(object element)
    {
        if (element is XRibbonPage selectedPage)
        {
            if (_minimized)
            {
                Minimized = false;
            }

            SelectedPage = selectedPage;
            _ktLevel = 1;
            _ktPrefix = "";
            BuildTips();
            Invalidate();
        }
        else
        {
            ExitKeyTips();
            Activate(element);
        }
    }

    private void BuildTips()
    {
        _tips.Clear();
        if (_ktLevel == 0)
        {
            HashSet<string> hashSet = new HashSet<string>();
            if (!_appRect.IsEmpty && _appKeyTip.Length > 0)
            {
                _tips.Add((_appKeyTip, "app", new Point(_appRect.Left + _appRect.Width / 2, _appRect.Bottom)));
                hashSet.Add(_appKeyTip);
            }

            List<(object, string, string, Point)> source = _tabRects
                .Select(((XRibbonPage Page, Rectangle Bounds) t) => ((object Element, string Text, string Explicit, Point Anchor))(Element: t.Page, Text: t.Page.Text, Explicit: t.Page.KeyTip, Anchor: new Point(
                    t.Bounds.Left + t.Bounds.Width / 2,
                    t.Bounds.Bottom)))
                .ToList();
            foreach (var (item, item2, item3) in AssignKeys(
                source
                    .Select(((object Element, string Text, string Explicit, Point Anchor) p) => (Element: p.Element, Text: p.Text, Explicit: p.Explicit, Anchor: p.Anchor))
                    .ToList(),
                hashSet))
            {
                _tips.Add((item, item2, item3));
            }

            int num = 1;
            {
                foreach (var (item4, rectangle) in _qatRects)
                {
                    if (num > 9)
                    {
                        break;
                    }

                    _tips.Add((num++.ToString(), item4, new Point(rectangle.Left + rectangle.Width / 2, rectangle.Bottom)));
                }

                return;
            }
        }

        List<(object, string, string, Point)> list = new List<(object, string, string, Point)>();
        foreach (var (xRibbonItem, rectangle2) in _itemRects)
        {
            if (xRibbonItem.Style != RibbonItemStyle.Separator && xRibbonItem.Enabled)
            {
                Point item5 = ((!_modes.TryGetValue(xRibbonItem, out var value) || value == ItemMode.Large)
                    ? new Point(rectangle2.Left + rectangle2.Width / 2, rectangle2.Bottom - S(2))
                    : new Point(rectangle2.Left + S(14), rectangle2.Top + rectangle2.Height / 2 + S(8)));
                list.Add((xRibbonItem, xRibbonItem.Text, xRibbonItem.KeyTip, item5));
            }
        }

        foreach (var (collapsedGroup, rectangle3) in _collapsedRects)
        {
            list.Add((collapsedGroup, collapsedGroup.Group.Text, collapsedGroup.Group.KeyTip, new Point(
                rectangle3.Left + rectangle3.Width / 2,
                rectangle3.Bottom - S(2))));
        }

        foreach (var (item6, item7, item8) in AssignKeys(list, new HashSet<string>()))
        {
            _tips.Add((item6, item7, item8));
        }
    }

    private static List<(string Key, object Element, Point Anchor)> AssignKeys(
        List<(object Element, string Text, string Explicit, Point Anchor)> entries,
        HashSet<string> used)
    {
        List<(string, object, Point)> list = new List<(string, object, Point)>();
        List<(object, string, Point)> list2 = new List<(object, string, Point)>();
        foreach (var entry in entries)
        {
            if (entry.Explicit.Length > 0 && used.Add(entry.Explicit))
            {
                list.Add((entry.Explicit, entry.Element, entry.Anchor));
            }
            else
            {
                list2.Add((entry.Element, entry.Text, entry.Anchor));
            }
        }

        List<IGrouping<char, (object, string, Point)>> list3 = list2
            .GroupBy(((object Element, string Text, Point Anchor) p) => Letters(p.Text).FirstOrDefault())
            .ToList();
        foreach (IGrouping<char, (object, string, Point)> item in list3)
        {
            string first = ((item.Key == '\0') ? "" : item.Key.ToString());
            if (item.Count() == 1
                && first.Length > 0
                && !used.Any((string u) => u.StartsWith(first, StringComparison.Ordinal))
                && used.Add(first))
            {
                (object, string, Point) tuple = item.First();
                list.Add((first, tuple.Item1, tuple.Item3));
                continue;
            }

            foreach (var item2 in item)
            {
                string text = item2.Item2.ToUpperInvariant();
                string text2 = Letters(text);
                List<string> list4 = (from w in text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Letters)
                                      where w.Length > 0
                                      select w).ToList();
                List<string> list5 = new List<string>();
                if (list4.Count >= 2)
                {
                    list5.Add($"{list4[0][0]}{list4[1][0]}");
                }

                for (int num = 1; num < text2.Length; num++)
                {
                    list5.Add($"{text2[0]}{text2[num]}");
                }

                for (int num2 = 1; num2 <= 9; num2++)
                {
                    list5.Add($"{((text2.Length > 0) ? text2[0] : 'Y')}{num2}");
                }

                string text3 = list5.FirstOrDefault((string k) => !used.Contains(k) && !used.Contains(k.Substring(0, 1)));
                if (text3 != null)
                {
                    used.Add(text3);
                    list.Add((text3, item2.Item1, item2.Item3));
                }
            }
        }

        return list;
        static string Letters(string s)
        {
            return new string(s.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        }
    }

    private void PaintKeyTips(Graphics g)
    {
        if (!_inKeyTips || _tips.Count == 0)
        {
            return;
        }

        XTheme theme = XControl.Theme;
        Color color = (theme.IsDark ? Color.FromArgb(240, 240, 240) : Color.FromArgb(40, 40, 40));
        Color color2 = (theme.IsDark ? Color.FromArgb(20, 20, 20) : Color.White);
        using Font font = new Font(Font.FontFamily, Font.Size * 0.85f, FontStyle.Bold);
        foreach (var (text, _, point) in _tips)
        {
            if (text.StartsWith(_ktPrefix, StringComparison.Ordinal))
            {
                Size size = TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.NoPadding);
                Rectangle rectangle = new Rectangle(
                    point.X - (size.Width + S(10)) / 2,
                    point.Y - (size.Height + S(4)) / 2 - S(2),
                    size.Width + S(10),
                    size.Height + S(4));
                rectangle.X = Math.Clamp(rectangle.X, 0, Math.Max(0, Width - rectangle.Width));
                rectangle.Y = Math.Clamp(rectangle.Y, 0, Math.Max(0, Height - rectangle.Height));
                Painter.FillShape(g, color, rectangle, S(3f), CornerShape);
                int length = _ktPrefix.Length;
                if (length > 0)
                {
                    string text2 = text.Substring(0, length);
                    int width = TextRenderer.MeasureText(g, text2, font, Size.Empty, TextFormatFlags.NoPadding).Width;
                    TextRenderer.DrawText(
                        g,
                        text2,
                        font,
                        new Point(rectangle.Left + S(5), rectangle.Top + S(2)),
                        ColorUtil.WithAlpha(color2, 110),
                        TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(
                        g,
                        text.Substring(length),
                        font,
                        new Point(rectangle.Left + S(5) + width, rectangle.Top + S(2)),
                        color2,
                        TextFormatFlags.NoPadding);
                }
                else
                {
                    TextRenderer.DrawText(
                        g,
                        text,
                        font,
                        rectangle,
                        color2,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!DesignMode && _filter == null)
        {
            _filter = new KeyTipFilter(this);
            Application.AddMessageFilter(_filter);
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (_filter != null)
        {
            Application.RemoveMessageFilter(_filter);
            _filter = null;
        }

        base.OnHandleDestroyed(e);
    }
}
