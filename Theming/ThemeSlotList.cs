using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;

namespace XUI.Theming;

/// <summary>
/// The grouped, filterable list of theme colors with swatches, hex values and contrast badges.
/// </summary>
internal sealed class ThemeSlotList : XControl
{
    private readonly XScrollBar _vbar = new() { Orientation = Orientation.Vertical };
    private readonly List<(ThemeColorSlot? Slot, string Group)> _rows = [];
    private readonly HashSet<string> _collapsed = [];
    private Dictionary<string, (double Worst, bool Fails)> _badges = [];
    private XTheme? _theme;
    private string _filter = "";
    private int _scroll;
    private int _hot = -1;

    public ThemeSlotList()
    {
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
        _vbar.Scroll += (_, _) =>
        {
            _scroll = _vbar.Value;
            Invalidate();
        };
        Controls.Add(_vbar);
    }

    public event EventHandler? SelectedChanged;
    public event EventHandler? SlotActivated;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemeColorSlot? Selected
 { get; private set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XTheme? EditedTheme
    {
        get => _theme;
        set
        {
            _theme = value;
            RefreshBadges();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Filter
    {
        get => _filter;
        set
        {
            _filter = value ?? "";
            Rebuild();
        }
    }

    public void RefreshBadges()
    {
        _badges = [];
        if (_theme != null)
        {
            foreach (var c in ThemeContrast.Audit(_theme))
            {
                foreach (var key in new[] { c.ForegroundKey, c.BackgroundKey })
                {
                    var (worst, fails) = _badges.GetValueOrDefault(key, (double.MaxValue, false));
                    double margin = c.Ratio / c.Required;
                    _badges[key] = (Math.Min(worst, margin), fails || !c.Passes);
                }
            }
        }

        Rebuild();
    }

    private int RowH => S(30);

    private void Rebuild()
    {
        _rows.Clear();
        foreach (var grp in ThemeSlots.All.GroupBy(s => s.Group))
        {
            var items = grp
                .Where(s => _filter.Length == 0
                    || s.Display.Contains(_filter, StringComparison.CurrentCultureIgnoreCase)
                    || s.Key.Contains(_filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (items.Count == 0)
            {
                continue;
            }

            _rows.Add((null, grp.Key));
            if (_collapsed.Contains(grp.Key) && _filter.Length == 0)
            {
                continue;
            }

            foreach (var s in items)
            {
                _rows.Add((s, grp.Key));
            }
        }

        UpdateScroll();
        Invalidate();
    }

    private void UpdateScroll()
    {
        int content = _rows.Count * RowH;
        _vbar.Visible = content > Height;
        _vbar.SetBounds(Width - S(12), 0, S(12), Height);
        _vbar.Maximum = content;
        _vbar.LargeChange = Math.Max(1, Height);
        _vbar.SmallChange = RowH;
        _scroll = _vbar.Visible ? Math.Clamp(_scroll, 0, Math.Max(0, content - Height)) : 0;
        _vbar.Value = _scroll;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScroll();
    }

    public void Select(string key)
    {
        if (ThemeSlots.Find(key) is not { } s)
        {
            return;
        }

        if (_collapsed.Remove(s.Group))
        {
            Rebuild();
        }

        Selected = s;
        int i = _rows.FindIndex(r => r.Slot == s);
        if (i >= 0)
        {
            int y = i * RowH;
            if (y < _scroll)
            {
                _scroll = y;
            }
            else if (y + RowH > _scroll + Height)
            {
                _scroll = y + RowH - Height;
            }

            UpdateScroll();
        }

        Invalidate();
        SelectedChanged?.Invoke(this, EventArgs.Empty);
    }

    private int RowAt(Point p)
    {
        int i = (p.Y + _scroll) / RowH;
        return i >= 0 && i < _rows.Count ? i : -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int i = RowAt(e.Location);
        if (i != _hot)
        {
            _hot = i;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        int i = RowAt(e.Location);
        if (i < 0)
        {
            return;
        }

        var (slot, group) = _rows[i];
        if (slot == null)
        {
            if (!_collapsed.Remove(group))
            {
                _collapsed.Add(group);
            }

            Rebuild();
            return;
        }

        Select(slot.Key);
        if (e.Clicks >= 2)
        {
            SlotActivated?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_vbar.Visible)
        {
            return;
        }

        _scroll = Math.Clamp(_scroll - Math.Sign(e.Delta) * RowH * 3, 0, Math.Max(0, _rows.Count * RowH - Height));
        _vbar.Value = _scroll;
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Enter
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var slots = _rows.Where(r => r.Slot != null).Select(r => r.Slot!).ToList();
        if (slots.Count == 0)
        {
            return;
        }

        int i = Selected == null ? -1 : slots.IndexOf(Selected);
        if (e.KeyCode == Keys.Down)
        {
            Select(slots[Math.Min(slots.Count - 1, i + 1)].Key);
        }
        else if (e.KeyCode == Keys.Up)
        {
            Select(slots[Math.Max(0, i - 1)].Key);
        }
        else if (e.KeyCode == Keys.Enter && Selected != null)
        {
            SlotActivated?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            return;
        }

        e.Handled = true;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.Surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        if (_theme == null)
        {
            return;
        }

        int w = Width - (_vbar.Visible ? S(12) : 0);
        using var bold = new Font(Font, FontStyle.Bold);
        var flags = TextFormatFlags.Left
            | TextFormatFlags.VerticalCenter
            | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis
            | TextFormatFlags.NoPrefix;
        int first = _scroll / RowH;
        int last = Math.Min(_rows.Count - 1, (_scroll + Height) / RowH);
        for (int i = first; i <= last; i++)
        {
            var (slot, group) = _rows[i];
            var r = new Rectangle(0, i * RowH - _scroll, w, RowH);
            if (slot == null)
            {
                bool col = _collapsed.Contains(group) && _filter.Length == 0;
                Painter.Chevron(
                    g,
                    t.TextMuted,
                    new RectangleF(r.Left + S(6), r.Top, S(14), r.Height),
                    S(6f),
                    col ? ArrowDirection.Right : ArrowDirection.Down,
                    S(1.4f));
                TextRenderer.DrawText(g, group, bold, Rectangle.FromLTRB(r.Left + S(24), r.Top, r.Right, r.Bottom), t.Text, flags);
                continue;
            }

            bool sel = slot == Selected;
            if (sel)
            {
                Painter.FillShape(
                    g,
                    ColorUtil.WithAlpha(t.Accent, Focused ? 60 : 40),
                    Rectangle.Inflate(r, -S(4), -S(1)),
                    S(4f),
                    CornerShape);
            }
            else if (i == _hot)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 16), Rectangle.Inflate(r, -S(4), -S(1)), S(4f), CornerShape);
            }

            var c = slot.Get(_theme);
            var sw = new Rectangle(r.Left + S(24), r.Top + (r.Height - S(18)) / 2, S(18), S(18));
            if (c.IsEmpty)
            {
                Painter.DrawShape(g, t.Border, S(1f), sw, S(4f), CornerShape);
                using var p = new Pen(t.TextMuted, 1f);
                g.DrawLine(p, sw.Left + S(3), sw.Bottom - S(3), sw.Right - S(3), sw.Top + S(3));
            }
            else
            {
                if (c.A < 255)
                {
                    using (var hb = new HatchBrush(HatchStyle.SmallCheckerBoard, Color.FromArgb(200, 200, 200), Color.White))
                    {
                        g.FillRectangle(hb, sw);
                    }
                }

                Painter.FillShape(g, c, sw, S(4f), CornerShape);
                Painter.DrawShape(g, ColorUtil.WithAlpha(t.Text, 60), S(1f), sw, S(4f), CornerShape);
            }

            string hex = c.IsEmpty ? "none" : c.A < 255 ? $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            int badgeW = S(58);
            int hexW = S(84);
            TextRenderer.DrawText(
                g,
                slot.Display,
                Font,
                Rectangle.FromLTRB(sw.Right + S(8), r.Top, r.Right - hexW - badgeW, r.Bottom),
                t.Text,
                flags);
            TextRenderer.DrawText(g, hex, Font, new Rectangle(r.Right - hexW - badgeW, r.Top, hexW, r.Height), t.TextMuted, flags);
            if (_badges.TryGetValue(slot.Key, out var badge))
            {
                var br = new Rectangle(r.Right - badgeW + S(4), r.Top + S(6), badgeW - S(12), r.Height - S(12));
                if (badge.Fails)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Danger, 50), br, br.Height / 2f, CornerShape);
                    TextRenderer.DrawText(
                        g,
                        "fails",
                        Font,
                        br,
                        t.Danger,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                }
                else
                {
                    TextRenderer.DrawText(
                        g,
                        "",
                        Navigation.GlyphPainter.GetFont(Font.Height * 0.75f),
                        br,
                        t.Success,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }
    }
}
