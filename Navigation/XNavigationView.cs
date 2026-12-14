using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// Windows 11 Settings-style navigation: a pane of glyph items (top and footer groups) with an animated
/// selection pill, hamburger to open/compact, Top mode, adaptive Auto mode, search, back history, badges,
/// and a large page header. Pages are <see cref="XNavPage"/> children.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(Design.XNavigationViewDesigner))]
[DefaultEvent(nameof(SelectedPageChanged)), DefaultProperty(nameof(PaneMode))]
[Description("Side or top navigation view with pages, like Windows 11 Settings.")]
public class XNavigationView : XControl, IXNavHost
{
    private XNavPage? _selected;
    private NavPaneMode _mode = NavPaneMode.Auto;
    private bool _paneOpen = true;
    private bool _showBack = true;
    private bool _showSearch;
    private bool _showHeader = true;
    private bool _showHamburger = true;
    private int _openLength = 280;
    private int _compactLength = 52;
    private int _autoCompactWidth = 900;
    private string _paneTitle = "";
    private readonly AnimatedValue _paneWidth = new(280);
    private readonly AnimatedValue _pill = new(-1);
    private readonly AnimatedValue _pillLen = new(0);
    private readonly Stack<XNavPage> _history = new();

    private readonly XTextBox _search = new()
    {
        PlaceholderText = "Find a setting",
        ShowClearButton = true
    };

    private readonly List<(object Element, Rectangle Bounds)> _items = [];
    private object? _hot;
    private int _pendingIndex = -1;
    private Color _paneBack;
    private Color _contentBack;
    private XToolTip? _tip;

    public XNavigationView()
    {
        SetStyle(ControlStyles.ContainerControl, true);
        _search.Visible = false;
        _search.TextChanged += (_, _) =>
        {
            LayoutItems();
            Invalidate();
        };
        _search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && FilteredPages.FirstOrDefault() is { } p)
            {
                SelectPage(p);
                e.SuppressKeyPress = true;
            }
        };
        Controls.Add(_search);
        Dock = DockStyle.Fill;
        AnimationDuration = 180;
    }

    protected override Size DefaultSize => new(800, 500);

    public event EventHandler? SelectedPageChanged;
    public event EventHandler<NavPageChangingEventArgs>? SelectedPageChanging;
    public event EventHandler? PaneOpenChanged;

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<XNavPage> Pages => Controls.OfType<XNavPage>().Reverse().ToList();

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XNavPage? SelectedPage
    {
        get => _selected;
        set
        {
            if (value?.Parent == this)
            {
                SelectPage(value);
            }
        }
    }

    [Category("Behavior"), DefaultValue(-1)]
    public int SelectedIndex
    {
        get => _selected == null ? -1 : Pages.ToList().IndexOf(_selected);
        set
        {
            var p = Pages;
            if (value >= 0 && value < p.Count)
            {
                SelectPage(p[value]);
            }
            else
            {
                _pendingIndex = value;
            }
        }
    }

    [Category("Layout"), DefaultValue(NavPaneMode.Auto)]
    public NavPaneMode PaneMode
    {
        get => _mode;
        set
        {
            _mode = value;
            SnapPane();
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(true), Description("In Left/Auto mode: open (true) or compact (false).")]
    public bool IsPaneOpen
    {
        get => _paneOpen;
        set
        {
            if (_paneOpen == value)
            {
                return;
            }

            _paneOpen = value;
            _paneWidth.AnimateTo(S(TargetPaneLength), IsHandleCreated && !DesignMode ? 200 : 0);
            Relayout();
            PaneOpenChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Layout"), DefaultValue(280)]
    public int OpenPaneLength
    {
        get => _openLength;
        set
        {
            _openLength = Math.Clamp(value, 120, 600);
            SnapPane();
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(52)]
    public int CompactPaneLength
    {
        get => _compactLength;
        set
        {
            _compactLength = Math.Clamp(value, 36, 120);
            SnapPane();
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(900), Description("Auto mode compacts the pane below this width (96-DPI pixels).")]
    public int AutoCompactWidth
    {
        get => _autoCompactWidth;
        set
        {
            _autoCompactWidth = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Text next to the hamburger.")]
    public string PaneTitle
    {
        get => _paneTitle;
        set
        {
            _paneTitle = value ?? "";
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool ShowBackButton
    {
        get => _showBack;
        set
        {
            _showBack = value;
            Relayout();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool ShowHamburger
    {
        get => _showHamburger;
        set
        {
            _showHamburger = value;
            Relayout();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ShowSearch
    {
        get => _showSearch;
        set
        {
            _showSearch = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Large page title above the content.")]
    public bool ShowPageHeader
    {
        get => _showHeader;
        set
        {
            _showHeader = value;
            Relayout();
        }
    }

    [Category("Colors")]
    public Color PaneBackColor
    {
        get => _paneBack;
        set
        {
            _paneBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color ContentBackColor
    {
        get => _contentBack;
        set
        {
            _contentBack = value;
            Invalidate(true);
        }
    }

    private bool ShouldSerializePaneBackColor() => !_paneBack.IsEmpty;
    private bool ShouldSerializeContentBackColor() => !_contentBack.IsEmpty;
    private void ResetPaneBackColor() => PaneBackColor = Color.Empty;
    private void ResetContentBackColor() => ContentBackColor = Color.Empty;

    public override Color BackColor
    {
        get => _contentBack.Or(Theme.Window);
        set => ContentBackColor = value;
    }

    private bool ShouldSerializeBackColor() => false;

    [Browsable(false)]
    public bool CanGoBack => _history.Count > 0;

    #endregion

    #region Mode & geometry

    private NavPaneMode EffectiveMode => _mode == NavPaneMode.Auto
        ? (Width < S(_autoCompactWidth) ? NavPaneMode.LeftCompact : NavPaneMode.Left)
        : _mode;

    private bool IsTop => EffectiveMode == NavPaneMode.Top;
    private bool Expanded => !IsTop && (EffectiveMode == NavPaneMode.Left ? _paneOpen : !_paneOpen);
    private int TargetPaneLength => IsTop ? 0 : Expanded ? _openLength : _compactLength;
    private int PaneWidth => IsTop ? 0 : (int)_paneWidth.Value;
    private int TopBarHeight => IsTop ? S(48) : 0;
    private int HeaderHeight => _showHeader && _selected != null ? S(72) : 0;
    private Color PaneBack => _paneBack.Or(Theme.IsDark ? ColorUtil.Darken(Theme.Window, 0.18f) : ColorUtil.Darken(Theme.Window, 0.03f));

    private void SnapPane() => _paneWidth.Snap(S(TargetPaneLength));

    private int _paneScroll;
    private int _paneMaxScroll;
    private Rectangle _listRect;
    private readonly List<XNavPage> _overflow = [];
    private bool _thumbDrag;
    private int _thumbGrab;

    /// <summary>
    /// True when the pane's item list is taller than the space for it (it scrolls).
    /// </summary>
    [Browsable(false)]
    public bool PaneScrolls => _paneMaxScroll > 0;

    /// <summary>
    /// Scroll position of the pane's item list in pixels.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int PaneScrollOffset
    {
        get => _paneScroll;
        set
        {
            ScrollPane(value - _paneScroll);
        }
    }

    /// <summary>
    /// Pages that didn't fit in Top mode (shown in the "more" menu).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<XNavPage> OverflowPages => _overflow;

    private bool IsMainItem(object el) => el is XNavPage { IsFooter: false } && !IsTop;

    private void ScrollPane(int delta)
    {
        int old = _paneScroll;
        _paneScroll = Math.Clamp(_paneScroll + delta, 0, _paneMaxScroll);
        if (old == _paneScroll)
        {
            return;
        }

        LayoutItems();
        _pill.Snap(_pill.Target);
        _pillLen.Snap(_pillLen.Target);
        Invalidate();
    }

    /// <summary>
    /// Scrolls the pane so the page's item is visible.
    /// </summary>
    public void ScrollIntoView(XNavPage page)
    {
        if (IsTop || page.IsFooter)
        {
            return;
        }

        var it = _items.FirstOrDefault(i => i.Element == page);
        if (it.Element == null)
        {
            return;
        }

        if (it.Bounds.Top < _listRect.Top)
        {
            ScrollPane(it.Bounds.Top - _listRect.Top - S(2));
        }
        else if (it.Bounds.Bottom > _listRect.Bottom)
        {
            ScrollPane(it.Bounds.Bottom - _listRect.Bottom + S(2));
        }
    }

    private Rectangle ThumbRect
    {
        get
        {
            if (_paneMaxScroll <= 0 || _listRect.Height <= 0)
            {
                return Rectangle.Empty;
            }

            int contentH = _listRect.Height + _paneMaxScroll;
            int th = Math.Max(S(24), _listRect.Height * _listRect.Height / contentH);
            int ty = _listRect.Top + (int)((long)(_listRect.Height - th) * _paneScroll / _paneMaxScroll);
            return new Rectangle(Math.Max(PaneWidth, S(_compactLength)) - S(6), ty, S(4), th);
        }
    }

    public override Rectangle DisplayRectangle
    {
        get
        {
            int top = TopBarHeight + HeaderHeight;
            return new Rectangle(PaneWidth, top, Math.Max(0, Width - PaneWidth), Math.Max(0, Height - top));
        }
    }

    private NavPaneMode _lastEffective = NavPaneMode.Left;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (EffectiveMode != _lastEffective)
        {
            _lastEffective = EffectiveMode;
            SnapPane();
        }

        Relayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SnapPane();
        Relayout();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        SnapPane();
        Relayout();
    }

    private void Relayout()
    {
        LayoutItems();
        PerformLayout();
        Invalidate();
    }

    private IEnumerable<XNavPage> FilteredPages
    {
        get
        {
            var f = _showSearch && Expanded ? _search.Text.Trim() : "";
            return Pages.Where(p => f.Length == 0 || p.Text.Contains(f, StringComparison.CurrentCultureIgnoreCase));
        }
    }

    private void LayoutItems()
    {
        _items.Clear();
        if (IsTop)
        {
            _search.Visible = false;
            int x = S(8);
            int h = TopBarHeight;
            if (_showBack)
            {
                _items.Add(("back", new Rectangle(x, S(6), S(36), h - S(12))));
                x += S(40);
            }

            using var g = CreateGraphics();
            foreach (var p in Pages.Where(p => !p.IsFooter))
            {
                int w = TextRenderer.MeasureText(g, p.Text, Font).Width + S(48);
                _items.Add((p, new Rectangle(x, S(4), w, h - S(8))));
                x += w + S(2);
            }

            int rx = Width - S(8);
            foreach (var p in Pages.Where(p => p.IsFooter).Reverse())
            {
                _items.Add((p, new Rectangle(rx - S(44), S(4), S(44), h - S(8))));
                rx -= S(46);
            }

            // items that don't fit go into a "more" menu
            _overflow.Clear();
            int limit = rx - S(48);
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_items[i].Element is XNavPage op && !op.IsFooter && _items[i].Bounds.Right > limit)
                {
                    _overflow.Insert(0, op);
                    _items.RemoveAt(i);
                }
            }

            if (_overflow.Count > 0)
            {
                int mx = _items
                    .Where(i => i.Element is XNavPage { IsFooter: false } || Equals(i.Element, "back"))
                    .Select(i => i.Bounds.Right)
                    .DefaultIfEmpty(S(8))
                    .Max() + S(2);
                _items.Add(("more", new Rectangle(mx, S(4), S(44), h - S(8))));
            }

            _listRect = new Rectangle(0, 0, Width, h);
            _paneMaxScroll = 0;
        }
        else
        {
            int w = (int)_paneWidth.Target;
            int y = S(4);
            int pw = Math.Max(PaneWidth, S(_compactLength));
            if (_showBack)
            {
                _items.Add(("back", new Rectangle(S(6), y, S(40), S(36))));
                y += S(40);
            }

            if (_showHamburger)
            {
                _items.Add(("hamburger", new Rectangle(S(6), y, S(40), S(36))));
                y += S(44);
            }

            bool searchVisible = _showSearch && Expanded;
            _search.Visible = searchVisible;
            if (searchVisible)
            {
                _search.SetBounds(S(10), y, Math.Max(S(60), PaneWidth - S(20)), S(32));
                y += S(44);
            }

            var filtered = FilteredPages.ToList();
            var mains = filtered.Where(p => !p.IsFooter).ToList();
            var footers = filtered.Where(p => p.IsFooter).ToList();
            // footer items stay pinned to the bottom; the main list scrolls between the header and the footer
            int listTop = y;
            int by = Math.Max(Height - S(8) - footers.Count * S(42), listTop + S(42) + S(8));
            _listRect = new Rectangle(0, listTop, pw, Math.Max(0, by - S(8) - listTop));
            int contentH = mains.Count * S(42);
            _paneMaxScroll = Math.Max(0, contentH - _listRect.Height);
            _paneScroll = Math.Clamp(_paneScroll, 0, _paneMaxScroll);
            foreach (var p in mains)
            {
                _items.Add((p, new Rectangle(S(4), y - _paneScroll, pw - S(8), S(40))));
                y += S(42);
            }

            foreach (var p in footers)
            {
                _items.Add((p, new Rectangle(S(4), by, pw - S(8), S(40))));
                by += S(42);
            }
        }

        // selection pill target
        var sel = _items.FirstOrDefault(i => i.Element == _selected);
        if (sel.Element != null)
        {
            float target = IsTop ? sel.Bounds.Left + S(16f) : sel.Bounds.Top + S(10f);
            float len = IsTop ? sel.Bounds.Width - S(32f) : sel.Bounds.Height - S(20f);
            int d = _pill.Target < 0 || !IsHandleCreated || DesignMode ? 0 : 220;
            _pill.AnimateTo(target, d);
            _pillLen.AnimateTo(len, d);
        }
    }

    #endregion

    #region Pages

    public XNavPage AddPage(string text, string glyph = "E80F", bool footer = false)
    {
        var p = new XNavPage(text, glyph) { IsFooter = footer };
        Controls.Add(p);
        Controls.SetChildIndex(p, 0);
        return p;
    }

    public void SelectPage(XNavPage page) => SelectPageCore(page, addHistory: true);

    private void SelectPageCore(XNavPage page, bool addHistory)
    {
        if (page.Parent != this || page == _selected)
        {
            return;
        }

        var e = new NavPageChangingEventArgs(_selected, page);
        SelectedPageChanging?.Invoke(this, e);
        if (e.Cancel)
        {
            return;
        }

        if (addHistory && _selected != null)
        {
            _history.Push(_selected);
        }

        _selected = page;
        SuspendLayout();
        var order = Pages;
        foreach (var p in order)
        {
            p.Visible = p == page;
        }

        // showing a child brings it to the front of the z-order; page order lives in the z-order, so put it back
        for (int k = 0; k < order.Count; k++)
        {
            Controls.SetChildIndex(order[k], 0);
        }

        ResumeLayout();
        Relayout();
        ScrollIntoView(page);
        SelectedPageChanged?.Invoke(this, EventArgs.Empty);
    }

    public void GoBack()
    {
        while (_history.Count > 0)
        {
            var p = _history.Pop();
            if (p.Parent == this)
            {
                SelectPageCore(p, addHistory: false);
                return;
            }
        }
    }

    void IXNavHost.OnPageChanged(XNavPage page) => Relayout();

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is not XNavPage page)
        {
            return;
        }

        page.Dock = DockStyle.Fill;
        var pages = Pages;
        if (_pendingIndex >= 0 && _pendingIndex < pages.Count)
        {
            SelectPageCore(pages[_pendingIndex], false);
            _pendingIndex = -1;
        }
        else if (_selected == null)
        {
            SelectPageCore(page, false);
        }
        else
        {
            page.Visible = false;
        }

        Relayout();
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control is not XNavPage page)
        {
            return;
        }

        if (_selected == page)
        {
            _selected = null;
            if (Pages.FirstOrDefault() is { } first)
            {
                SelectPageCore(first, false);
            }
        }

        Relayout();
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        if (_paneWidth.IsAnimating)
        {
            PerformLayout();
            LayoutItems();
        }

        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(BackColor))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        var paneRect = IsTop ? new Rectangle(0, 0, Width, TopBarHeight) : new Rectangle(0, 0, PaneWidth, Height);
        using (var b = new SolidBrush(PaneBack))
        {
            g.FillRectangle(b, paneRect);
        }

        if (!IsTop && Expanded && _paneTitle.Length > 0)
        {
            var hb = _items.FirstOrDefault(i => Equals(i.Element, "hamburger")).Bounds;
            if (!hb.IsEmpty)
            {
                TextRenderer.DrawText(
                    g,
                    _paneTitle,
                    Font,
                    Rectangle.FromLTRB(hb.Right + S(8), hb.Top, PaneWidth - S(8), hb.Bottom),
                    t.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }
        }

        var state = g.Save();
        g.SetClip(paneRect);
        foreach (var (el, r) in _items)
        {
            bool hot = ReferenceEquals(el, _hot);
            bool main = IsMainItem(el);
            if (main && !r.IntersectsWith(_listRect))
            {
                continue;
            }

            g.SetClip(main ? Rectangle.Intersect(paneRect, _listRect) : paneRect);
            switch (el)
            {
                case "more":
                    if (hot)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 20), r, S(4f), CornerShape);
                    }

                    GlyphPainter.Draw(g, "E712", r, t.Text, S(15f));
                    break;
                case "back":
                    if (hot && CanGoBack)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 20), r, S(4f), CornerShape);
                    }

                    GlyphPainter.Draw(g, "E72B", r, CanGoBack ? t.Text : t.TextDisabled, S(14f));
                    break;
                case "hamburger":
                    if (hot)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 20), r, S(4f), CornerShape);
                    }

                    GlyphPainter.Draw(g, "E700", r, t.Text, S(15f));
                    break;
                case XNavPage p:
                    bool sel = p == _selected;
                    if (sel)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, t.IsDark ? 22 : 14), r, S(4f), CornerShape);
                    }
                    else if (hot)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 14), r, S(4f), CornerShape);
                    }

                    int iconW = S(44);
                    var iconRect = IsTop && p.IsFooter ? r : new Rectangle(r.Left, r.Top, iconW, r.Height);
                    GlyphPainter.DrawIcon(g, p.Image, p.Glyph, iconRect, t.Text, S(16f));
                    bool showText = IsTop ? !p.IsFooter : Expanded && PaneWidth > S(_compactLength + 40);
                    if (showText)
                    {
                        TextRenderer.DrawText(g, p.Text, Font, Rectangle.FromLTRB(r.Left + iconW, r.Top, r.Right - S(8), r.Bottom), t.Text,
                            TextFormatFlags.VerticalCenter
                                | TextFormatFlags.Left
                                | TextFormatFlags.EndEllipsis
                                | TextFormatFlags.NoPrefix
                                | TextFormatFlags.PreserveGraphicsClipping);
                    }

                    if (p.Badge.Length > 0)
                    {
                        int bw = Math.Max(S(18), TextRenderer.MeasureText(g, p.Badge, Font).Width + S(4));
                        var br = showText && !IsTop ? new Rectangle(r.Right - bw - S(10), r.Top + (r.Height - S(18)) / 2, bw, S(18))
                                                    : new Rectangle(iconRect.Left + iconRect.Width / 2 + S(2), r.Top + S(4), bw, S(16));
                        Painter.FillShape(g, t.Accent, br, br.Height / 2f, CornerShape);
                        TextRenderer.DrawText(
                            g,
                            p.Badge,
                            Font,
                            br,
                            t.AccentText,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping);
                    }

                    break;
            }
        }

        // scroll thumb for a pane list that doesn't fit
        g.SetClip(paneRect);
        var thumb = ThumbRect;
        if (!thumb.IsEmpty)
        {
            bool showThumb = _thumbDrag
                || _hot != null
                || ClientRectangle.Contains(PointToClient(MousePosition)) && PointToClient(MousePosition).X < PaneWidth;
            if (showThumb)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, _thumbDrag ? 140 : 80), thumb, S(2f), CornerShape);
            }

            // fade hints at the clipped edges
            if (_paneScroll > 0)
            {
                using (var lb = new LinearGradientBrush(
                    new Rectangle(0, _listRect.Top, paneRect.Width, S(16)),
                    PaneBack,
                    Color.FromArgb(0, PaneBack),
                    90f))
                {
                    g.FillRectangle(lb, 0, _listRect.Top, paneRect.Width, S(16));
                }
            }

            if (_paneScroll < _paneMaxScroll)
            {
                using (var lb = new LinearGradientBrush(
                    new Rectangle(0, _listRect.Bottom - S(16), paneRect.Width, S(16)),
                    Color.FromArgb(0, PaneBack),
                    PaneBack,
                    90f))
                {
                    g.FillRectangle(lb, 0, _listRect.Bottom - S(16), paneRect.Width, S(16));
                }
            }
        }

        // animated selection pill
        if (_selected != null
            && _pill.Target >= 0
            && !(IsMainItem(_selected) && (_pill.Value + _pillLen.Value < _listRect.Top || _pill.Value > _listRect.Bottom)))
        {
            if (IsMainItem(_selected))
            {
                g.SetClip(Rectangle.Intersect(paneRect, _listRect));
            }

            float pos = _pill.Value;
            float len = _pillLen.Value;
            var pr = IsTop ? new RectangleF(pos, TopBarHeight - S(6f), len, S(3f)) : new RectangleF(S(5f), pos, S(3f), len);
            Painter.FillShape(g, t.Accent, t.AccentGradientEnd, IsTop ? 0 : 90, pr, S(1.5f), CornerShape);
        }

        g.Restore(state);

        if (_showHeader && _selected != null)
        {
            var hr = new Rectangle(
                PaneWidth + _selected.Padding.Left,
                TopBarHeight + S(16),
                Width - PaneWidth - _selected.Padding.Left - S(16),
                S(52));
            using var hf = new Font(Font.FontFamily, Font.Size * 2.1f, FontStyle.Bold);
            TextRenderer.DrawText(
                g,
                _selected.HeaderText.Length > 0 ? _selected.HeaderText : _selected.Text,
                hf,
                hr,
                t.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        if (Pages.Count == 0 && DesignMode)
        {
            TextRenderer.DrawText(
                g,
                "Use the smart tag to add pages",
                Font,
                DisplayRectangle,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x000F && (_paneWidth.IsAnimating || _pill.IsAnimating || _pillLen.IsAnimating))
        {
            FramePacer.EndFrame();
            Invalidate();
        }
    }

    #endregion

    #region Input

    internal object? HitElement(Point p)
    {
        foreach (var (el, r) in _items)
        {
            if (r.Contains(p) && (!IsMainItem(el) || _listRect.Contains(p)))
            {
                return el;
            }
        }

        return null;
    }

    private XToolTip Tip => _tip ??= new XToolTip();

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!IsTop && e.X < PaneWidth && _paneMaxScroll > 0)
        {
            ScrollPane(-Math.Sign(e.Delta) * S(42) * Math.Max(1, SystemInformation.MouseWheelScrollLines / 2));
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_thumbDrag)
        {
            _thumbDrag = false;
            Capture = false;
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_thumbDrag)
        {
            var tr = ThumbRect;
            int track = Math.Max(1, _listRect.Height - tr.Height);
            ScrollPane((int)((long)(e.Y - _thumbGrab - _listRect.Top) * _paneMaxScroll / track) - _paneScroll);
            return;
        }

        if (!ThumbRect.IsEmpty && e.X < PaneWidth)
        {
            Invalidate(Rectangle.Inflate(ThumbRect with
            {
                Y = _listRect.Top,
                Height = _listRect.Height
            }, S(4), 0));
        }

        var hit = HitElement(e.Location);
        if (!ReferenceEquals(hit, _hot))
        {
            _hot = hit;
            Cursor = hit != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
            string? tip = hit switch
            {
                XNavPage p when p.ToolTipText.Length > 0 => p.ToolTipText,
                XNavPage p when !Expanded => p.Text,
                "back" => "Back",
                "hamburger" => Expanded ? "Close navigation" : "Open navigation",
                _ => null,
            };
            if (tip != null)
            {
                Tip.ShowAt(tip, this, new Point(e.X + S(16), e.Y + S(14)), 2500);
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
        _tip?.Hide(this);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var thumb = ThumbRect;
        if (!thumb.IsEmpty && Rectangle.Inflate(thumb, S(4), 0).Contains(e.Location))
        {
            _thumbDrag = true;
            _thumbGrab = e.Y - thumb.Top;
            Capture = true;
            return;
        }

        switch (HitElement(e.Location))
        {
            case "back":
                GoBack();
                break;
            case "more":
                ShowOverflowMenu();
                break;
            case "hamburger":
                IsPaneOpen = !IsPaneOpen;
                break;
            case XNavPage p:
                if (DesignMode
                    && GetService(typeof(System.ComponentModel.Design.ISelectionService)) is System.ComponentModel.Design.ISelectionService sel)
                {
                    sel.SetSelectedComponents(new[] { p });
                }

                SelectPage(p);
                break;
        }
    }

    private void ShowOverflowMenu()
    {
        var r = _items.FirstOrDefault(i => Equals(i.Element, "more")).Bounds;
        var menu = new XContextMenuStrip();
        foreach (var p in _overflow)
        {
            var page = p;
            var mi = new ToolStripMenuItem(
                p.Text,
                p.Image ?? GlyphPainter.ToBitmap(p.Glyph, S(16), Theme.Text),
                (_, _) => SelectPage(page)) { Checked = p == _selected };
            menu.Items.Add(mi);
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, new Point(r.Left, r.Bottom));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Alt | Keys.Left) && CanGoBack)
        {
            GoBack();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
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
