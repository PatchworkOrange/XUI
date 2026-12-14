using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed tab control. Header placement on any side, three visual styles, animated indicator,
/// close buttons, overflow menu and Ctrl+Tab navigation.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XTabControlDesigner))]
[Docking(DockingBehavior.Ask)]
[DefaultEvent(nameof(SelectedIndexChanged)), DefaultProperty(nameof(SelectedIndex))]
[Description("Themed tab control with animated indicator, close buttons and any-side headers.")]
public class XTabControl : XControl, IXTabHost
{
    private XTabPage? _selected;
    private int _pendingIndex = -1;
    private XTabStyle _style = XTabStyle.Underline;
    private XTabAlignment _alignment = XTabAlignment.Top;
    private XTabSizeMode _sizeMode = XTabSizeMode.Auto;
    private int _headerSize = 38;
    private int _fixedWidth = 120;
    private int _minWidth = 60;
    private int _indicatorThickness = 3;
    private int _sideHeaderWidth = 160;
    private int _radius = 6;
    private bool _showClose;
    private bool _showBorder = true;
    private Color _headerBack;
    private Color _contentBack;
    private Color _tabFore;
    private Color _selFore;
    private Color _hoverBack;
    private Color _selBack;
    private Color _indicator;
    private Color _border;
    private readonly AnimatedValue _indPos;
    private readonly AnimatedValue _indLen;

    private readonly List<(XTabPage Page, Rectangle Bounds, Rectangle Close)> _tabs = [];

    // Insertion-order page list (TabPages order must not depend on z-order).
    private readonly List<XTabPage> _pages = [];

    private Rectangle _overflowRect;
    private int _scroll;
    private XTabPage? _hoverTab;
    private bool _hoverClose;
    private bool _hoverOverflow;
    private ContextMenuStrip? _overflowMenu;

    public XTabControl()
    {
        _indPos = CreateAnimation();
        _indLen = CreateAnimation();
        SetStyle(ControlStyles.ContainerControl, true);
    }

    protected override Size DefaultSize => new(400, 260);

    public event EventHandler? SelectedIndexChanged;
    public event EventHandler<TabPageCancelEventArgs>? TabClosing;
    public event EventHandler<TabPageEventArgs>? TabClosed;

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<XTabPage> TabPages => _pages;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XTabPage? SelectedTab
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
        get => _selected == null ? -1 : _pages.IndexOf(_selected);
        set
        {
            var pages = TabPages;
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

    [Category("Appearance"), DefaultValue(XTabStyle.Underline)]
    public XTabStyle TabStyle
    {
        get => _style;
        set
        {
            _style = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(XTabAlignment.Top)]
    public XTabAlignment Alignment
    {
        get => _alignment;
        set
        {
            _alignment = value;
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(XTabSizeMode.Auto)]
    public XTabSizeMode SizeMode
    {
        get => _sizeMode;
        set
        {
            _sizeMode = value;
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(38), Description("Header strip height (top/bottom) or item height (left/right).")]
    public int HeaderSize
    {
        get => _headerSize;
        set
        {
            _headerSize = Math.Clamp(value, 18, 120);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(160), Description("Header width when tabs are on the left/right.")]
    public int SideHeaderWidth
    {
        get => _sideHeaderWidth;
        set
        {
            _sideHeaderWidth = Math.Clamp(value, 40, 600);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(120)]
    public int FixedTabWidth
    {
        get => _fixedWidth;
        set
        {
            _fixedWidth = Math.Max(20, value);
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(60)]
    public int MinTabWidth
    {
        get => _minWidth;
        set
        {
            _minWidth = Math.Max(20, value);
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(3)]
    public int IndicatorThickness
    {
        get => _indicatorThickness;
        set
        {
            _indicatorThickness = Math.Clamp(value, 1, 10);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(6)]
    public override int CornerRadius
    {
        get => base.CornerRadius;
        set => base.CornerRadius = value;
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ShowCloseButtons
    {
        get => _showClose;
        set
        {
            _showClose = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowBorder
    {
        get => _showBorder;
        set
        {
            _showBorder = value;
            Relayout();
        }
    }

    [Category("Colors")]
    public Color HeaderBackColor
    {
        get => _headerBack;
        set
        {
            _headerBack = value;
            Invalidate();
        }
    }

    [Category("Colors"), Description("Page background. Empty = theme window color.")]
    public Color ContentBackColor
    {
        get => _contentBack;
        set
        {
            _contentBack = value;
            Invalidate(true);
        }
    }

    [Category("Colors")]
    public Color TabForeColor
    {
        get => _tabFore;
        set
        {
            _tabFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color SelectedTabForeColor
    {
        get => _selFore;
        set
        {
            _selFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TabHoverColor
    {
        get => _hoverBack;
        set
        {
            _hoverBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color SelectedTabBackColor
    {
        get => _selBack;
        set
        {
            _selBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color IndicatorColor
    {
        get => _indicator;
        set
        {
            _indicator = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color BorderColor
    {
        get => _border;
        set
        {
            _border = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeHeaderBackColor() => !_headerBack.IsEmpty;
    private bool ShouldSerializeContentBackColor() => !_contentBack.IsEmpty;
    private bool ShouldSerializeTabForeColor() => !_tabFore.IsEmpty;
    private bool ShouldSerializeSelectedTabForeColor() => !_selFore.IsEmpty;
    private bool ShouldSerializeTabHoverColor() => !_hoverBack.IsEmpty;
    private bool ShouldSerializeSelectedTabBackColor() => !_selBack.IsEmpty;
    private bool ShouldSerializeIndicatorColor() => !_indicator.IsEmpty;
    private bool ShouldSerializeBorderColor() => !_border.IsEmpty;
    private void ResetHeaderBackColor() => HeaderBackColor = Color.Empty;
    private void ResetContentBackColor() => ContentBackColor = Color.Empty;
    private void ResetTabForeColor() => TabForeColor = Color.Empty;
    private void ResetSelectedTabForeColor() => SelectedTabForeColor = Color.Empty;
    private void ResetTabHoverColor() => TabHoverColor = Color.Empty;
    private void ResetSelectedTabBackColor() => SelectedTabBackColor = Color.Empty;
    private void ResetIndicatorColor() => IndicatorColor = Color.Empty;
    private void ResetBorderColor() => BorderColor = Color.Empty;

    /// <summary>
    /// Pages inherit this as their background.
    /// </summary>
    public override Color BackColor
    {
        get => _contentBack.Or(Theme.Window);
        set => ContentBackColor = value;
    }

    private bool ShouldSerializeBackColor() => false;

    #endregion

    #region Pages

    public XTabPage AddTab(string text, Image? image = null)
    {
        var p = new XTabPage(text) { Image = image };
        Controls.Add(p);
        Controls.SetChildIndex(p, 0);
        // Selection follows stock TabControl semantics: only the first page auto-selects
        // (handled in OnControlAdded); adding more pages does not steal selection.
        return p;
    }

    public bool CloseTab(XTabPage page)
    {
        var args = new TabPageCancelEventArgs(page);
        TabClosing?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        Controls.Remove(page);
        TabClosed?.Invoke(this, new TabPageEventArgs(page));
        page.Dispose();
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
        SuspendLayout();
        foreach (var p in TabPages)
        {
            p.Visible = p == page;
        }

        ResumeLayout();
        Relayout(animate: true);
        if (changed)
        {
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    void IXTabHost.OnPageChanged(XTabPage page) => Relayout();

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is not XTabPage page)
        {
            return;
        }

        _pages.Add(page);
        page.Dock = DockStyle.Fill;
        var pages = TabPages;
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

        Relayout();
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control is not XTabPage page)
        {
            return;
        }

        _pages.Remove(page);
        if (_selected == page)
        {
            _selected = null;
            var pages = TabPages;
            if (pages.Count > 0)
            {
                SelectPage(pages[0]);
            }
        }

        Relayout();
    }

    #endregion

    #region Layout

    private bool Horizontal => _alignment is XTabAlignment.Top or XTabAlignment.Bottom;

    private Rectangle HeaderRect => _alignment switch
    {
        XTabAlignment.Top => new Rectangle(0, 0, Width, S(_headerSize)),
        XTabAlignment.Bottom => new Rectangle(0, Height - S(_headerSize), Width, S(_headerSize)),
        XTabAlignment.Left => new Rectangle(0, 0, S(_sideHeaderWidth), Height),
        _ => new Rectangle(Width - S(_sideHeaderWidth), 0, S(_sideHeaderWidth), Height),
    };

    public override Rectangle DisplayRectangle
    {
        get
        {
            var h = HeaderRect;
            int b = _showBorder ? 1 : 0;
            var r = _alignment switch
            {
                XTabAlignment.Top => Rectangle.FromLTRB(b, h.Bottom, Width - b, Height - b),
                XTabAlignment.Bottom => Rectangle.FromLTRB(b, b, Width - b, h.Top),
                XTabAlignment.Left => Rectangle.FromLTRB(h.Right, b, Width - b, Height - b),
                _ => Rectangle.FromLTRB(b, b, h.Left, Height - b),
            };
            return new Rectangle(r.X, r.Y, Math.Max(0, r.Width), Math.Max(0, r.Height));
        }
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

    private void Relayout(bool animate = false)
    {
        LayoutTabs();
        PerformLayout();
        UpdateIndicator(animate);
        Invalidate();
    }

    private void LayoutTabs()
    {
        _tabs.Clear();
        _overflowRect = Rectangle.Empty;
        var pages = TabPages;
        if (pages.Count == 0 || !IsHandleCreated && Width == 0)
        {
            return;
        }

        var hr = HeaderRect;
        int closeW = _showClose ? S(22) : 0;
        using var g = CreateGraphics();

        if (!Horizontal)
        {
            int y = hr.Top + S(6);
            int ih = S(_headerSize);
            foreach (var p in pages)
            {
                var r = new Rectangle(hr.Left + S(6), y, hr.Width - S(12), ih);
                _tabs.Add((p, r, CloseRectFor(r, p)));
                y += ih + S(2);
            }

            return;
        }

        // Measure with the font the selected tab is drawn with, so selecting never truncates.
        using var measureFont = _style == XTabStyle.Underline ? new Font(Font, FontStyle.Bold) : (Font)Font.Clone();
        var widths = pages.Select(p =>
        {
            int w = TextRenderer.MeasureText(
                g,
                p.Text,
                measureFont,
                Size.Empty,
                TextFormatFlags.NoPadding).Width + S(28) + (p.Image != null ? S(22) : 0) + (_showClose && p.ShowCloseButton ? closeW : 0);
            return _sizeMode == XTabSizeMode.Fixed ? S(_fixedWidth) : Math.Max(S(_minWidth), w);
        }).ToList();

        int avail = hr.Width - S(8);
        if (_sizeMode == XTabSizeMode.Fill)
        {
            widths = widths.Select(_ => Math.Max(S(_minWidth), avail / pages.Count)).ToList();
        }

        int total = widths.Sum();
        bool overflow = total > avail;
        if (overflow)
        {
            avail -= S(32);
            _overflowRect = new Rectangle(hr.Right - S(32), hr.Top + (hr.Height - S(28)) / 2, S(28), S(28));
        }

        // keep selected tab visible
        int selIndex = _selected == null ? -1 : _pages.IndexOf(_selected);
        if (selIndex >= 0)
        {
            int selStart = widths.Take(selIndex).Sum();
            int selEnd = selStart + widths[selIndex];
            if (selStart < _scroll)
            {
                _scroll = selStart;
            }

            if (selEnd > _scroll + avail)
            {
                _scroll = selEnd - avail;
            }
        }

        _scroll = overflow ? Math.Clamp(_scroll, 0, Math.Max(0, total - avail)) : 0;

        int x = hr.Left + S(4) - _scroll;
        for (int i = 0; i < pages.Count; i++)
        {
            var r = new Rectangle(x, hr.Top, widths[i], hr.Height);
            if (_style != XTabStyle.Underline)
            {
                r.Inflate(0, -S(4));
            }

            if (r.Right > hr.Left && r.Left < hr.Left + S(4) + avail)
            {
                _tabs.Add((pages[i], r, CloseRectFor(r, pages[i])));
            }

            x += widths[i];
        }
    }

    private Rectangle CloseRectFor(Rectangle r, XTabPage p)
    {
        if (!_showClose || !p.ShowCloseButton)
        {
            return Rectangle.Empty;
        }

        int s = S(18);
        return new Rectangle(r.Right - s - S(6), r.Top + (r.Height - s) / 2, s, s);
    }

    private void UpdateIndicator(bool animate)
    {
        var t = _tabs.FirstOrDefault(x => x.Page == _selected);
        if (t.Page == null)
        {
            return;
        }

        float pos = Horizontal ? t.Bounds.Left + S(10f) : t.Bounds.Top + S(8f);
        float len = Horizontal ? t.Bounds.Width - S(20f) : t.Bounds.Height - S(16f);
        int d = animate && IsHandleCreated ? AnimationDuration + 80 : 0;
        _indPos.AnimateTo(pos, d);
        _indLen.AnimateTo(len, d);
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var hr = HeaderRect;
        using (var b = new SolidBrush(BackColor))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        using (var b = new SolidBrush(_headerBack.Or(t.TabStripBack)))
        {
            g.FillRectangle(b, hr);
        }

        var border = _border.Or(t.Border);
        if (_showBorder)
        {
            using var p = new Pen(border);
            g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        var state = g.Save();
        g.SetClip(hr);
        var indicator = _indicator.Or(t.Accent);
        foreach (var (page, r, close) in _tabs)
        {
            bool sel = page == _selected;
            bool hover = page == _hoverTab;
            var acc = page.TabAccentColor.Or(indicator);
            switch (_style)
            {
                case XTabStyle.Pill:
                    {
                        var pr = RectangleF.Inflate(r, -S(2f), 0);
                        if (sel)
                        {
                            Painter.FillShape(g, _selBack.Or(acc), pr, Horizontal ? pr.Height / 2 : S(6f), CornerShape);
                        }
                        else if (hover)
                        {
                            Painter.FillShape(
                                g,
                                _hoverBack.Or(ColorUtil.WithAlpha(t.Text, 20)),
                                pr,
                                Horizontal ? pr.Height / 2 : S(6f),
                                CornerShape);
                        }

                        break;
                    }

                case XTabStyle.Card:
                    {
                        var cr = new RectangleF(r.X + S(1f), r.Y, r.Width - S(2f), r.Height + (Horizontal ? S(6f) : 0));
                        if (sel)
                        {
                            Painter.FillShape(g, _selBack.Or(BackColor), cr, S((float)CornerRadius), CornerShape);
                            Painter.DrawShape(g, border, S(1f), cr, S((float)CornerRadius), CornerShape);
                        }
                        else if (hover)
                        {
                            Painter.FillShape(g, _hoverBack.Or(ColorUtil.WithAlpha(t.Text, 15)), cr, S((float)CornerRadius), CornerShape);
                        }

                        break;
                    }

                default:
                    if (hover && !sel)
                    {
                        Painter.FillShape(
                            g,
                            _hoverBack.Or(ColorUtil.WithAlpha(t.Text, 15)),
                            RectangleF.Inflate(r, -S(2f), -S(4f)),
                            S(4f),
                            CornerShape);
                    }

                    if (sel && !Horizontal)
                    {
                        Painter.FillShape(g, _selBack.Or(ColorUtil.WithAlpha(acc, 35)), r, S(4f), CornerShape);
                    }

                    break;
            }

            var fore = sel
                ? (_style == XTabStyle.Pill ? _selFore.Or(t.AccentText) : _selFore.Or(t.TabSelectedText))
                : _tabFore.Or(t.TextMuted);
            if (!Enabled)
            {
                fore = t.TextDisabled;
            }

            int x = r.Left + S(12);
            if (page.Image != null)
            {
                int s = S(16);
                Painter.DrawImage(g, page.Image, new Rectangle(x, r.Top + (r.Height - s) / 2, s, s), Enabled);
                x += s + S(6);
            }

            int right = close.IsEmpty ? r.Right - S(8) : close.Left - S(2);
            var font = sel && _style == XTabStyle.Underline ? new Font(Font, FontStyle.Bold) : Font;
            TextRenderer.DrawText(g, page.Text, font, Rectangle.FromLTRB(x, r.Top, right, r.Bottom), fore,
                (Horizontal && _sizeMode != XTabSizeMode.Auto && page.Image == null
                    ? TextFormatFlags.HorizontalCenter
                    : TextFormatFlags.Left) |
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            if (!ReferenceEquals(font, Font))
            {
                font.Dispose();
            }

            if (!close.IsEmpty && (sel || hover))
            {
                if (hover && _hoverClose)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(fore, 40), close, close.Width / 2f, CornerShape);
                }

                Painter.CloseGlyph(g, fore, close, S(7f), S(1.2f));
            }
        }

        if (_style == XTabStyle.Underline && _selected != null && _tabs.Exists(x => x.Page == _selected))
        {
            float pos = _indPos.Value;
            float len = _indLen.Value;
            float th = S((float)_indicatorThickness);
            var acc = _selected.TabAccentColor.Or(indicator);
            var ir = _alignment switch
            {
                XTabAlignment.Top => new RectangleF(pos, hr.Bottom - th, len, th),
                XTabAlignment.Bottom => new RectangleF(pos, hr.Top, len, th),
                XTabAlignment.Left => new RectangleF(hr.Left + S(6f), pos, th, len),
                _ => new RectangleF(hr.Right - S(6f) - th, pos, th, len),
            };
            Painter.FillShape(g, acc, Horizontal ? t.AccentGradientEnd : Color.Empty, 0, ir, th / 2, CornerShape);
        }

        g.Restore(state);

        if (!_overflowRect.IsEmpty)
        {
            if (_hoverOverflow)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 25), _overflowRect, S(4f), CornerShape);
            }

            Painter.Chevron(g, t.Text, _overflowRect, S(8f), ArrowDirection.Down, S(1.3f));
        }

        if (_showBorder && _style != XTabStyle.Pill)
        {
            using var p = new Pen(border);
            switch (_alignment)
            {
                case XTabAlignment.Top:
                    g.DrawLine(p, 0, hr.Bottom - 1, Width, hr.Bottom - 1);
                    break;
                case XTabAlignment.Bottom:
                    g.DrawLine(p, 0, hr.Top, Width, hr.Top);
                    break;
                case XTabAlignment.Left:
                    g.DrawLine(p, hr.Right - 1, 0, hr.Right - 1, Height);
                    break;
                default:
                    g.DrawLine(p, hr.Left, 0, hr.Left, Height);
                    break;
            }
        }
    }

    #endregion

    #region Input

    internal bool IsOverHeaderItem(Point client) => _tabs.Exists(t => t.Bounds.Contains(client)) || _overflowRect.Contains(client);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = _tabs.FirstOrDefault(t => t.Bounds.Contains(e.Location));
        bool onClose = hit.Page != null && !hit.Close.IsEmpty && hit.Close.Contains(e.Location);
        bool ov = _overflowRect.Contains(e.Location);
        if (hit.Page != _hoverTab || onClose != _hoverClose || ov != _hoverOverflow)
        {
            _hoverTab = hit.Page;
            _hoverClose = onClose;
            _hoverOverflow = ov;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverTab = null;
        _hoverClose = _hoverOverflow = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_overflowRect.Contains(e.Location) && e.Button == MouseButtons.Left)
        {
            ShowOverflowMenu();
            return;
        }

        var hit = _tabs.FirstOrDefault(t => t.Bounds.Contains(e.Location));
        if (hit.Page == null)
        {
            return;
        }

        if (e.Button == MouseButtons.Middle && _showClose && hit.Page.ShowCloseButton && !DesignMode)
        {
            CloseTab(hit.Page);
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (!hit.Close.IsEmpty && hit.Close.Contains(e.Location) && !DesignMode)
        {
            CloseTab(hit.Page);
            return;
        }

        SelectPage(hit.Page);
    }

    private void ShowOverflowMenu()
    {
        _overflowMenu?.Dispose();
        _overflowMenu = new XContextMenuStrip();
        foreach (var p in TabPages)
        {
            var page = p;
            var item = new ToolStripMenuItem(p.Text, p.Image) { Checked = p == _selected };
            item.Click += (_, _) => SelectPage(page);
            _overflowMenu.Items.Add(item);
        }

        _overflowMenu.Show(this, new Point(_overflowRect.Left, _overflowRect.Bottom));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_overflowRect.IsEmpty && HeaderRect.Contains(e.Location))
        {
            _scroll -= Math.Sign(e.Delta) * S(60);
            var keep = _selected;
            _selected = null; // don't snap back to selection while wheeling
            LayoutTabs();
            _selected = keep;
            Invalidate();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var pages = TabPages;
        if (pages.Count > 0 && ContainsFocus)
        {
            int i = _selected == null ? -1 : pages.ToList().IndexOf(_selected);
            if (keyData == (Keys.Control | Keys.Tab))
            {
                SelectPage(pages[(i + 1) % pages.Count]);
                return true;
            }

            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab))
            {
                SelectPage(pages[(i - 1 + pages.Count) % pages.Count]);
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
            _overflowMenu?.Dispose();
        }

        base.Dispose(disposing);
    }
}
