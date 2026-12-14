using System.Globalization;
using System.Xml.Linq;
using XUI.Drawing;
using static XUI.Native.NativeMethods;

namespace XUI.Docking;

public partial class XDockPanel
{
    private readonly Dictionary<XDockPane, DockFloatForm> _floats = [];
    private DockGuideOverlay? _guides;
    private DockPreviewForm? _preview;
    private GuideHit _guideHit;
    private DockFlyout? _flyout;
    private XDockPane? _flyoutPane;

    #region Floating

    /// <summary>
    /// Puts a Float pane into a floating window; Float panes with the same DockGroup share one tabbed window.
    /// </summary>
    private void StartFloat(XDockPane pane)
    {
        if (_floats.ContainsKey(pane))
        {
            return;
        }

        bool doc = pane.IsFloatingDocument;
        var mate = _floats.FirstOrDefault(kv => kv.Key.DockGroup == pane.DockGroup
            && kv.Value.IsDocumentWindow == doc
            && !kv.Value.IsDisposed).Value;
        if (mate != null)
        {
            Reparent(pane, mate.Host);
            _floats[pane] = mate;
            mate.AddPane(pane);
            return;
        }

        var b = pane.FloatBounds;
        if (b.IsEmpty)
        {
            var c = Cursor.Position;
            b = doc ? new Rectangle(c.X - S(200), c.Y - S(16), S(720), S(520)) : new Rectangle(c.X - S(120), c.Y - S(16), S(340), S(420));
        }

        var form = new DockFloatForm(this, doc) { Bounds = b };
        _floats[pane] = form;
        Reparent(pane, form.Host);
        form.AddPane(pane);
        var owner = FindForm();
        if (owner != null)
        {
            form.Show(owner);
        }
        else
        {
            form.Show();
        }

        form.Bounds = b;
    }

    private void EndFloat(XDockPane pane)
    {
        if (!_floats.Remove(pane, out var form))
        {
            return;
        }

        pane.FloatBounds = form.Bounds;
        form.RemovePane(pane);
        Reparent(pane, this);
        pane.Dock = DockStyle.None;
        if (form.Panes.Count == 0)
        {
            form.CloseByPanel();
        }
    }

    /// <summary>
    /// A DockGroup number no floating window uses yet.
    /// </summary>
    private int NewFloatGroup() => _panes.Where(p => p.DockState == DockState.Float).Select(p => p.DockGroup).DefaultIfEmpty(-1).Max() + 1;

    /// <summary>
    /// Floats the pane in its own window under the cursor and hands it to the OS move loop (dock guides appear).
    /// Works for docked panes and for tabs torn out of a tabbed floating window.
    /// </summary>
    private void BeginFloatDrag(XDockPane pane, Point screen)
    {
        int w = Math.Max(S(260), pane.Width);
        int h = Math.Max(S(220), pane.Height);
        var bounds = new Rectangle(screen.X - Math.Min(S(120), w / 3), screen.Y - S(15), w, h);
        int group = NewFloatGroup();
        if (pane.DockState == DockState.Float)
        {
            EndFloat(pane);
            pane.SetGroupSilently(group);
            pane.FloatBounds = bounds;
            StartFloat(pane);
        }
        else
        {
            pane.PrepareFloat(group);
            pane.FloatBounds = bounds;
            pane.DockState = DockState.Float;
        }

        if (!_floats.TryGetValue(pane, out var form))
        {
            return;
        }

        form.Update();
        ReleaseCapture();
        SendMessage(form.Handle, WM_NCLBUTTONDOWN, HTCAPTION, IntPtr.Zero); // modal until the drag ends
    }

    private DockFloatForm? _mergeTarget;

    internal void OnFloatMoving(DockFloatForm form)
    {
        if (DesignMode)
        {
            return;
        }

        var screenPanel = RectangleToScreen(ClientRectangle);
        _guides ??= new DockGuideOverlay();
        _preview ??= new DockPreviewForm();
        var cursor = Cursor.Position;

        // another floating window under the cursor offers a "tab into it" guide
        // only a window of the same kind: documents tab into document windows, tool windows into tool windows
        _mergeTarget = _floats.Values
            .Distinct()
            .FirstOrDefault(f => f != form
                && f.Visible
                && !f.IsDisposed
                && f.IsDocumentWindow == form.IsDocumentWindow
                && f.Bounds.Contains(cursor));
        var overlay = _mergeTarget == null ? screenPanel : Rectangle.Union(screenPanel, _mergeTarget.Bounds);
        if (_guides.Bounds != overlay)
        {
            _guides.Bounds = overlay;
        }

        _guides.ShowNoActivate();

        List<(GuideKind Kind, Rectangle Rect)> geom;
        Group? hoverGroup = null;
        if (_mergeTarget != null)
        {
            int g = S(34);
            var b = _mergeTarget.Bounds;
            geom = [(GuideKind.Center, new Rectangle(b.Left + (b.Width - g) / 2, b.Top + (b.Height - g) / 2, g, g))];
        }
        else
        {
            hoverGroup = _groups.FirstOrDefault(g => RectangleToScreen(g.Bounds).Contains(cursor));
            geom = GuideGeometry(screenPanel, hoverGroup);
        }

        _guideHit = new GuideHit(GuideKind.None, null);
        foreach (var (kind, rect) in geom)
        {
            if (rect.Contains(cursor))
            {
                _guideHit = new GuideHit(
                    kind,
                    kind is GuideKind.EdgeLeft or GuideKind.EdgeRight or GuideKind.EdgeTop or GuideKind.EdgeBottom ? null : hoverGroup);
                break;
            }
        }

        _guides.SetGuides(
            geom.Select(g => (g.Kind, new Rectangle(g.Rect.X - overlay.X, g.Rect.Y - overlay.Y, g.Rect.Width, g.Rect.Height))).ToList(),
            _guideHit.Kind);
        if (_guideHit.Kind == GuideKind.None)
        {
            _preview.Hide();
        }
        else
        {
            _preview.Bounds = _mergeTarget != null ? _mergeTarget.Bounds : PreviewRect(_guideHit);
            _preview.ShowNoActivate();
            _guides.BringToFrontNoActivate();
        }
    }

    internal void OnFloatMoveEnd(DockFloatForm form)
    {
        _guides?.Hide();
        _preview?.Hide();
        var hit = _guideHit;
        var target = _mergeTarget;
        _guideHit = default;
        _mergeTarget = null;
        if (hit.Kind == GuideKind.None)
        {
            return;
        }

        var panes = form.Panes.ToList();
        var active = form.ActivePane;
        if (target != null)
        {
            BeginInvoke(() => MergeFloat(panes, target, active));
        }
        else
        {
            BeginInvoke(() => DockAll(panes, hit, active));
        }
    }

    /// <summary>
    /// Docks every pane of a floating window: the first by the guide, the rest as tabs beside it.
    /// </summary>
    private void DockAll(List<XDockPane> panes, GuideHit hit, XDockPane? active)
    {
        if (panes.Count == 0)
        {
            return;
        }

        DockByGuide(panes[0], hit);
        foreach (var p in panes.Skip(1))
        {
            DockAsTab(p, panes[0]);
        }

        if (active != null)
        {
            ActivatePane(active);
        }
    }

    /// <summary>
    /// Moves panes into another floating window as tabs.
    /// </summary>
    private void MergeFloat(List<XDockPane> panes, DockFloatForm target, XDockPane? active)
    {
        if (target.IsDisposed || target.Panes.Count == 0)
        {
            return;
        }

        int group = target.Panes[0].DockGroup;
        foreach (var p in panes)
        {
            EndFloat(p);
            p.SetGroupSilently(group);
            p.DockOrder = target.Panes.Count;
            StartFloat(p);
        }

        if (active != null)
        {
            target.SelectPane(active);
        }

        target.Activate();
    }

    internal void TearOutFloat(XDockPane pane, Point screen)
    {
        if (FloatMates(pane).Count > 1)
        {
            BeginFloatDrag(pane, screen);
        }
    }

    /// <summary>
    /// Moves a floating pane out of a shared window into a window of its own (offset a little).
    /// </summary>
    public void MoveToNewFloatingWindow(XDockPane pane)
    {
        if (pane.DockState != DockState.Float || FloatMates(pane).Count < 2)
        {
            return;
        }

        var old = _floats[pane].Bounds;
        EndFloat(pane);
        pane.SetGroupSilently(NewFloatGroup());
        pane.FloatBounds = new Rectangle(old.X + S(30), old.Y + S(30), old.Width, old.Height);
        StartFloat(pane);
        ActivatePane(pane);
    }

    /// <summary>
    /// Floating document windows, each with its documents (empty when none float).
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    public IReadOnlyList<IReadOnlyList<XDockPane>> FloatingDocumentWindows => _floats.Values
        .Distinct()
        .Where(f => f.IsDocumentWindow && !f.IsDisposed)
        .Select(f => (IReadOnlyList<XDockPane>)f.Panes.ToList())
        .ToList();

    internal Form? FloatWindowOf(XDockPane pane) => _floats.TryGetValue(pane, out var f) ? f : null;

    /// <summary>
    /// Panes sharing a floating window with this one (including itself).
    /// </summary>
    public IReadOnlyList<XDockPane> FloatMates(XDockPane pane) => _floats.TryGetValue(pane, out var f) ? f.Panes.ToList() : [pane];

    private List<(GuideKind Kind, Rectangle Rect)> GuideGeometry(Rectangle panel, Group? hover)
    {
        int g = S(34);
        int m = S(10);
        var list = new List<(GuideKind, Rectangle)>
        {
            (GuideKind.EdgeLeft, new Rectangle(panel.Left + m, panel.Top + (panel.Height - g) / 2, g, g)),
            (GuideKind.EdgeRight, new Rectangle(panel.Right - m - g, panel.Top + (panel.Height - g) / 2, g, g)),
            (GuideKind.EdgeTop, new Rectangle(panel.Left + (panel.Width - g) / 2, panel.Top + m, g, g)),
            (GuideKind.EdgeBottom, new Rectangle(panel.Left + (panel.Width - g) / 2, panel.Bottom - m - g, g, g)),
        };
        if (hover != null)
        {
            var b = RectangleToScreen(hover.Bounds);
            var c = new Rectangle(b.Left + (b.Width - g) / 2, b.Top + (b.Height - g) / 2, g, g);
            int step = g + S(4);
            list.Add((GuideKind.Center, c));
            list.Add((GuideKind.SplitLeft, c with
            {
                X = c.X - step
            }));
            list.Add((GuideKind.SplitRight, c with
            {
                X = c.X + step
            }));
            list.Add((GuideKind.SplitTop, c with
            {
                Y = c.Y - step
            }));
            list.Add((GuideKind.SplitBottom, c with
            {
                Y = c.Y + step
            }));
        }

        return list;
    }

    private Rectangle PreviewRect(GuideHit hit)
    {
        var area = RectangleToScreen(_contentArea);
        if (hit.Group == null || hit.Kind is GuideKind.EdgeLeft or GuideKind.EdgeRight or GuideKind.EdgeTop or GuideKind.EdgeBottom)
        {
            return hit.Kind switch
            {
                GuideKind.EdgeLeft => new Rectangle(area.Left, area.Top, S(_leftSize), area.Height),
                GuideKind.EdgeRight => new Rectangle(area.Right - S(_rightSize), area.Top, S(_rightSize), area.Height),
                GuideKind.EdgeTop => new Rectangle(area.Left, area.Top, area.Width, S(_topSize)),
                _ => new Rectangle(area.Left, area.Bottom - S(_bottomSize), area.Width, S(_bottomSize)),
            };
        }

        var b = RectangleToScreen(hit.Group.Bounds);
        return hit.Kind switch
        {
            GuideKind.Center => b,
            GuideKind.SplitLeft => b with { Width = b.Width / 2 },
            GuideKind.SplitRight => new Rectangle(b.Left + b.Width / 2, b.Top, b.Width - b.Width / 2, b.Height),
            GuideKind.SplitTop => b with { Height = b.Height / 2 },
            _ => new Rectangle(b.Left, b.Top + b.Height / 2, b.Width, b.Height - b.Height / 2),
        };
    }

    private static DockState EdgeState(GuideKind k) => k switch
    {
        GuideKind.EdgeLeft or GuideKind.SplitLeft => DockState.DockLeft,
        GuideKind.EdgeRight or GuideKind.SplitRight => DockState.DockRight,
        GuideKind.EdgeTop or GuideKind.SplitTop => DockState.DockTop,
        _ => DockState.DockBottom,
    };

    /// <summary>
    /// Docks a pane as if dropped on a guide (also usable from code).
    /// </summary>
    internal void DockByGuide(XDockPane pane, GuideHit hit)
    {
        var g = hit.Group;
        if (g != null
            && g.IsDocument
            && hit.Kind is GuideKind.SplitLeft or GuideKind.SplitRight or GuideKind.SplitTop or GuideKind.SplitBottom)
        {
            // new document tab group beside / above / below the target group
            var orientation = hit.Kind is GuideKind.SplitLeft or GuideKind.SplitRight ? Orientation.Horizontal : Orientation.Vertical;
            if (DocumentGroupCount <= 1)
            {
                DocumentSplitOrientation = orientation;
            }

            bool before = hit.Kind is GuideKind.SplitLeft or GuideKind.SplitTop;
            int at = before ? g.No : g.No + 1;
            foreach (var p in _panes.Where(p => p != pane && p.IsDocument && p.DockGroup >= at))
            {
                p.SetGroupSilently(p.DockGroup + 1);
            }

            pane.SetGroupSilently(at);
            pane.DockOrder = 0;
            pane.DockState = DockState.Document;
            pane.DockGroup = at;
            ActivatePane(pane);
            return;
        }

        if (hit.Kind == GuideKind.Center && g != null)
        {
            pane.DockGroup = g.No;
            pane.DockOrder = NextOrder(g.State, pane.DockGroup);
            pane.DockState = g.State;
        }
        else if (g != null && !g.IsDocument && hit.Kind != GuideKind.Center &&
                 (g.State.IsVertical()
                     ? hit.Kind is GuideKind.SplitTop or GuideKind.SplitBottom
                     : hit.Kind is GuideKind.SplitLeft or GuideKind.SplitRight))
        {
            // split along the region's stacking axis: insert a new group before/after the target
            bool before = hit.Kind is GuideKind.SplitTop or GuideKind.SplitLeft;
            int at = before ? g.No : g.No + 1;
            foreach (var p in _panes.Where(p => p != pane && p.DockState == g.State && p.DockGroup >= at))
            {
                p.DockGroup++;
            }

            pane.DockGroup = at;
            pane.DockOrder = 0;
            pane.DockState = g.State;
        }
        else
        {
            var side = EdgeState(hit.Kind);
            pane.DockGroup = _panes.Where(p => p != pane && p.DockState == side).Select(p => p.DockGroup).DefaultIfEmpty(-1).Max() + 1;
            pane.DockOrder = 0;
            pane.DockState = side;
        }

        ActivatePane(pane);
    }

    /// <summary>
    /// Docks a pane into another pane's group as a tab.
    /// </summary>
    public void DockAsTab(XDockPane pane, XDockPane target)
    {
        if (pane == target)
        {
            return;
        }

        if (target.DockState == DockState.Float)
        {
            bool paneIsDoc = pane.IsDocument || pane.IsFloatingDocument;
            if (paneIsDoc != target.IsFloatingDocument)
            {
                // documents and tool windows don't share a floating window: float it on its own instead
                if (pane.DockState != DockState.Float)
                {
                    ToggleFloat(pane);
                }

                ActivatePane(pane);
                return;
            }

            // join the target's floating window as a tab
            if (pane.DockState == DockState.Float)
            {
                EndFloat(pane);
            }

            pane.DockOrder = target.DockOrder + 1;
            if (pane.DockState == DockState.Float)
            {
                pane.SetGroupSilently(target.DockGroup);
                StartFloat(pane);
            }
            else
            {
                pane.PrepareFloat(target.DockGroup);
                pane.DockState = DockState.Float;
            }

            ActivatePane(pane);
            return;
        }

        pane.DockGroup = target.DockGroup;
        pane.DockOrder = NextOrder(target.DockState, target.DockGroup);
        pane.DockState = target.DockState;
        ActivatePane(pane);
    }

    private void PaintDropHint(Graphics g)
    {
    }

    #endregion

    #region Auto-hide fly-out

    private AnimatedValue? _flyAnimField;

    private AnimatedValue FlyAnim => _flyAnimField ??= CreateAnimation(0);

    private bool _flyClosing;
    private bool _animateFlyouts = true;
    private int _flyDuration = 180;

    /// <summary>
    /// Auto-hide fly-outs slide in and out.
    /// </summary>
    [System.ComponentModel.Category("Behavior"), System.ComponentModel.DefaultValue(true)]
    public bool AnimateAutoHide
    {
        get => _animateFlyouts;
        set => _animateFlyouts = value;
    }

    /// <summary>
    /// Slide duration of auto-hide fly-outs in milliseconds.
    /// </summary>
    [System.ComponentModel.Category("Behavior"), System.ComponentModel.DefaultValue(180)]
    public int AutoHideAnimationDuration
    {
        get => _flyDuration;
        set => _flyDuration = Math.Clamp(value, 0, 2000);
    }

    private bool FlyAnimated => _animateFlyouts && _flyDuration > 0 && !DesignMode && SystemInformation.IsMenuAnimationEnabled;

    private void OpenFlyout(XDockPane pane)
    {
        bool reopen = _flyoutPane == pane && _flyClosing;
        if (_flyoutPane != pane)
        {
            CloseFlyout();
        }

        if (DesignMode)
        {
            return;
        }

        _flyClosing = false;
        _flyout ??= new DockFlyout(this);
        if (_flyout.Parent != this)
        {
            Controls.Add(_flyout);
        }

        if (!reopen)
        {
            _flyoutPane = pane;
            _flyout.Pane = pane;
            Reparent(pane, _flyout);
            pane.Visible = true;
            pane.Leave += FlyoutPane_Leave;
            if (FlyAnimated)
            {
                FlyAnim.Snap(0);
            }
            else
            {
                FlyAnim.Snap(1);
            }
        }

        FlyAnim.AnimateTo(1, FlyAnimated ? _flyDuration : 0);
        _flyout.Visible = true;
        PositionFlyout();
        _flyout.BringToFront();
        SetActive(pane, focus: true);
        Invalidate();
    }

    private void FlyoutPane_Leave(object? sender, EventArgs e) => BeginInvoke(() =>
    {
        if (_flyout != null && !_flyout.ContainsFocus)
        {
            HideFlyout();
        }
    });

    /// <summary>
    /// Slides the fly-out away (instant when animation is off).
    /// </summary>
    private void HideFlyout()
    {
        if (_flyoutPane == null || _flyClosing)
        {
            return;
        }

        if (!FlyAnimated)
        {
            CloseFlyout();
            return;
        }

        _flyClosing = true;
        FlyAnim.AnimateTo(0, _flyDuration * 4 / 5);
        Invalidate();
    }

    /// <summary>
    /// Advances the slide; runs from the panel's paint loop while the animation is live.
    /// </summary>
    private void StepFlyout()
    {
        if (_flyoutPane == null)
        {
            return;
        }

        if (FlyAnim.IsAnimating || _flyout?.Region != null)
        {
            PositionFlyout();
        }

        if (_flyClosing && !FlyAnim.IsAnimating)
        {
            BeginInvoke(() =>
            {
                if (_flyClosing)
                {
                    CloseFlyout();
                }
            });
        }
    }

    /// <summary>
    /// Closes the fly-out immediately.
    /// </summary>
    private void CloseFlyout()
    {
        if (_flyoutPane == null || _flyout == null)
        {
            return;
        }

        var pane = _flyoutPane;
        _flyoutPane = null;
        _flyClosing = false;
        FlyAnim.Snap(0);
        pane.Leave -= FlyoutPane_Leave;
        Reparent(pane, this);
        pane.Visible = false;
        _flyout.Pane = null;
        _flyout.Visible = false;
        _flyout.Region = null;
        Relayout();
    }

    private void PositionFlyout()
    {
        if (_flyout == null || _flyoutPane == null)
        {
            return;
        }

        var a = _contentArea;
        var side = _flyoutPane.DockState;
        var full = side switch
        {
            DockState.AutoHideLeft => new Rectangle(a.Left, a.Top, Math.Min(S(_leftSize), a.Width), a.Height),
            DockState.AutoHideRight => new Rectangle(
                a.Right - Math.Min(S(_rightSize), a.Width),
                a.Top,
                Math.Min(S(_rightSize), a.Width),
                a.Height),
            DockState.AutoHideTop => new Rectangle(a.Left, a.Top, a.Width, Math.Min(S(_topSize), a.Height)),
            _ => new Rectangle(a.Left, a.Bottom - Math.Min(S(_bottomSize), a.Height), a.Width, Math.Min(S(_bottomSize), a.Height)),
        };
        float v = Math.Clamp(FlyAnim.Value, 0f, 1f);
        // slide from the strip: shift by the hidden part and clip what lies outside the content area
        int hiddenW = (int)Math.Round(full.Width * (1 - v));
        int hiddenH = (int)Math.Round(full.Height * (1 - v));
        var r = side switch
        {
            DockState.AutoHideLeft => full with { X = full.X - hiddenW },
            DockState.AutoHideRight => full with { X = full.X + hiddenW },
            DockState.AutoHideTop => full with { Y = full.Y - hiddenH },
            _ => full with { Y = full.Y + hiddenH },
        };
        bool sizeChanged = _flyout.Size != r.Size;
        _flyout.Bounds = r;
        if (v >= 1f)
        {
            if (_flyout.Region != null)
            {
                _flyout.Region = null;
            }
        }
        else
        {
            var vis = Rectangle.Intersect(r, a);
            vis.Offset(-r.X, -r.Y);
            if (vis.Width <= 0 || vis.Height <= 0)
            {
                vis = new Rectangle(0, 0, 1, 1);
            }

            var old = _flyout.Region;
            _flyout.Region = new Region(vis);
            old?.Dispose();
        }

        if (sizeChanged)
        {
            _flyout.LayoutPane();
        }

        _flyout.Update();
    }

    #endregion

    #region Layout persistence

    /// <summary>
    /// Serializes the layout (sizes and every pane's state, group, order and float bounds) to XML.
    /// </summary>
    public string SaveLayout()
    {
        var root = new XElement("DockLayout",
            new XAttribute("left", _leftSize), new XAttribute("right", _rightSize), new XAttribute("top", _topSize), new XAttribute(
                "bottom",
                _bottomSize),
            new XAttribute("active", _activePane?.Name ?? ""),
            _panes.Select(p => new XElement("Pane",
                new XAttribute("name", p.Name), new XAttribute("state", p.DockState), new XAttribute("last", p.LastDockedState),
                new XAttribute("group", p.DockGroup), new XAttribute("order", p.DockOrder), new XAttribute("pinned", p.IsPinned),
                new XAttribute(
                    "float",
                    p.FloatBounds.IsEmpty
                        ? ""
                        : string.Join(",", p.FloatBounds.X, p.FloatBounds.Y, p.FloatBounds.Width, p.FloatBounds.Height)),
                new XAttribute("activeInGroup", _activeInGroup.TryGetValue((p.DockState, p.DockGroup), out var a) && a == p))),
            _weights.Select(w => new XElement(
                "Weight",
                new XAttribute("state", w.Key.Item1),
                new XAttribute("group", w.Key.Item2),
                new XAttribute("value", w.Value.ToString(CultureInfo.InvariantCulture)))));
        return root.ToString();
    }

    /// <summary>
    /// Applies a layout produced by SaveLayout. Panes are matched by Name; unknown names are ignored.
    /// </summary>
    public void LoadLayout(string xml) => LoadLayout(xml, includeDocuments: true);

    /// <summary>
    /// Applies a layout. <paramref name="includeDocuments"/> false leaves documents where they are (layout presets).
    /// </summary>
    public void LoadLayout(string xml, bool includeDocuments)
    {
        var root = XElement.Parse(xml);
        int I(XElement e, string n, int d) => int.TryParse((string?)e.Attribute(n), out var v) ? v : d;
        _leftSize = I(root, "left", _leftSize);
        _rightSize = I(root, "right", _rightSize);
        _topSize = I(root, "top", _topSize);
        _bottomSize = I(root, "bottom", _bottomSize);
        _weights.Clear();
        foreach (var w in root.Elements("Weight"))
        {
            if (Enum.TryParse<DockState>((string?)w.Attribute("state"), out var ws)
                && float.TryParse((string?)w.Attribute("value"), NumberStyles.Float, CultureInfo.InvariantCulture, out var wv))
            {
                _weights[(ws, I(w, "group", 0))] = wv;
            }
        }

        CloseFlyout();
        foreach (var e in root.Elements("Pane"))
        {
            var pane = _panes.FirstOrDefault(p => p.Name == (string?)e.Attribute("name"));
            if (pane == null || !Enum.TryParse<DockState>((string?)e.Attribute("state"), out var state))
            {
                continue;
            }

            bool savedDoc = state == DockState.Document
                || (string?)e.Attribute("last") == nameof(DockState.Document) && state == DockState.Float;
            if (!includeDocuments && (savedDoc || pane.IsDocument || pane.IsFloatingDocument))
            {
                continue;
            }

            pane.IsPinned = (string?)e.Attribute("pinned") == "true";
            var fb = ((string?)e.Attribute("float") ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.Parse(s, CultureInfo.InvariantCulture))
                .ToArray();
            if (fb.Length == 4)
            {
                pane.FloatBounds = new Rectangle(fb[0], fb[1], fb[2], fb[3]);
            }

            pane.DockGroup = I(e, "group", 0);
            pane.DockOrder = I(e, "order", 0);
            if (pane.DockState != state)
            {
                if (Enum.TryParse<DockState>((string?)e.Attribute("last"), out var last)
                    && state is DockState.Hidden or DockState.Float
                    && pane.DockState != last)
                {
                    pane.DockState = last; // so LastDockedState is right after restoring
                }

                pane.DockState = state;
            }

            if ((string?)e.Attribute("activeInGroup") == "true")
            {
                _activeInGroup[(pane.DockState, pane.DockGroup)] = pane;
            }
        }

        if (_panes.FirstOrDefault(p => p.Name == (string?)root.Attribute("active")) is { } act
            && act.DockState != DockState.Hidden
            && !act.DockState.IsAutoHide())
        {
            _activePane = act;
        }

        Relayout();
    }

    #endregion
}
