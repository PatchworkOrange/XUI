using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Forms;

/// <summary>
/// A browser-style form with tabs in the title bar. Add <see cref="XTabPage"/> controls to the form;
/// each becomes a tab. Supports add/close buttons, drag to reorder, middle-click close and keyboard shortcuts.
/// </summary>
[ToolboxItem(false)]
public class XTabbedForm : XForm, IXTabHost
{
    private XTabPage? _selected;
    private int _pendingIndex = -1;
    private int _tabMin = 80;
    private int _tabMax = 240;
    private int _tabTopMargin = 6;
    private int _tabRadius = 8;
    private bool _showAdd = true;
    private bool _showClose = true;
    private bool _closeFormOnLast;
    private bool _shortcuts = true;
    private bool _allowReorder = true;
    private TabbedFormTabStyle _style = TabbedFormTabStyle.Browser;
    private Color _tabBack;
    private Color _tabHover;
    private Color _tabFore;
    private Color _selectedFore;
    private Color _separator;
    private Color _indicator;

    private readonly List<(XTabPage Page, Rectangle Bounds, Rectangle Close)> _tabs = [];
    private Rectangle _addRect;
    private XTabPage? _hoverTab;
    private XTabPage? _pressedClose;
    private XTabPage? _dragPage;
    private bool _hoverClose;
    private bool _hoverAdd;
    private bool _pressedAdd;
    private bool _dragging;
    private Point _dragStart;

    protected override int DefaultTitleBarHeight => 40;

    public event EventHandler? SelectedPageChanged;
    public event EventHandler<TabPageCancelEventArgs>? PageClosing;
    public event EventHandler<TabPageEventArgs>? PageClosed;

    /// <summary>
    /// Raised when the + button is clicked. Set <see cref="TabPageAddingEventArgs.Page"/> to supply your own page, or Cancel.
    /// </summary>
    public event EventHandler<TabPageAddingEventArgs>? PageAdding;

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    // Tab order = back-to-front z-order. Matches toolbox drop order and survives designer save/reload;
    // new pages go to the front, so a Fill page always docks after edge-docked bars.
    public IReadOnlyList<XTabPage> Pages => Controls.OfType<XTabPage>().Reverse().ToList();

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XTabPage? SelectedPage
    {
        get => _selected;
        set
        {
            if (value != null && value.Parent == this)
            {
                SelectPage(value);
            }
        }
    }

    [Category("Tabs"), DefaultValue(-1), Description("Index of the selected page.")]
    public int SelectedIndex
    {
        get => _selected == null ? -1 : Pages.ToList().IndexOf(_selected);
        set
        {
            var pages = Pages;
            if (value >= 0 && value < pages.Count)
            {
                SelectPage(pages[value]);
            }
            else
            {
                _pendingIndex = value;
            }
        }
    }

    [Category("Tabs"), DefaultValue(TabbedFormTabStyle.Browser)]
    public TabbedFormTabStyle TabStyle
    {
        get => _style;
        set
        {
            _style = value;
            RefreshTitleBar();
        }
    }

    [Category("Tabs"), DefaultValue(80)]
    public int TabMinWidth
    {
        get => _tabMin;
        set
        {
            _tabMin = Math.Max(24, value);
            RefreshTitleBar();
        }
    }

    [Category("Tabs"), DefaultValue(240)]
    public int TabMaxWidth
    {
        get => _tabMax;
        set
        {
            _tabMax = Math.Max(_tabMin, value);
            RefreshTitleBar();
        }
    }

    [Category("Tabs"), DefaultValue(6), Description("Space above the tabs (drag area).")]
    public int TabTopMargin
    {
        get => _tabTopMargin;
        set
        {
            _tabTopMargin = Math.Max(0, value);
            RefreshTitleBar();
        }
    }

    [Category("Tabs"), DefaultValue(8)]
    public int TabCornerRadius
    {
        get => _tabRadius;
        set
        {
            _tabRadius = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Tabs"), DefaultValue(true)]
    public bool ShowAddButton
    {
        get => _showAdd;
        set
        {
            _showAdd = value;
            RefreshTitleBar();
        }
    }

    [Category("Tabs"), DefaultValue(true)]
    public bool ShowCloseButtons
    {
        get => _showClose;
        set
        {
            _showClose = value;
            RefreshTitleBar();
        }
    }

    [Category("Tabs"), DefaultValue(true)]
    public bool AllowTabReorder
    {
        get => _allowReorder;
        set => _allowReorder = value;
    }

    [Category("Tabs"), DefaultValue(false)]
    public bool CloseFormOnLastPageClosed
    {
        get => _closeFormOnLast;
        set => _closeFormOnLast = value;
    }

    [Category("Tabs"), DefaultValue(true), Description("Ctrl+T new tab, Ctrl+W close, Ctrl+Tab / Ctrl+Shift+Tab cycle, Ctrl+1..9 jump.")]
    public bool EnableKeyboardShortcuts
    {
        get => _shortcuts;
        set => _shortcuts = value;
    }

    [Category("Tab Colors"), Description("Selected tab fill. Empty = form background (tab flows into content).")]
    public Color SelectedTabBackColor
    {
        get => _tabBack;
        set
        {
            _tabBack = value;
            Invalidate();
        }
    }

    [Category("Tab Colors")]
    public Color TabHoverColor
    {
        get => _tabHover;
        set
        {
            _tabHover = value;
            Invalidate();
        }
    }

    [Category("Tab Colors")]
    public Color TabForeColor
    {
        get => _tabFore;
        set
        {
            _tabFore = value;
            Invalidate();
        }
    }

    [Category("Tab Colors")]
    public Color SelectedTabForeColor
    {
        get => _selectedFore;
        set
        {
            _selectedFore = value;
            Invalidate();
        }
    }

    [Category("Tab Colors")]
    public Color TabSeparatorColor
    {
        get => _separator;
        set
        {
            _separator = value;
            Invalidate();
        }
    }

    [Category("Tab Colors"), Description("Underline / pill indicator color. Empty = accent.")]
    public Color IndicatorColor
    {
        get => _indicator;
        set
        {
            _indicator = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeSelectedTabBackColor() => !_tabBack.IsEmpty;
    private bool ShouldSerializeTabHoverColor() => !_tabHover.IsEmpty;
    private bool ShouldSerializeTabForeColor() => !_tabFore.IsEmpty;
    private bool ShouldSerializeSelectedTabForeColor() => !_selectedFore.IsEmpty;
    private bool ShouldSerializeTabSeparatorColor() => !_separator.IsEmpty;
    private bool ShouldSerializeIndicatorColor() => !_indicator.IsEmpty;
    private void ResetSelectedTabBackColor() => SelectedTabBackColor = Color.Empty;
    private void ResetTabHoverColor() => TabHoverColor = Color.Empty;
    private void ResetTabForeColor() => TabForeColor = Color.Empty;
    private void ResetSelectedTabForeColor() => SelectedTabForeColor = Color.Empty;
    private void ResetTabSeparatorColor() => TabSeparatorColor = Color.Empty;
    private void ResetIndicatorColor() => IndicatorColor = Color.Empty;

    #endregion

    #region Page management

    /// <summary>
    /// Adds a new page and selects it.
    /// </summary>
    public XTabPage AddPage(string text, Image? image = null)
    {
        var page = new XTabPage(text) { Image = image };
        Controls.Add(page);
        Controls.SetChildIndex(page, 0);
        SelectPage(page);
        return page;
    }

    public bool ClosePage(XTabPage page)
    {
        var args = new TabPageCancelEventArgs(page);
        PageClosing?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        var pages = Pages.ToList();
        int idx = pages.IndexOf(page);
        Controls.Remove(page);
        PageClosed?.Invoke(this, new TabPageEventArgs(page));
        page.Dispose();
        var left = Pages;
        if (left.Count == 0)
        {
            _selected = null;
            if (_closeFormOnLast)
            {
                Close();
            }
        }
        else if (_selected == null || _selected == page)
        {
            SelectPage(left[Math.Clamp(idx, 0, left.Count - 1)]);
        }

        RefreshTitleBar();
        return true;
    }

    public void SelectPage(XTabPage page)
    {
        if (page.Parent != this)
        {
            return;
        }

        bool changed = _selected != page;
        _selected = page;
        UpdatePageVisibility();
        RefreshTitleBar();
        if (changed)
        {
            SelectedPageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    void IXTabHost.OnPageChanged(XTabPage page) => RefreshTitleBar();

    private void UpdatePageVisibility()
    {
        SuspendLayout();
        foreach (var p in Pages)
        {
            p.Visible = p == _selected;
        }

        ResumeLayout();
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is XTabPage page)
        {
            page.Dock = DockStyle.Fill;
            var pages = Pages;
            if (_pendingIndex >= 0 && _pendingIndex < pages.Count)
            {
                SelectPage(pages[_pendingIndex]);
                _pendingIndex = -1;
            }
            else if (_selected == null)
            {
                SelectPage(page);
            }
            else
            {
                page.Visible = false;
            }

            RefreshTitleBar();
        }
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control is XTabPage page)
        {
            if (_selected == page)
            {
                _selected = null;
                var pages = Pages;
                if (pages.Count > 0)
                {
                    SelectPage(pages[0]);
                }
            }

            RefreshTitleBar();
        }
    }

    #endregion

    #region Layout

    protected override Rectangle LayoutTitleBarContent(Rectangle available)
    {
        _tabs.Clear();
        _addRect = Rectangle.Empty;
        var pages = Pages;
        int top = available.Top + S(_tabTopMargin);
        int h = available.Bottom - top;
        if (h <= 0)
        {
            return Rectangle.Empty;
        }

        int addW = _showAdd ? S(36) : 0;
        int space = available.Width - addW - S(40); // keep some drag space
        int n = Math.Max(1, pages.Count);
        int w = Math.Clamp(space / n, S(_tabMin), S(_tabMax));
        int x = available.Left;
        foreach (var p in pages)
        {
            var r = new Rectangle(x, top, w, h);
            var close = Rectangle.Empty;
            if (_showClose && p.ShowCloseButton && (w > S(60) || p == _selected))
            {
                int cs = S(20);
                close = new Rectangle(r.Right - cs - S(8), r.Top + (r.Height - cs) / 2, cs, cs);
            }

            _tabs.Add((p, r, close));
            x += w;
            if (x > available.Right - addW)
            {
                break;
            }
        }

        if (_showAdd)
        {
            int s = S(28);
            _addRect = new Rectangle(Math.Min(x + S(4), available.Right - s), top + (h - s) / 2, s, s);
        }

        return Rectangle.Empty; // no caption text in a tabbed form
    }

    protected override bool IsTitleBarInteractive(Point p) =>
        _addRect.Contains(p) || _tabs.Exists(t => t.Bounds.Contains(p));

    #endregion

    #region Paint

    protected override void PaintTitleBarContent(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var fore = _tabFore.Or(TitleForeColor);
        var selFore = _selectedFore.Or(Theme.TabSelectedText);
        var selBack = _tabBack.Or(BackColor);
        var hoverBack = _tabHover.Or(ColorUtil.WithAlpha(Theme.Text, 22));
        var sepColor = _separator.Or(ColorUtil.WithAlpha(TitleForeColor, 60));
        var indicator = _indicator.Or(Theme.Accent);
        float radius = S((float)_tabRadius);

        for (int i = 0; i < _tabs.Count; i++)
        {
            var (page, r, close) = _tabs[i];
            bool sel = page == _selected;
            bool hover = page == _hoverTab;
            var accent = page.TabAccentColor.Or(indicator);

            switch (_style)
            {
                case TabbedFormTabStyle.Browser:
                    if (sel)
                    {
                        using var path = BrowserTabPath(r, radius);
                        using var b = new SolidBrush(selBack);
                        g.FillPath(b, path);
                        if (!page.TabAccentColor.IsEmpty)
                        {
                            Painter.FillShape(
                                g,
                                page.TabAccentColor,
                                new RectangleF(r.Left + radius, r.Top, r.Width - radius * 2, S(2f)),
                                S(1f),
                                CornerShape);
                        }
                    }
                    else
                    {
                        if (hover)
                        {
                            Painter.FillShape(
                                g,
                                hoverBack,
                                RectangleF.Inflate(new RectangleF(r.X, r.Y, r.Width, r.Height - S(4f)), -S(3f), -S(1f)),
                                radius * 0.75f,
                                CornerShape);
                        }

                        bool nextSel = i + 1 < _tabs.Count && _tabs[i + 1].Page == _selected;
                        bool nextHover = i + 1 < _tabs.Count && _tabs[i + 1].Page == _hoverTab;
                        if (!hover && !nextSel && !nextHover)
                        {
                            using var sp = new Pen(sepColor);
                            g.DrawLine(sp, r.Right - 0.5f, r.Top + r.Height * 0.25f, r.Right - 0.5f, r.Bottom - r.Height * 0.3f);
                        }
                    }

                    break;
                case TabbedFormTabStyle.Underline:
                    if (hover && !sel)
                    {
                        Painter.FillShape(g, hoverBack, RectangleF.Inflate(r, -S(2f), -S(3f)), S(4f), CornerShape);
                    }

                    if (sel)
                    {
                        Painter.FillShape(
                            g,
                            accent,
                            new RectangleF(r.Left + S(10f), r.Bottom - S(3f), r.Width - S(20f), S(3f)),
                            S(1.5f),
                            CornerShape);
                    }

                    break;
                case TabbedFormTabStyle.Pill:
                    {
                        var pr = RectangleF.Inflate(new RectangleF(r.X, r.Y, r.Width, r.Height - S(5f)), -S(3f), -S(1f));
                        if (sel)
                        {
                            Painter.FillShape(g, ColorUtil.WithAlpha(accent, 200), pr, pr.Height / 2, CornerShape);
                        }
                        else if (hover)
                        {
                            Painter.FillShape(g, hoverBack, pr, pr.Height / 2, CornerShape);
                        }

                        break;
                    }
            }

            var textColor = sel ? (_style == TabbedFormTabStyle.Pill ? Theme.AccentText : selFore) : fore;
            int x = r.Left + S(12);
            int cy = r.Top + (r.Height - (_style == TabbedFormTabStyle.Browser ? 0 : S(4))) / 2;
            if (page.Image != null)
            {
                int s = S(16);
                g.DrawImage(page.Image, new Rectangle(x, cy - s / 2, s, s));
                x += s + S(8);
            }

            int textRight = close.IsEmpty ? r.Right - S(10) : close.Left - S(4);
            TextRenderer.DrawText(g, page.Text, Font, Rectangle.FromLTRB(x, cy - S(10), textRight, cy + S(10)), textColor,
                TextFormatFlags.SingleLine
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.Left);

            if (!close.IsEmpty)
            {
                var cr = close;
                if (_style != TabbedFormTabStyle.Browser)
                {
                    cr.Offset(0, -S(2));
                }

                if (hover && _hoverClose)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(textColor, page == _pressedClose ? 70 : 40), cr, cr.Width / 2f, CornerShape);
                }

                Painter.CloseGlyph(g, textColor, cr, S(8f), S(1.2f));
            }
        }

        if (!_addRect.IsEmpty)
        {
            if (_hoverAdd)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(fore, _pressedAdd ? 70 : 40), _addRect, _addRect.Width / 2f, CornerShape);
            }

            Painter.PlusGlyph(g, fore, _addRect, S(11f), S(1.3f));
        }

        g.SmoothingMode = SmoothingMode.None;
    }

    private static GraphicsPath BrowserTabPath(Rectangle r, float radius)
    {
        var p = new GraphicsPath();
        float d = radius * 2;
        float l = r.Left;
        float t = r.Top;
        float rr = r.Right;
        float b = r.Bottom + 1;
        p.AddArc(l - d, b - d, d, d, 90, -90);      // bottom-left flare
        p.AddArc(l, t, d, d, 180, 90);             // top-left
        p.AddArc(rr - d, t, d, d, 270, 90);        // top-right
        p.AddArc(rr, b - d, d, d, 180, -90);       // bottom-right flare
        p.CloseFigure();
        return p;
    }

    #endregion

    #region Mouse

    private (XTabPage? page, bool onClose) HitTab(Point p)
    {
        foreach (var t in _tabs)
        {
            if (t.Bounds.Contains(p))
            {
                return (t.Page, !t.Close.IsEmpty && t.Close.Contains(p));
            }
        }

        return (null, false);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragPage != null && e.Button == MouseButtons.Left && _allowReorder)
        {
            if (!_dragging && Math.Abs(e.X - _dragStart.X) > SystemInformation.DragSize.Width)
            {
                _dragging = true;
            }

            if (_dragging)
            {
                DragReorder(e.X);
            }

            return;
        }

        var (page, onClose) = HitTab(e.Location);
        bool add = _addRect.Contains(e.Location);
        if (page != _hoverTab || onClose != _hoverClose || add != _hoverAdd)
        {
            _hoverTab = page;
            _hoverClose = onClose;
            _hoverAdd = add;
            Invalidate(TitleBarBounds);
        }
    }

    private void DragReorder(int x)
    {
        if (_dragPage == null)
        {
            return;
        }

        int from = _tabs.FindIndex(t => t.Page == _dragPage);
        if (from < 0)
        {
            return;
        }

        for (int i = 0; i < _tabs.Count; i++)
        {
            if (i == from)
            {
                continue;
            }

            var b = _tabs[i].Bounds;
            int mid = b.Left + b.Width / 2;
            if ((i < from && x < mid) || (i > from && x > mid))
            {
                int targetChildIndex = Controls.GetChildIndex(_tabs[i].Page);
                Controls.SetChildIndex(_dragPage, targetChildIndex);
                RefreshTitleBar();
                break;
            }
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var (page, onClose) = HitTab(e.Location);
        if (e.Button == MouseButtons.Middle && page != null && _showClose && page.ShowCloseButton)
        {
            ClosePage(page);
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_addRect.Contains(e.Location))
        {
            _pressedAdd = true;
            Invalidate(TitleBarBounds);
            return;
        }

        if (page == null)
        {
            return;
        }

        if (onClose)
        {
            _pressedClose = page;
            Invalidate(TitleBarBounds);
            return;
        }

        SelectPage(page);
        _dragPage = page;
        _dragStart = e.Location;
        _dragging = false;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragPage = null;
        _dragging = false;
        if (_pressedAdd)
        {
            _pressedAdd = false;
            if (_addRect.Contains(e.Location))
            {
                RequestNewPage();
            }

            Invalidate(TitleBarBounds);
        }

        if (_pressedClose != null)
        {
            var p = _pressedClose;
            _pressedClose = null;
            var (page, onClose) = HitTab(e.Location);
            if (page == p && onClose)
            {
                ClosePage(p);
            }

            Invalidate(TitleBarBounds);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverTab = null;
        _hoverClose = _hoverAdd = false;
        Invalidate(TitleBarBounds);
    }

    /// <summary>
    /// Same as clicking the + button.
    /// </summary>
    public void RequestNewPage()
    {
        var args = new TabPageAddingEventArgs();
        PageAdding?.Invoke(this, args);
        if (args.Cancel)
        {
            return;
        }

        if (args.Page != null)
        {
            Controls.Add(args.Page);
            Controls.SetChildIndex(args.Page, 0);
            SelectPage(args.Page);
        }
        else
        {
            AddPage("New Tab");
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_shortcuts)
        {
            var pages = Pages;
            int idx = _selected == null ? -1 : pages.ToList().IndexOf(_selected);
            switch (keyData)
            {
                case Keys.Control | Keys.Tab when pages.Count > 0:
                    SelectPage(pages[(idx + 1) % pages.Count]);
                    return true;
                case Keys.Control | Keys.Shift | Keys.Tab when pages.Count > 0:
                    SelectPage(pages[(idx - 1 + pages.Count) % pages.Count]);
                    return true;
                case Keys.Control | Keys.T when _showAdd:
                    RequestNewPage();
                    return true;
                case Keys.Control | Keys.W when _selected != null && _showClose && _selected.ShowCloseButton:
                    ClosePage(_selected);
                    return true;
            }

            if ((keyData & Keys.Modifiers) == Keys.Control)
            {
                int k = (int)(keyData & Keys.KeyCode) - (int)Keys.D1;
                if (k >= 0 && k <= 8 && pages.Count > 0)
                {
                    SelectPage(k == 8 ? pages[^1] : pages[Math.Min(k, pages.Count - 1)]);
                    return true;
                }
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    #endregion
}
