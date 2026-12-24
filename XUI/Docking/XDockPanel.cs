using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Docking;

/// <summary>
/// Visual Studio-style docking: tool windows on any side in tabbed, stackable groups with splitters,
/// a tabbed document area, auto-hide (pin) with fly-outs, floating windows (drag a caption or tab out),
/// dock guides when dragging back, double-click to float/redock, close and show, and layout save/load.
/// Add <see cref="XDockPane"/> children; each pane's DockState / DockGroup / DockOrder define the layout.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XDockPanelDesigner, XUI")]
[DefaultEvent(nameof(ActivePaneChanged))]
[Description("Visual Studio-style docking panel with tool windows, documents, auto-hide and floating.")]
public partial class XDockPanel : XControl
{
    private readonly List<XDockPane> _panes = [];
    private readonly List<Group> _groups = [];
    private Group? _docGroup;
    private readonly Dictionary<(DockState, int), float> _weights = [];
    private readonly Dictionary<(DockState, int), XDockPane> _activeInGroup = [];
    private readonly List<(DockState Side, int Index, bool Region, Rectangle Bounds)> _splitters = [];
    private readonly List<(XDockPane Pane, Rectangle Tab, DockState Side)> _stripTabs = [];
    private int _leftSize = 260;
    private int _rightSize = 300;
    private int _topSize = 180;
    private int _bottomSize = 220;
    private XDockPane? _activePane;
    private bool _reparenting;
    private object? _hot;
    private ToolTip? _tip;

    public XDockPanel()
    {
        SetStyle(ControlStyles.ContainerControl, true);
        Dock = DockStyle.Fill;
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(900, 560);

    #region Events

    public event EventHandler? ActivePaneChanged;

    public event EventHandler? ActiveDocumentChanged;
    public event EventHandler<DockPaneCancelEventArgs>? PaneClosing;
    public event EventHandler<DockPaneEventArgs>? PaneClosed;
    public event EventHandler<DockPaneEventArgs>? DockStateChanged;

    #endregion

    #region Properties

    [Category("Layout"), DefaultValue(260)]
    public int LeftSize
    {
        get => _leftSize;
        set
        {
            _leftSize = Math.Max(60, value);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(300)]
    public int RightSize
    {
        get => _rightSize;
        set
        {
            _rightSize = Math.Max(60, value);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(180)]
    public int TopSize
    {
        get => _topSize;
        set
        {
            _topSize = Math.Max(40, value);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(220)]
    public int BottomSize
    {
        get => _bottomSize;
        set
        {
            _bottomSize = Math.Max(40, value);
            Relayout();
        }
    }

    [Browsable(false)]
    public IReadOnlyList<XDockPane> Panes => _panes;

    [Browsable(false)]
    public IEnumerable<XDockPane> Documents => _panes.Where(p => p.IsDocument).OrderBy(p => p.DockOrder);

    [Browsable(false)]
    public XDockPane? ActivePane => _activePane;

    [Browsable(false)]
    public XDockPane? ActiveDocument => _activeDocument != null && _activeDocument.IsDocument ? _activeDocument : _docGroup?.Active;

    private Color DockBack => Theme.IsDark ? ColorUtil.Darken(Theme.Window, 0.22f) : ColorUtil.Darken(Theme.Window, 0.06f);
    private Color GroupBack => Theme.Window;

    #endregion

    #region Pane registry

    /// <summary>
    /// Creates and adds a pane.
    /// </summary>
    public XDockPane AddPane(string text, DockState state, string glyph = "", int group = 0)
    {
        var p = new XDockPane(text, state)
        {
            Glyph = glyph,
            DockGroup = group,
            Name = MakeName(text)
        };
        p.DockOrder = NextOrder(state, group);
        Controls.Add(p);
        return p;
    }

    public XDockPane AddDocument(string text, string glyph = "") => AddPane(text, DockState.Document, glyph);

    private string MakeName(string text)
    {
        var baseName = "pane" + new string(text.Where(char.IsLetterOrDigit).ToArray());
        var name = baseName;
        for (int i = 2; _panes.Any(p => p.Name == name); i++)
        {
            name = baseName + i;
        }

        return name;
    }

    private int NextOrder(DockState s, int g) => _panes
        .Where(p => p.DockState == s && p.DockGroup == g)
        .Select(p => p.DockOrder)
        .DefaultIfEmpty(-1)
        .Max() + 1;

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is not XDockPane pane || _reparenting)
        {
            return;
        }

        if (!_panes.Contains(pane))
        {
            _panes.Add(pane);
            pane.Owner = this;
            pane.Enter += Pane_Enter;
        }

        if (pane.DockState == DockState.Float && !DesignMode && IsHandleCreated)
        {
            BeginInvoke(() => OnPaneStateChanged(pane, DockState.DockRight));
        }

        Relayout();
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control is not XDockPane pane || _reparenting)
        {
            return;
        }

        Unregister(pane);
    }

    private void Unregister(XDockPane pane)
    {
        _panes.Remove(pane);
        _mru.Remove(pane);
        if (_activeDocument == pane)
        {
            _activeDocument = null;
        }

        pane.Enter -= Pane_Enter;
        pane.Owner = null;
        if (_activePane == pane)
        {
            _activePane = null;
        }

        Relayout();
    }

    private void Pane_Enter(object? sender, EventArgs e)
    {
        if (sender is XDockPane p)
        {
            SetActive(p, focus: false);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!DesignMode)
        {
            foreach (var p in _panes.Where(p => p.DockState == DockState.Float).ToList())
            {
                OnPaneStateChanged(p, DockState.DockRight);
            }
        }

        Relayout();
        CaptureDefaultOnce();
    }

    /// <summary>
    /// Moves a pane between this panel and a float form / fly-out without unregistering it.
    /// </summary>
    internal void Reparent(XDockPane pane, Control newParent)
    {
        _reparenting = true;
        try
        {
            pane.Parent = newParent;
        }
        finally
        {
            _reparenting = false;
        }
    }

    #endregion

    #region State changes

    internal void OnPaneChanged(XDockPane pane) => Relayout();

    internal void OnPaneStateChanged(XDockPane pane, DockState old)
    {
        if (old == DockState.Float)
        {
            EndFloat(pane);
        }

        if (_flyoutPane == pane)
        {
            CloseFlyout();
        }

        if (pane.DockState == DockState.Float && !DesignMode && IsHandleCreated)
        {
            StartFloat(pane);
        }

        if (pane.DockState == DockState.Hidden && pane.Parent == this)
        {
            pane.Visible = false;
        }

        if (_activePane == pane && pane.DockState is DockState.Hidden)
        {
            _activePane = null;
        }

        Relayout();
        DockStateChanged?.Invoke(this, new DockPaneEventArgs(pane));
    }

    /// <summary>
    /// Shows and focuses a pane (restoring it from hidden, opening its fly-out, or activating its window).
    /// </summary>
    public void ActivatePane(XDockPane pane)
    {
        if (pane.DockState == DockState.Hidden)
        {
            pane.SetGroupSilently(pane.LastDockedGroup);
            pane.DockState = pane.LastDockedState;
        }

        if (pane.DockState.IsAutoHide())
        {
            OpenFlyout(pane);
            return;
        }

        if (pane.DockState == DockState.Float && _floats.TryGetValue(pane, out var f))
        {
            f.SelectPane(pane);
            f.Activate();
            SetActive(pane, focus: true);
            return;
        }

        _activeInGroup[(pane.DockState, pane.DockGroup)] = pane;
        Relayout();
        SetActive(pane, focus: true);
    }

    private void SetActive(XDockPane pane, bool focus)
    {
        bool docChanged = pane.IsDocument && _activeDocument != pane;
        if (pane.IsDocument)
        {
            _activeDocument = pane;
        }

        Touch(pane);
        if (pane.DockState.IsDocked() || pane.IsDocument)
        {
            _activeInGroup[(pane.DockState, pane.DockGroup)] = pane;
        }

        bool changed = _activePane != pane;
        _activePane = pane;
        if (changed || docChanged)
        {
            Relayout();
        }

        if (focus && !pane.ContainsFocus && pane.Visible)
        {
            if (!pane.SelectNextControl(null, true, true, true, false))
            {
                pane.Focus();
            }
        }

        if (changed)
        {
            ActivePaneChanged?.Invoke(this, EventArgs.Empty);
        }

        if (docChanged || (changed && pane.IsDocument))
        {
            ActiveDocumentChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool ClosePane(XDockPane pane)
    {
        if (!pane.AllowClose)
        {
            return false;
        }

        var e = new DockPaneCancelEventArgs(pane);
        PaneClosing?.Invoke(this, e);
        if (e.Cancel)
        {
            return false;
        }

        pane.DockState = DockState.Hidden;
        PaneClosed?.Invoke(this, new DockPaneEventArgs(pane));
        return true;
    }

    public void ToggleAutoHide(XDockPane pane)
    {
        if (!pane.AllowAutoHide)
        {
            return;
        }

        if (pane.DockState.IsDocked())
        {
            // the whole group goes to the side strip, like Visual Studio
            var mates = _panes.Where(p => p.DockState == pane.DockState && p.DockGroup == pane.DockGroup).ToList();
            foreach (var m in mates)
            {
                m.DockState = m.DockState.ToAutoHide();
            }
        }
        else if (pane.DockState.IsAutoHide())
        {
            var side = pane.DockState;
            CloseFlyout();
            pane.DockState = side.ToDocked();
            ActivatePane(pane);
        }
    }

    public void ToggleFloat(XDockPane pane)
    {
        if (pane.DockState == DockState.Float)
        {
            pane.SetGroupSilently(pane.LastDockedGroup);
            pane.DockState = pane.LastDockedState == DockState.Float ? DockState.DockRight : pane.LastDockedState;
        }
        else if (pane.AllowFloat)
        {
            pane.PrepareFloat(NewFloatGroup()); // its own window
            pane.DockState = DockState.Float;
        }
    }

    #endregion

    #region Layout

    private void Relayout()
    {
        if (!IsHandleCreated && !DesignMode)
        {
            Invalidate();
            return;
        }

        DoLayout();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Relayout();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Relayout();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Relayout();
    }

    private DockState LayoutState(XDockPane p) => DesignMode && p.DockState == DockState.Float ? DockState.DockRight : p.DockState;

    private void DoLayout()
    {
        _groups.Clear();
        _splitters.Clear();
        _stripTabs.Clear();
        int strip = S(28);
        int split = S(5);
        var area = ClientRectangle;

        // auto-hide strips
        foreach (var side in new[] { DockState.AutoHideLeft, DockState.AutoHideRight, DockState.AutoHideTop, DockState.AutoHideBottom })
        {
            var panes = _panes.Where(p => p.DockState == side).OrderBy(p => p.DockGroup).ThenBy(p => p.DockOrder).ToList();
            if (panes.Count == 0)
            {
                continue;
            }

            Rectangle sr = side switch
            {
                DockState.AutoHideLeft => new Rectangle(area.Left, area.Top, strip, area.Height),
                DockState.AutoHideRight => new Rectangle(area.Right - strip, area.Top, strip, area.Height),
                DockState.AutoHideTop => new Rectangle(area.Left, area.Top, area.Width, strip),
                _ => new Rectangle(area.Left, area.Bottom - strip, area.Width, strip),
            };
            int pos = side.IsVertical() ? sr.Top + S(6) : sr.Left + S(6);
            using (var g = CreateGraphics())
            {
                foreach (var p in panes)
                {
                    int len = TextRenderer.MeasureText(g, p.Text, Font).Width + S(24) + (p.Glyph.Length > 0 ? S(18) : 0);
                    _stripTabs.Add((p, side.IsVertical()
                        ? new Rectangle(sr.Left + S(3), pos, sr.Width - S(6), len)
                        : new Rectangle(pos, sr.Top + S(3), len, sr.Height - S(6)), side));
                    pos += len + S(6);
                }
            }

            area = side switch
            {
                DockState.AutoHideLeft => Rectangle.FromLTRB(area.Left + strip, area.Top, area.Right, area.Bottom),
                DockState.AutoHideRight => Rectangle.FromLTRB(area.Left, area.Top, area.Right - strip, area.Bottom),
                DockState.AutoHideTop => Rectangle.FromLTRB(area.Left, area.Top + strip, area.Right, area.Bottom),
                _ => Rectangle.FromLTRB(area.Left, area.Top, area.Right, area.Bottom - strip),
            };
        }

        _contentArea = area;

        // docked regions: left/right full height, top/bottom between them
        foreach (var side in new[] { DockState.DockLeft, DockState.DockRight, DockState.DockTop, DockState.DockBottom })
        {
            var groups = _panes.Where(p => LayoutState(p) == side).GroupBy(p => p.DockGroup).OrderBy(g => g.Key).ToList();
            if (groups.Count == 0)
            {
                continue;
            }

            bool vertical = side.IsVertical();
            int size = side switch
            {
                DockState.DockLeft => S(_leftSize),
                DockState.DockRight => S(_rightSize),
                DockState.DockTop => S(_topSize),
                _ => S(_bottomSize)
            };
            size = Math.Min(size, (vertical ? area.Width : area.Height) - S(120));
            if (size < S(40))
            {
                size = S(40);
            }

            Rectangle r;
            Rectangle sp;
            switch (side)
            {
                case DockState.DockLeft:
                    r = new Rectangle(area.Left, area.Top, size, area.Height);
                    sp = new Rectangle(r.Right, area.Top, split, area.Height);
                    area = Rectangle.FromLTRB(sp.Right, area.Top, area.Right, area.Bottom);
                    break;
                case DockState.DockRight:
                    r = new Rectangle(area.Right - size, area.Top, size, area.Height);
                    sp = new Rectangle(r.Left - split, area.Top, split, area.Height);
                    area = Rectangle.FromLTRB(area.Left, area.Top, sp.Left, area.Bottom);
                    break;
                case DockState.DockTop:
                    r = new Rectangle(area.Left, area.Top, area.Width, size);
                    sp = new Rectangle(area.Left, r.Bottom, area.Width, split);
                    area = Rectangle.FromLTRB(area.Left, sp.Bottom, area.Right, area.Bottom);
                    break;
                default:
                    r = new Rectangle(area.Left, area.Bottom - size, area.Width, size);
                    sp = new Rectangle(area.Left, r.Top - split, area.Width, split);
                    area = Rectangle.FromLTRB(area.Left, area.Top, area.Right, sp.Top);
                    break;
            }

            _splitters.Add((side, -1, true, sp));
            LayoutStack(side, r, groups.Select(g => g.ToList()).ToList(), vertical);
        }

        // document area: one or more document tab groups, split side by side or stacked
        var docGroups = _panes
            .Where(p => LayoutState(p) == DockState.Document)
            .GroupBy(p => p.DockGroup)
            .OrderBy(g => g.Key)
            .Select(g => g.ToList())
            .ToList();
        if (docGroups.Count == 0)
        {
            var empty = new Group
            {
                State = DockState.Document,
                No = 0,
                Bounds = area
            };
            LayoutChrome(empty);
            _groups.Add(empty);
        }
        else
        {
            LayoutStack(DockState.Document, area, docGroups, StackVertical(DockState.Document));
        }

        var docs = _groups.Where(g => g.IsDocument).ToList();
        _docGroup = docs.FirstOrDefault(g => _activeDocument != null && g.Panes.Contains(_activeDocument)) ?? docs[0];

        // place panes
        foreach (var p in _panes)
        {
            if (p.Parent != this)
            {
                continue;
            }

            var g = _groups.FirstOrDefault(x => x.Panes.Contains(p));
            if (g != null && g.Active == p && g.Content.Width > 0 && g.Content.Height > 0)
            {
                p.Bounds = g.Content;
                if (!p.Visible)
                {
                    p.Visible = true;
                }
            }
            else if (p.Visible)
            {
                p.Visible = false;
            }
        }

        PositionFlyout();
    }

    private Rectangle _contentArea;
    private XDockPane? _activeDocument;
    private Orientation _docSplit = Orientation.Horizontal;

    /// <summary>
    /// How document tab groups are arranged: Horizontal = side by side, Vertical = stacked.
    /// </summary>
    [Category("Layout"), DefaultValue(Orientation.Horizontal)]
    public Orientation DocumentSplitOrientation
    {
        get => _docSplit;
        set
        {
            _docSplit = value;
            Relayout();
        }
    }

    /// <summary>
    /// True when groups on this side stack top-to-bottom.
    /// </summary>
    private bool StackVertical(DockState side) => side == DockState.Document ? _docSplit == Orientation.Vertical : side.IsVertical();

    /// <summary>
    /// Document tab groups, in order.
    /// </summary>
    [Browsable(false)]
    public int DocumentGroupCount => _panes.Where(p => p.IsDocument).Select(p => p.DockGroup).Distinct().Count();

    /// <summary>
    /// Moves a document into a new tab group (side by side when Horizontal, stacked when Vertical).
    /// </summary>
    public void NewDocumentGroup(XDockPane doc, Orientation orientation)
    {
        if (!doc.IsDocument)
        {
            return;
        }

        if (DocumentGroupCount <= 1)
        {
            _docSplit = orientation; // one orientation for all document groups, like Visual Studio
        }

        int at = doc.DockGroup + 1;
        foreach (var p in _panes.Where(p => p != doc && p.IsDocument && p.DockGroup >= at))
        {
            p.SetGroupSilently(p.DockGroup + 1);
        }

        doc.DockGroup = at;
        doc.DockOrder = 0;
        ActivatePane(doc);
    }

    /// <summary>
    /// Moves a document to the next (+1) or previous (-1) tab group.
    /// </summary>
    public void MoveToDocumentGroup(XDockPane doc, int direction)
    {
        var groups = _panes.Where(p => p.IsDocument).Select(p => p.DockGroup).Distinct().OrderBy(g => g).ToList();
        int i = groups.IndexOf(doc.DockGroup) + direction;
        if (i < 0 || i >= groups.Count)
        {
            return;
        }

        doc.DockOrder = NextOrder(DockState.Document, groups[i]);
        doc.DockGroup = groups[i];
        CompactDocumentGroups();
        ActivatePane(doc);
    }

    /// <summary>
    /// Renumbers document groups 0..n-1 (removes gaps left by moved or closed documents).
    /// </summary>
    private void CompactDocumentGroups()
    {
        var map = _panes
            .Where(p => p.IsDocument)
            .Select(p => p.DockGroup)
            .Distinct()
            .OrderBy(g => g)
            .Select((g, i) => (g, i))
            .ToDictionary(x => x.g, x => x.i);
        foreach (var p in _panes.Where(p => p.IsDocument))
        {
            p.SetGroupSilently(map[p.DockGroup]);
        }
    }

    public void CloseAllDocuments(XDockPane? except = null)
    {
        foreach (var d in AllDocuments.Where(d => d != except).ToList())
        {
            ClosePane(d);
        }
    }

    /// <summary>
    /// Closes every document that isn't pinned (docked or floating).
    /// </summary>
    public void CloseAllButPinned()
    {
        foreach (var d in AllDocuments.Where(d => !d.IsPinned).ToList())
        {
            ClosePane(d);
        }
    }

    /// <summary>
    /// Documents in the document area and in floating document windows.
    /// </summary>
    [Browsable(false)]
    public IEnumerable<XDockPane> AllDocuments => _panes
        .Where(p => p.IsDocument || p.IsFloatingDocument)
        .OrderBy(p => p.IsFloatingDocument)
        .ThenBy(p => p.DockGroup)
        .ThenBy(p => p.IsPinned ? 0 : 1)
        .ThenBy(p => p.DockOrder);

    private bool _pinnedRow;

    /// <summary>
    /// Pinned document tabs get a row of their own above the other tabs.
    /// </summary>
    [Category("Layout"), DefaultValue(false)]
    public bool PinnedTabsInSeparateRow
    {
        get => _pinnedRow;
        set
        {
            _pinnedRow = value;
            Relayout();
        }
    }

    internal void OnPinnedChanged(XDockPane pane)
    {
        if (_floats.TryGetValue(pane, out var f))
        {
            f.Resort();
        }

        PinnedChanged?.Invoke(this, new DockPaneEventArgs(pane));
    }

    public event EventHandler<DockPaneEventArgs>? PinnedChanged;

    private void LayoutStack(DockState side, Rectangle r, List<List<XDockPane>> groups, bool vertical)
    {
        int split = S(5);
        var weights = groups.Select(g => _weights.TryGetValue((side, g[0].DockGroup), out var w) ? w : 1f).ToList();
        float total = weights.Sum();
        int avail = (vertical ? r.Height : r.Width) - split * (groups.Count - 1);
        int pos = vertical ? r.Top : r.Left;
        for (int i = 0; i < groups.Count; i++)
        {
            int len = i == groups.Count - 1 ? (vertical ? r.Bottom : r.Right) - pos : (int)(avail * weights[i] / total);
            var gb = vertical ? new Rectangle(r.Left, pos, r.Width, len) : new Rectangle(pos, r.Top, len, r.Height);
            var grp = new Group
            {
                State = side,
                No = groups[i][0].DockGroup,
                Bounds = gb
            };
            grp.Panes.AddRange(groups[i]
                .OrderBy(p => side == DockState.Document && p.IsPinned ? 0 : 1)
                .ThenBy(p => p.DockOrder)
                .ThenBy(p => _panes.IndexOf(p)));
            grp.Active = _activeInGroup.TryGetValue((side, grp.No), out var a) && grp.Panes.Contains(a) ? a : grp.Panes[0];
            LayoutChrome(grp);
            _groups.Add(grp);
            pos += len;
            if (i < groups.Count - 1)
            {
                _splitters.Add((side, i, false, vertical
                    ? new Rectangle(r.Left, pos, r.Width, split)
                    : new Rectangle(pos, r.Top, split, r.Height)));
                pos += split;
            }
        }
    }

    private void LayoutChrome(Group g)
    {
        g.TabRects.Clear();
        var b = g.Bounds;
        using var gr = CreateGraphics();
        if (g.IsDocument)
        {
            int th = S(34);
            // pinned tabs can get a row of their own (above the others), like Visual Studio
            var pinned = g.Panes.Where(p => p.IsPinned).ToList();
            var rest = g.Panes.Where(p => !p.IsPinned).ToList();
            bool twoRows = _pinnedRow && pinned.Count > 0 && rest.Count > 0;
            var rows = twoRows ? new List<List<XDockPane>> { pinned, rest } : [g.Panes.ToList()];
            g.Tabs = new Rectangle(b.Left, b.Top, b.Width, th * rows.Count);
            g.Content = Rectangle.FromLTRB(b.Left, b.Top + th * rows.Count, b.Right, b.Bottom);
            for (int row = 0; row < rows.Count; row++)
            {
                int x = b.Left + S(2);
                int right = b.Right - S(30);
                int top = b.Top + row * th;
                var widths = rows[row]
                    .Select(p => TextRenderer.MeasureText(gr, p.Text, Font).Width + S(48) + (p.Glyph.Length > 0 || p.Image != null
                        ? S(20)
                        : 0))
                    .ToList();
                int sum = widths.Sum();
                if (sum > right - x && widths.Count > 0)
                {
                    int each = Math.Max(S(90), (right - x) / widths.Count);
                    widths = widths.Select(w => Math.Min(w, each)).ToList();
                }

                for (int i = 0; i < rows[row].Count; i++)
                {
                    var p = rows[row][i];
                    var tr = new Rectangle(x, top + S(2), widths[i], th - S(2));
                    // the button slot holds the pin of a pinned tab (click it to unpin), else the close button
                    var close = p.AllowClose || p.IsPinned
                        ? new Rectangle(tr.Right - S(24), tr.Top + (tr.Height - S(18)) / 2, S(18), S(18))
                        : Rectangle.Empty;
                    if (tr.Left < right)
                    {
                        g.TabRects.Add((p, tr, close));
                    }

                    x += widths[i];
                }
            }

            g.ListButton = g.Panes.Count > 0 ? new Rectangle(b.Right - S(28), b.Top + S(5), S(24), th - S(10)) : Rectangle.Empty;
            g.Caption = g.CloseButton = g.PinButton = Rectangle.Empty;
            return;
        }

        int ch = S(28);
        g.Caption = new Rectangle(b.Left, b.Top, b.Width, ch);
        int bx = b.Right - S(4);
        g.CloseButton = g.Active?.AllowClose == true ? new Rectangle(bx - S(22), b.Top + S(3), S(22), ch - S(6)) : Rectangle.Empty;
        if (!g.CloseButton.IsEmpty)
        {
            bx = g.CloseButton.Left;
        }

        g.PinButton = g.Active?.AllowAutoHide == true ? new Rectangle(bx - S(22), b.Top + S(3), S(22), ch - S(6)) : Rectangle.Empty;
        int tabsH = g.Panes.Count > 1 ? S(28) : 0;
        g.Tabs = tabsH > 0 ? new Rectangle(b.Left, b.Bottom - tabsH, b.Width, tabsH) : Rectangle.Empty;
        g.Content = Rectangle.FromLTRB(b.Left + 1, b.Top + ch, b.Right - 1, b.Bottom - tabsH - (tabsH > 0 ? 0 : 1));
        if (tabsH > 0)
        {
            int x = b.Left + S(2);
            foreach (var p in g.Panes)
            {
                int w = Math.Min(
                    TextRenderer.MeasureText(gr, p.Text, Font).Width + S(20),
                    Math.Max(S(50), (b.Width - S(4)) / g.Panes.Count));
                g.TabRects.Add((p, new Rectangle(x, g.Tabs.Top, w, tabsH - S(2)), Rectangle.Empty));
                x += w;
            }
        }
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        StepFlyout();
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(DockBack))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        foreach (var (pane, tab, side) in _stripTabs)
        {
            bool hot = ReferenceEquals(_hot, pane);
            bool open = pane == _flyoutPane;
            if (open || hot)
            {
                Painter.FillShape(g, open ? ColorUtil.WithAlpha(t.Accent, 60) : ColorUtil.WithAlpha(t.Text, 20), tab, S(3f), CornerShape);
            }

            var bar = side switch
            {
                DockState.AutoHideLeft => new Rectangle(tab.Left, tab.Top, S(3), tab.Height),
                DockState.AutoHideRight => new Rectangle(tab.Right - S(3), tab.Top, S(3), tab.Height),
                DockState.AutoHideTop => new Rectangle(tab.Left, tab.Top, tab.Width, S(3)),
                _ => new Rectangle(tab.Left, tab.Bottom - S(3), tab.Width, S(3)),
            };
            using (var bb = new SolidBrush(open ? t.Accent : ColorUtil.WithAlpha(t.TextMuted, 120)))
            {
                g.FillRectangle(bb, bar);
            }

            DrawStripText(g, pane, tab, side.IsVertical(), t.Text);
        }

        foreach (var grp in _groups)
        {
            if (grp.IsDocument)
            {
                PaintDocumentGroup(g, grp);
            }
            else
            {
                PaintToolGroup(g, grp);
            }
        }

        PaintDropHint(g);
    }

    private void DrawStripText(Graphics g, XDockPane pane, Rectangle r, bool vertical, Color color)
    {
        if (!vertical)
        {
            int x = r.Left + S(8);
            if (pane.Glyph.Length > 0)
            {
                GlyphPainter.Draw(g, pane.Glyph, new Rectangle(x, r.Top, S(16), r.Height), color, S(13f));
                x += S(18);
            }

            TextRenderer.DrawText(
                g,
                pane.Text,
                Font,
                Rectangle.FromLTRB(x, r.Top, r.Right, r.Bottom),
                color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            return;
        }

        var state = g.Save();
        g.TranslateTransform(r.Left + r.Width / 2f, r.Top + S(8));
        g.RotateTransform(90);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        float x0 = 0;
        if (pane.Glyph.Length > 0)
        {
            using var gb = new SolidBrush(color);
            g.DrawString(
                GlyphPainter.Resolve(pane.Glyph),
                GlyphPainter.GetFontFor(GlyphPainter.Resolve(pane.Glyph), S(13f)),
                gb,
                x0,
                -S(8f));
            x0 += S(18f);
        }

        using (var b = new SolidBrush(color))
        {
            g.DrawString(pane.Text, Font, b, x0, -Font.GetHeight(g) / 2f);
        }

        g.Restore(state);
    }

    private void PaintToolGroup(Graphics g, Group grp)
    {
        var t = Theme;
        using (var b = new SolidBrush(GroupBack))
        {
            g.FillRectangle(b, grp.Bounds);
        }

        bool active = grp.Panes.Contains(_activePane!) && (ContainsFocus || _activePane?.ContainsFocus == true);
        var capBack = active ? t.Accent : ColorUtil.Blend(GroupBack, t.Text, 0.05f);
        var capFore = active ? t.AccentText : t.Text;
        using (var b = new SolidBrush(capBack))
        {
            g.FillRectangle(b, grp.Caption);
        }

        int x = grp.Caption.Left + S(8);
        if (grp.Active is { } ap)
        {
            if (ap.Glyph.Length > 0 || ap.Image != null)
            {
                GlyphPainter.DrawIcon(g, ap.Image, ap.Glyph, new Rectangle(x, grp.Caption.Top, S(16), grp.Caption.Height), capFore, S(13f));
                x += S(22);
            }

            int right = (grp.PinButton.IsEmpty
                ? grp.CloseButton.IsEmpty ? grp.Caption.Right : grp.CloseButton.Left
                : grp.PinButton.Left) - S(4);
            TextRenderer.DrawText(
                g,
                ap.Text,
                Font,
                Rectangle.FromLTRB(x, grp.Caption.Top, right, grp.Caption.Bottom),
                capFore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        foreach (var (btn, glyph, key) in new[] { (grp.PinButton, "E718", "pin"), (grp.CloseButton, "E8BB", "close") })
        {
            if (btn.IsEmpty)
            {
                continue;
            }

            if (_hot is (Group hg, string k) && hg == grp && k == key)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(capFore, 40), btn, S(3f), CornerShape);
            }

            GlyphPainter.Draw(g, glyph, btn, capFore, S(key == "close" ? 9f : 11f));
        }

        using (var p = new Pen(ColorUtil.Blend(GroupBack, t.Border, 0.8f)))
        {
            g.DrawRectangle(p, grp.Bounds.Left, grp.Bounds.Top, grp.Bounds.Width - 1, grp.Bounds.Height - 1);
        }

        foreach (var (pane, tab, _) in grp.TabRects)
        {
            bool sel = pane == grp.Active;
            bool hot = ReferenceEquals(_hot, pane);
            if (sel)
            {
                using (var b = new SolidBrush(GroupBack))
                {
                    g.FillRectangle(b, tab);
                }
            }
            else if (hot)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 18), tab, S(3f), CornerShape);
            }

            if (sel)
            {
                using (var b = new SolidBrush(t.Accent))
                {
                    g.FillRectangle(b, tab.Left + S(4), tab.Bottom - S(2), tab.Width - S(8), S(2));
                }
            }

            TextRenderer.DrawText(
                g,
                pane.Text,
                Font,
                tab,
                sel ? t.Text : t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    private void PaintDocumentGroup(Graphics g, Group grp)
    {
        var t = Theme;
        using (var b = new SolidBrush(ColorUtil.Blend(DockBack, GroupBack, 0.5f)))
        {
            g.FillRectangle(b, grp.Tabs);
        }

        using (var b = new SolidBrush(GroupBack))
        {
            g.FillRectangle(b, grp.Content);
        }

        foreach (var (pane, tab, close) in grp.TabRects)
        {
            bool sel = pane == grp.Active;
            bool hot = ReferenceEquals(_hot, pane) || (_hot is (XDockPane hp, string) && hp == pane);
            if (sel)
            {
                using var b = new SolidBrush(GroupBack);
                g.FillRectangle(b, tab);
                // only the active document group gets the accent line (like VS)
                using var a = new SolidBrush(grp == _docGroup ? t.Accent : ColorUtil.WithAlpha(t.TextMuted, 120));
                g.FillRectangle(a, tab.Left, tab.Top, tab.Width, S(2));
            }
            else if (hot)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 16), Rectangle.Inflate(tab, -S(1), -S(2)), S(4f), CornerShape);
            }

            int x = tab.Left + S(10);
            if (pane.Glyph.Length > 0 || pane.Image != null)
            {
                GlyphPainter.DrawIcon(
                    g,
                    pane.Image,
                    pane.Glyph,
                    new Rectangle(x, tab.Top, S(16), tab.Height),
                    sel ? t.Accent : t.TextMuted,
                    S(13f));
                x += S(22);
            }

            int right = close.IsEmpty ? tab.Right - S(8) : close.Left - S(2);
            TextRenderer.DrawText(g, pane.Text, Font, Rectangle.FromLTRB(x, tab.Top, right, tab.Bottom), sel ? t.Text : t.TextMuted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (pane.IsPinned && !close.IsEmpty)
            {
                bool hotPin = _hot is (XDockPane pp, string pk) && pp == pane && pk == "close";
                if (hotPin)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 30), close, S(3f), CornerShape);
                }

                GlyphPainter.Draw(g, "E840", close, sel ? t.Accent : t.TextMuted, S(10f)); // pinned
            }
            else if (!close.IsEmpty && (sel || hot || pane.IsModified))
            {
                bool hotClose = _hot is (XDockPane cp, string ck) && cp == pane && ck == "close";
                if (hotClose)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 30), close, S(3f), CornerShape);
                }

                if (pane.IsModified && !hot && !sel)
                {
                    Painter.FillShape(g, t.TextMuted, Rectangle.Inflate(close, -S(6), -S(6)), S(3f), CornerShape);
                }
                else
                {
                    GlyphPainter.Draw(g, "E8BB", close, sel ? t.Text : t.TextMuted, S(9f));
                }
            }
        }

        if (!grp.ListButton.IsEmpty)
        {
            if (_hot is (Group lg, string lk) && lg == grp && lk == "list")
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 20), grp.ListButton, S(3f), CornerShape);
            }

            Painter.Chevron(g, t.TextMuted, grp.ListButton, S(8f), ArrowDirection.Down, S(1.3f));
        }

        if (grp.Panes.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                DesignMode ? "Document area: add documents with the smart tag" : "No open documents",
                Font,
                grp.Content,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    #endregion

    #region Hit testing & mouse

    private object? HitTest(Point p)
    {
        foreach (var (pane, tab, _) in _stripTabs)
        {
            if (tab.Contains(p))
            {
                return pane;
            }
        }

        foreach (var (side, index, region, r) in _splitters)
        {
            if (r.Contains(p))
            {
                return ("split", side, index, region);
            }
        }

        foreach (var grp in _groups)
        {
            if (!grp.Bounds.Contains(p))
            {
                continue;
            }

            if (grp.IsDocument)
            {
                if (grp.ListButton.Contains(p))
                {
                    return (grp, "list");
                }

                foreach (var (pane, tab, close) in grp.TabRects)
                {
                    if (close.Contains(p))
                    {
                        return (pane, "close");
                    }

                    if (tab.Contains(p))
                    {
                        return pane;
                    }
                }

                return null;
            }

            if (grp.CloseButton.Contains(p))
            {
                return (grp, "close");
            }

            if (grp.PinButton.Contains(p))
            {
                return (grp, "pin");
            }

            if (grp.Caption.Contains(p))
            {
                return grp;
            }

            foreach (var (pane, tab, _) in grp.TabRects)
            {
                if (tab.Contains(p))
                {
                    return pane;
                }
            }
        }

        return null;
    }

    internal bool IsDesignerHit(Point client) => HitTest(client) != null;

    private (DockState Side, int Index, bool Region, int StartPos, int StartSize, float W1, float W2)? _resize;
    private XDockPane? _dragArmed;
    private Point _dragStart;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_resize is { } rs)
        {
            DoResize(rs, e.Location);
            return;
        }

        if (_dragArmed != null && e.Button == MouseButtons.Left &&
            (Math.Abs(e.X - _dragStart.X) > SystemInformation.DragSize.Width * 2
                || Math.Abs(e.Y - _dragStart.Y) > SystemInformation.DragSize.Height * 2))
        {
            var pane = _dragArmed;
            _dragArmed = null;
            // dragging a document tab sideways inside the strip reorders it; anything else floats it
            if (pane.IsDocument && GroupOf(pane) is { } dg && dg.Tabs.Contains(e.Location))
            {
                _dragArmed = pane;
                ReorderDocument(pane, e.X);
                return;
            }

            if (pane.AllowFloat && !DesignMode)
            {
                BeginFloatDrag(pane, PointToScreen(e.Location));
            }

            return;
        }

        var hit = HitTest(e.Location);
        Cursor = hit switch
        {
            ValueTuple<string, DockState, int, bool> s => (s.Item4 ? !s.Item2.IsVertical() : StackVertical(s.Item2))
                ? Cursors.HSplit
                : Cursors.VSplit,
            _ => Cursors.Default,
        };
        if (!Equals(hit, _hot))
        {
            _hot = hit;
            Invalidate();
            if (hit is XDockPane { ToolTipText.Length: > 0 } tp)
            {
                (_tip ??= new XToolTip()).Show(tp.ToolTipText, this, e.X + S(12), e.Y + S(18), 2500);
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
        _hot = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var hit = HitTest(e.Location);
        if (hit is not XDockPane sp || !sp.DockState.IsAutoHide())
        {
            HideFlyout();
        }

        if (DesignMode)
        {
            if (hit is ValueTuple<string, DockState, int, bool> ds)
            {
                StartResize(ds.Item2, ds.Item3, ds.Item4, e.Location);
            }

            var pane = hit switch
            {
                XDockPane p => p,
                Group g => g.Active,
                _ => null
            };
            if (pane != null)
            {
                _activeInGroup[(pane.DockState, pane.DockGroup)] = pane;
                Relayout();
                if (GetService(typeof(System.ComponentModel.Design.ISelectionService)) is System.ComponentModel.Design.ISelectionService sel)
                {
                    sel.SetSelectedComponents(new[] { pane });
                }
            }

            return;
        }

        if (e.Button == MouseButtons.Middle && hit is XDockPane mp && mp.IsDocument)
        {
            ClosePane(mp);
            return;
        }

        if (e.Button == MouseButtons.Right && hit is XDockPane rp)
        {
            ActivatePane(rp);
            ShowPaneMenu(rp, e.Location);
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        switch (hit)
        {
            case ValueTuple<string, DockState, int, bool> s:
                StartResize(s.Item2, s.Item3, s.Item4, e.Location);
                break;
            case ValueTuple<Group, string> gb when gb.Item2 == "close" && gb.Item1.Active != null:
                ClosePane(gb.Item1.Active);
                break;
            case ValueTuple<Group, string> gb when gb.Item2 == "pin" && gb.Item1.Active != null:
                ToggleAutoHide(gb.Item1.Active);
                break;
            case ValueTuple<XDockPane, string> pc when pc.Item1.IsPinned:
                pc.Item1.IsPinned = false;
                break; // the pin unpins
            case ValueTuple<XDockPane, string> pc:
                ClosePane(pc.Item1);
                break;
            case ValueTuple<Group, string> gl when gl.Item2 == "list":
                ShowDocumentList(gl.Item1);
                break;
            case Group grp when grp.Active != null:
                ActivatePane(grp.Active);
                if (e.Clicks >= 2)
                {
                    ToggleFloat(grp.Active);
                }
                else
                {
                    _dragArmed = grp.Active;
                    _dragStart = e.Location;
                }

                break;
            case XDockPane pane when pane.DockState.IsAutoHide():
                if (_flyoutPane == pane && !_flyClosing)
                {
                    HideFlyout();
                }
                else
                {
                    OpenFlyout(pane);
                }

                break;
            case XDockPane pane:
                ActivatePane(pane);
                if (e.Clicks >= 2 && !pane.IsDocument)
                {
                    ToggleFloat(pane);
                }
                else
                {
                    _dragArmed = pane;
                    _dragStart = e.Location;
                }

                break;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragArmed = null;
        if (_resize is { } rs && DesignMode)
        {
            string? prop = rs.Region ? rs.Side switch
            {
                DockState.DockLeft => nameof(LeftSize),
                DockState.DockRight => nameof(RightSize),
                DockState.DockTop => nameof(TopSize),
                _ => nameof(BottomSize)
            } : null;
            if (prop != null)
            {
                TypeDescriptor.GetProperties(this)[prop]!.SetValue(this, TypeDescriptor.GetProperties(this)[prop]!.GetValue(this));
            }
        }

        _resize = null;
    }

    private void StartResize(DockState side, int index, bool region, Point p)
    {
        bool vertical = region ? side.IsVertical() : StackVertical(side);
        int pos = (region ? vertical : !vertical) ? p.X : p.Y;
        int size = side switch
        {
            DockState.DockLeft => _leftSize,
            DockState.DockRight => _rightSize,
            DockState.DockTop => _topSize,
            _ => _bottomSize
        };
        float w1 = 1;
        float w2 = 1;
        if (!region)
        {
            var groups = _groups.Where(g => g.State == side).ToList();
            w1 = groups[index].Bounds.Width * (vertical ? 0 : 1) + groups[index].Bounds.Height * (vertical ? 1 : 0);
            w2 = groups[index + 1].Bounds.Width * (vertical ? 0 : 1) + groups[index + 1].Bounds.Height * (vertical ? 1 : 0);
        }

        _resize = (side, index, region, pos, size, w1, w2);
    }

    private void DoResize((DockState Side, int Index, bool Region, int StartPos, int StartSize, float W1, float W2) rs, Point p)
    {
        bool vertical = rs.Region ? rs.Side.IsVertical() : StackVertical(rs.Side);
        if (rs.Region)
        {
            int delta = (int)Math.Round(((vertical ? p.X : p.Y) - rs.StartPos) * 96f / DeviceDpi);
            int sign = rs.Side is DockState.DockLeft or DockState.DockTop ? 1 : -1;
            int v = Math.Max(60, rs.StartSize + sign * delta);
            switch (rs.Side)
            {
                case DockState.DockLeft:
                    _leftSize = v;
                    break;
                case DockState.DockRight:
                    _rightSize = v;
                    break;
                case DockState.DockTop:
                    _topSize = v;
                    break;
                default:
                    _bottomSize = v;
                    break;
            }
        }
        else
        {
            var groups = _groups.Where(g => g.State == rs.Side).ToList();
            int delta = (vertical ? p.Y : p.X) - rs.StartPos;
            float a = Math.Max(S(40), rs.W1 + delta);
            float b = Math.Max(S(40), rs.W2 - delta);
            _weights[(rs.Side, groups[rs.Index].No)] = a;
            _weights[(rs.Side, groups[rs.Index + 1].No)] = b;
            for (int i = 0; i < groups.Count; i++)
            {
                if (i != rs.Index && i != rs.Index + 1)
                {
                    _weights[(rs.Side, groups[i].No)] = vertical ? groups[i].Bounds.Height : groups[i].Bounds.Width;
                }
            }
        }

        Relayout();
    }

    private Group? GroupOf(XDockPane pane) => _groups.FirstOrDefault(g => g.Panes.Contains(pane));

    private void ReorderDocument(XDockPane pane, int x)
    {
        var grp = GroupOf(pane);
        if (grp == null)
        {
            return;
        }

        var target = grp.TabRects.FirstOrDefault(t => x >= t.Tab.Left && x < t.Tab.Right).Pane;
        if (target == null || target == pane || target.IsPinned != pane.IsPinned)
        {
            return; // pinned and unpinned tabs stay apart
        }

        var docs = grp.Panes.ToList();
        int from = docs.IndexOf(pane);
        int to = docs.IndexOf(target);
        docs.RemoveAt(from);
        docs.Insert(to, pane);
        for (int i = 0; i < docs.Count; i++)
        {
            docs[i].DockOrder = i;
        }
    }

    private void ShowDocumentList(Group grp)
    {
        var menu = new XContextMenuStrip();
        foreach (var p in grp.Panes)
        {
            var pane = p;
            menu.Items.Add(new ToolStripMenuItem(
                p.Text + (p.IsModified ? " •" : ""),
                null,
                (_, _) => ActivatePane(pane))
            { Checked = p == grp.Active });
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, new Point(grp.ListButton.Right - menu.Width, grp.ListButton.Bottom));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (PresetKey(keyData))
        {
            return true;
        }

        var docs = Documents.ToList();
        if (_useSwitcher && ContainsFocus && _panes.Any(p => p.DockState != DockState.Hidden))
        {
            if (keyData == (Keys.Control | Keys.Tab))
            {
                ShowWindowSwitcher();
                return true;
            }

            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab))
            {
                ShowWindowSwitcher(reverse: true);
                return true;
            }
        }

        if (docs.Count > 0 && ContainsFocus)
        {
            int i = ActiveDocument == null ? -1 : docs.IndexOf(ActiveDocument);
            if (keyData == (Keys.Control | Keys.Tab))
            {
                ActivatePane(docs[(i + 1) % docs.Count]);
                return true;
            }

            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab))
            {
                ActivatePane(docs[(i - 1 + docs.Count) % docs.Count]);
                return true;
            }

            if (keyData == (Keys.Control | Keys.F4) && ActiveDocument != null)
            {
                ClosePane(ActiveDocument);
                return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var f in _floats.Values.Distinct().ToList())
            {
                f.Dispose();
            }

            _floats.Clear();
            _tip?.Dispose();
            _guides?.Dispose();
            _preview?.Dispose();
        }

        base.Dispose(disposing);
    }
}
