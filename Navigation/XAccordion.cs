using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// Outlook-style navigation bar: collapsible groups (animated) with items, glyph icons, badges, search, a
/// selected-item pill, and a compact icon-only mode (hamburger) with fly-out menus.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ItemClick)), DefaultProperty(nameof(Items))]
[Designer(typeof(Design.XAccordionDesigner))]
[Design.SmartTag(nameof(Items), nameof(Compact), nameof(ShowSearch), nameof(ShowHamburger), nameof(AllowMultipleExpanded))]
[Docking(DockingBehavior.Ask)]
[Description("Accordion / navigation bar with groups, badges, search and compact mode.")]
public class XAccordion : XControl
{
    private readonly List<XAccordionGroup> _groups = [];
    private string _items = "";
    private XAccordionItem? _selected;
    private object? _hot;
    private bool _compact;
    private bool _showSearch;
    private bool _showHamburger = true;
    private bool _multiExpand = true;
    private int _expandedWidth = 260;
    private int _compactWidth = 48;
    private int _scroll;
    private readonly AnimatedValue _width = new(260);

    private readonly XTextBox _search = new()
    {
        PlaceholderText = "Search",
        ShowClearButton = true
    };

    private readonly XScrollBar _bar = new() { Orientation = Orientation.Vertical };
    private readonly List<(object Element, Rectangle Bounds)> _layout = [];
    private XToolTip? _tip;
    private Color _selBack;
    private Color _headerFore;

    public XAccordion()
    {
        SetStyle(ControlStyles.Selectable, true);
        _search.TextChanged += (_, _) =>
        {
            _scroll = 0;
            Invalidate();
        };
        _search.Visible = false;
        _bar.Scroll += (_, _) =>
        {
            _scroll = _bar.Value;
            Invalidate();
        };
        Controls.Add(_search);
        Controls.Add(_bar);
        Dock = DockStyle.Left;
    }

    protected override Size DefaultSize => new(260, 400);

    public event EventHandler<AccordionItemEventArgs>? ItemClick;
    public event EventHandler? SelectedItemChanged;
    public event EventHandler? CompactChanged;

    #region Properties

    [Browsable(false)]
    public List<XAccordionGroup> Groups => _groups;

    /// <summary>
    /// Outline: groups at column 0, items indented two spaces; "Text|glyph|badge".
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true)]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [Description("Groups and items as an outline:\nMail|E715\n  Inbox|E8F6|12\n  Sent|E724")]
    public string Items
    {
        get => _items;
        set
        {
            _items = value ?? "";
            _groups.Clear();
            XAccordionGroup? cur = null;
            foreach (var raw in _items.Replace("\r\n", "\n").Split('\n'))
            {
                if (raw.Trim().Length == 0)
                {
                    continue;
                }

                bool indented = raw.StartsWith(' ') || raw.StartsWith('\t');
                var parts = raw.Trim().Split('|');
                string text = parts[0].Trim();
                string glyph = parts.Length > 1 ? parts[1].Trim() : "";
                string badge = parts.Length > 2 ? parts[2].Trim() : "";
                if (!indented || cur == null)
                {
                    cur = AddGroup(text, glyph);
                }
                else
                {
                    cur.AddItem(text, glyph, badge);
                }
            }

            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XAccordionItem? SelectedItem
    {
        get => _selected;
        set
        {
            if (_selected == value)
            {
                return;
            }

            _selected = value;
            Invalidate();
            SelectedItemChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Icon-only mode.")]
    public bool Compact
    {
        get => _compact;
        set
        {
            if (_compact == value)
            {
                return;
            }

            _compact = value;
            _width.AnimateTo(S(value ? _compactWidth : _expandedWidth), IsHandleCreated && !DesignMode ? 220 : 0);
            if (!IsHandleCreated || DesignMode)
            {
                Width = (int)_width.Target;
            }

            _search.Visible = _showSearch && !value;
            Invalidate();
            CompactChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ShowSearch
    {
        get => _showSearch;
        set
        {
            _showSearch = value;
            _search.Visible = value && !_compact;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Hamburger button that toggles Compact.")]
    public bool ShowHamburger
    {
        get => _showHamburger;
        set
        {
            _showHamburger = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("False = opening a group closes the others.")]
    public bool AllowMultipleExpanded
    {
        get => _multiExpand;
        set => _multiExpand = value;
    }

    [Category("Layout"), DefaultValue(260)]
    public int ExpandedWidth
    {
        get => _expandedWidth;
        set
        {
            _expandedWidth = Math.Max(120, value);
            if (!_compact)
            {
                Width = S(value);
                _width.Snap(Width);
            }
        }
    }

    [Category("Layout"), DefaultValue(48)]
    public int CompactWidth
    {
        get => _compactWidth;
        set
        {
            _compactWidth = Math.Max(32, value);
            if (_compact)
            {
                Width = S(value);
                _width.Snap(Width);
            }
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
    public Color GroupForeColor
    {
        get => _headerFore;
        set
        {
            _headerFore = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeSelectedBackColor() => !_selBack.IsEmpty;
    private bool ShouldSerializeGroupForeColor() => !_headerFore.IsEmpty;
    private void ResetSelectedBackColor() => SelectedBackColor = Color.Empty;
    private void ResetGroupForeColor() => GroupForeColor = Color.Empty;

    #endregion

    public XAccordionGroup AddGroup(string text, string glyph = "")
    {
        var g = new XAccordionGroup(text, glyph) { _owner = this };
        _groups.Add(g);
        Invalidate();
        return g;
    }

    internal void OnGroupToggled(XAccordionGroup g)
    {
        if (g.Expanded && !_multiExpand)
        {
            foreach (var other in _groups.Where(o => o != g && o.Expanded))
            {
                other.Expanded = false;
            }
        }

        g.Progress.AnimateTo(g.Expanded ? 1 : 0, IsHandleCreated && !DesignMode ? 200 : 0);
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _width.Snap(Width);
    }

    private string Filter => _showSearch && !_compact ? _search.Text.Trim() : "";

    private int TopArea => (_showHamburger ? S(44) : S(6)) + (_search.Visible ? S(44) : 0);

    private void DoLayout()
    {
        _layout.Clear();
        int y = TopArea - _scroll;
        int w = Width - (_bar.Visible ? S(12) : 0);
        string f = Filter;
        foreach (var g in _groups.Where(g => g.Visible))
        {
            var items = g.Items
                .Where(i => i.Visible && (f.Length == 0 || i.Text.Contains(f, StringComparison.CurrentCultureIgnoreCase)))
                .ToList();
            if (f.Length > 0 && items.Count == 0 && !g.Text.Contains(f, StringComparison.CurrentCultureIgnoreCase))
            {
                continue;
            }

            _layout.Add((g, new Rectangle(0, y, w, S(40))));
            y += S(40);
            if (_compact)
            {
                continue;
            }

            float p = f.Length > 0 ? 1 : g.Progress.Value;
            int full = items.Count * S(36);
            int shown = (int)(full * p);
            int iy = y;
            foreach (var it in items)
            {
                if (iy - y >= shown)
                {
                    break;
                }

                _layout.Add((it, new Rectangle(0, iy, w, S(36))));
                iy += S(36);
            }

            y += shown;
        }

        int content = y + _scroll;
        bool need = content > Height;
        if (_bar.Visible != need)
        {
            _bar.Visible = need;
        }

        _bar.SetBounds(Width - S(12), TopArea, S(12), Math.Max(0, Height - TopArea));
        _bar.Maximum = Math.Max(0, content - TopArea);
        _bar.LargeChange = Math.Max(1, Height - TopArea);
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, content - Height));
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        // animated compact/expand width (paint-driven, no timer)
        if (_width.IsAnimating)
        {
            int w = (int)_width.Value;
            if (Width != w)
            {
                Width = w;
            }
        }

        var g = e.Graphics;
        var t = Theme;
        var back = BackColor == Parent?.BackColor || BackColor.IsEmpty ? t.SurfaceAlt : BackColor;
        using (var b = new SolidBrush(back))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        using (var p = new Pen(t.Border))
        {
            g.DrawLine(p, Width - 1, 0, Width - 1, Height);
        }

        if (_search.Visible)
        {
            _search.SetBounds(S(8), (_showHamburger ? S(44) : S(6)) + S(4), Width - S(16), S(32));
        }

        if (_showHamburger)
        {
            var hr = new Rectangle(S(4), S(4), S(40), S(36));
            if (Equals(_hot, "hamburger"))
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 20), hr, S(4f), CornerShape);
            }

            GlyphPainter.Draw(g, "E700", hr, t.Text, S(16f));
        }

        DoLayout();
        var state = g.Save();
        g.SetClip(new Rectangle(0, TopArea, Width, Height - TopArea));
        var headFore = _headerFore.Or(t.Text);
        foreach (var (el, r) in _layout)
        {
            bool hot = ReferenceEquals(_hot, el);
            var inner = Rectangle.Inflate(r, -S(4), -S(2));
            if (el is XAccordionGroup grp)
            {
                if (hot)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 18), inner, S(4f), CornerShape);
                }

                bool groupSelected = _compact && _selected?.Group == grp;
                if (groupSelected)
                {
                    Painter.FillShape(g, _selBack.Or(ColorUtil.WithAlpha(t.Accent, 50)), inner, S(4f), CornerShape);
                }

                GlyphPainter.DrawIcon(
                    g,
                    grp.Image,
                    grp.Glyph.Length > 0 ? grp.Glyph : "E8B7",
                    new Rectangle(S(4), r.Top, S(40), r.Height),
                    headFore,
                    S(16f));
                if (!_compact)
                {
                    using var bold = new Font(Font, FontStyle.Bold);
                    TextRenderer.DrawText(g, grp.Text, bold, Rectangle.FromLTRB(S(48), r.Top, r.Right - S(32), r.Bottom), headFore,
                        TextFormatFlags.VerticalCenter
                            | TextFormatFlags.Left
                            | TextFormatFlags.EndEllipsis
                            | TextFormatFlags.PreserveGraphicsClipping);
                    float rot = grp.Progress.Value;
                    Painter.Chevron(
                        g,
                        t.TextMuted,
                        new RectangleF(r.Right - S(30), r.Top, S(20), r.Height),
                        S(8f),
                        rot > 0.5f ? ArrowDirection.Up : ArrowDirection.Down,
                        S(1.4f));
                }
            }
            else if (el is XAccordionItem it)
            {
                bool sel = it == _selected;
                if (sel)
                {
                    Painter.FillShape(g, _selBack.Or(ColorUtil.WithAlpha(t.Accent, 45)), inner, S(4f), CornerShape);
                }
                else if (hot && it.Enabled)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 16), inner, S(4f), CornerShape);
                }

                if (sel)
                {
                    Painter.FillShape(
                        g,
                        t.Accent,
                        new RectangleF(inner.Left, inner.Top + inner.Height * 0.25f, S(3f), inner.Height * 0.5f),
                        S(1.5f),
                        CornerShape);
                }

                var fore = it.Enabled ? t.Text : t.TextDisabled;
                GlyphPainter.DrawIcon(
                    g,
                    it.Image,
                    it.Glyph,
                    new Rectangle(S(32), r.Top, S(24), r.Height),
                    it.Enabled ? t.TextMuted : t.TextDisabled,
                    S(15f),
                    it.Enabled);
                int right = r.Right - S(10);
                if (it.Badge.Length > 0)
                {
                    int bw = Math.Max(S(22), TextRenderer.MeasureText(g, it.Badge, Font).Width + S(6));
                    var br = new Rectangle(right - bw, r.Top + (r.Height - S(20)) / 2, bw, S(20));
                    Painter.FillShape(g, sel ? t.Accent : ColorUtil.WithAlpha(t.Accent, 70), br, S(10f), CornerShape);
                    TextRenderer.DrawText(
                        g,
                        it.Badge,
                        Font,
                        br,
                        sel ? t.AccentText : t.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping);
                    right = br.Left - S(6);
                }

                TextRenderer.DrawText(g, it.Text, Font, Rectangle.FromLTRB(S(62), r.Top, right, r.Bottom), fore,
                    TextFormatFlags.VerticalCenter
                        | TextFormatFlags.Left
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPrefix
                        | TextFormatFlags.PreserveGraphicsClipping);
            }
        }

        g.Restore(state);
    }

    // Group progress and width animate outside XControl's own list, so keep the vsync-paced loop alive here.
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x000F /*WM_PAINT*/ && (_width.IsAnimating || _groups.Any(g => g.Progress.IsAnimating)))
        {
            FramePacer.EndFrame();
            Invalidate();
        }
    }

    private object? HitElement(Point p)
    {
        if (_showHamburger && new Rectangle(S(4), S(4), S(40), S(36)).Contains(p))
        {
            return "hamburger";
        }

        if (p.Y < TopArea)
        {
            return null;
        }

        foreach (var (el, r) in _layout)
        {
            if (r.Contains(p))
            {
                return el;
            }
        }

        return null;
    }

    private XToolTip Tip => _tip ??= new XToolTip();

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = HitElement(e.Location);
        if (!ReferenceEquals(hit, _hot))
        {
            _hot = hit;
            Cursor = hit != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
            string? tip = hit switch
            {
                XAccordionGroup gr when _compact => gr.Text,
                XAccordionItem it when it.ToolTipText.Length > 0 => it.ToolTipText,
                "hamburger" => _compact ? "Expand" : "Collapse",
                _ => null,
            };
            if (tip != null)
            {
                Tip.ShowAt(tip, this, new Point(e.X + S(16), e.Y + S(12)), 2500);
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

        Focus();
        switch (HitElement(e.Location))
        {
            case "hamburger":
                Compact = !Compact;
                break;
            case XAccordionGroup g when _compact:
                ShowFlyout(g, e.Location);
                break;
            case XAccordionGroup g:
                g.Expanded = !g.Expanded;
                break;
            case XAccordionItem it when it.Enabled:
                SelectedItem = it;
                ItemClick?.Invoke(this, new AccordionItemEventArgs(it));
                break;
        }
    }

    private void ShowFlyout(XAccordionGroup g, Point at)
    {
        var menu = new XContextMenuStrip();
        menu.Items.Add(new ToolStripLabel(g.Text) { Font = new Font(Font, FontStyle.Bold) });
        foreach (var it in g.Items.Where(i => i.Visible))
        {
            var item = it;
            var mi = new ToolStripMenuItem(
                it.Text + (it.Badge.Length > 0 ? $"  ({it.Badge})" : ""),
                it.Image ?? (it.Glyph.Length > 0 ? GlyphPainter.ToBitmap(it.Glyph, S(16), Theme.Text) : null))
            {
                Enabled = it.Enabled,
                Checked = it == _selected
            };
            mi.Click += (_, _) =>
            {
                SelectedItem = item;
                ItemClick?.Invoke(this, new AccordionItemEventArgs(item));
            };
            menu.Items.Add(mi);
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        var r = _layout.FirstOrDefault(l => l.Element == g).Bounds;
        menu.Show(this, new Point(Width, r.Top));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _scroll = Math.Max(0, _scroll - Math.Sign(e.Delta) * S(40));
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Enter
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var items = _groups.Where(g => g.Visible && g.Expanded).SelectMany(g => g.Items).Where(i => i.Visible && i.Enabled).ToList();
        if (items.Count == 0)
        {
            return;
        }

        int i = _selected == null ? -1 : items.IndexOf(_selected);
        if (e.KeyCode == Keys.Down)
        {
            SelectedItem = items[Math.Min(items.Count - 1, i + 1)];
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Up)
        {
            SelectedItem = items[Math.Max(0, i - 1)];
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter && _selected != null)
        {
            ItemClick?.Invoke(this, new AccordionItemEventArgs(_selected));
            e.Handled = true;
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
}
