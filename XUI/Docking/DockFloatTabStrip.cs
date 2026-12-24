using System.Xml.Linq;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Docking;

/// <summary>
/// Tab strip of a floating window: along the bottom for tool windows, document-style along the top for document
/// windows (close buttons, pins, drag to reorder). Drag a tab off the strip to tear it into its own window.
/// </summary>
internal sealed class DockFloatTabStrip : Control
{
    private readonly DockFloatForm _form;
    private readonly List<(XDockPane Pane, Rectangle Bounds, Rectangle Button)> _tabs = [];
    private XDockPane? _hot;
    private XDockPane? _armed;
    private bool _hotButton;
    private Point _down;

    public DockFloatTabStrip(DockFloatForm form)
    {
        _form = form;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw,
            true);
    }

    private bool Doc => _form.IsDocumentWindow;

    private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

    private void LayoutTabs(Graphics g)
    {
        _tabs.Clear();
        int x = S(2);
        int avail = Width - S(4);
        var widths = _form.Panes
            .Select(p => TextRenderer.MeasureText(g, p.Text, Font).Width + (Doc ? S(48) : S(18)) + (p.Glyph.Length > 0 || p.Image != null
                ? S(20)
                : 0))
            .ToList();
        int total = widths.Sum();
        float scale = total > avail && total > 0 ? avail / (float)total : 1f;
        for (int i = 0; i < widths.Count; i++)
        {
            int w = Math.Max(Doc ? S(80) : S(30), (int)(widths[i] * scale));
            var r = Doc ? new Rectangle(x, S(2), w, Height - S(2)) : new Rectangle(x, 0, w, Height - S(2));
            var p = _form.Panes[i];
            var btn = Doc && (p.AllowClose || p.IsPinned)
                ? new Rectangle(r.Right - S(24), r.Top + (r.Height - S(18)) / 2, S(18), S(18))
                : Rectangle.Empty;
            _tabs.Add((p, r, btn));
            x += w;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var t = ThemeManager.Current;
        using (var b = new SolidBrush(Doc ? ColorUtil.Blend(t.Surface, t.Window, 0.5f) : t.Surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        LayoutTabs(g);
        foreach (var (pane, r, btn) in _tabs)
        {
            bool active = pane == _form.ActivePane;
            bool hot = pane == _hot;
            if (active)
            {
                using (var b = new SolidBrush(t.Window))
                {
                    g.FillRectangle(b, r);
                }
            }
            else if (hot)
            {
                using (var b = new SolidBrush(ColorUtil.WithAlpha(t.Text, 20)))
                {
                    g.FillRectangle(b, r);
                }
            }

            if (active)
            {
                using (var b = new SolidBrush(t.Accent))
                {
                    g.FillRectangle(b, r.Left, Doc ? r.Top : r.Bottom - S(2), r.Width, S(2));
                }
            }

            int tx = r.Left + S(Doc ? 10 : 8);
            if (pane.Glyph.Length > 0 || pane.Image != null)
            {
                GlyphPainter.DrawIcon(
                    g,
                    pane.Image,
                    pane.Glyph,
                    new Rectangle(tx, r.Top, S(16), r.Height),
                    active ? t.Accent : t.TextMuted,
                    S(12));
                tx += S(20);
            }

            int right = btn.IsEmpty ? r.Right - S(6) : btn.Left - S(2);
            TextRenderer.DrawText(g, pane.Text, Font, Rectangle.FromLTRB(tx, r.Top, right, r.Bottom), active ? t.Text : t.TextMuted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (btn.IsEmpty)
            {
                continue;
            }

            bool hotBtn = hot && _hotButton;
            if (pane.IsPinned)
            {
                if (hotBtn)
                {
                    using (var hb = new SolidBrush(ColorUtil.WithAlpha(t.Text, 30)))
                    {
                        g.FillRectangle(hb, btn);
                    }
                }

                GlyphPainter.Draw(g, "E840", btn, active ? t.Accent : t.TextMuted, S(10));
            }
            else if (active || hot || pane.IsModified)
            {
                if (hotBtn)
                {
                    using (var hb = new SolidBrush(ColorUtil.WithAlpha(t.Text, 30)))
                    {
                        g.FillRectangle(hb, btn);
                    }
                }

                if (pane.IsModified && !hot && !active)
                {
                    using (var db = new SolidBrush(t.TextMuted))
                    {
                        g.FillEllipse(db, Rectangle.Inflate(btn, -S(6), -S(6)));
                    }
                }
                else
                {
                    GlyphPainter.Draw(g, "E8BB", btn, active ? t.Text : t.TextMuted, S(9));
                }
            }
        }

        using (var p = new Pen(t.Border))
        {
            g.DrawLine(p, 0, Doc ? Height - 1 : 0, Width, Doc ? Height - 1 : 0);
        }
    }

    private (XDockPane? Pane, bool Button) HitTab(Point p)
    {
        foreach (var (pane, r, btn) in _tabs)
        {
            if (r.Contains(p))
            {
                return (pane, btn.Contains(p));
            }
        }

        return (null, false);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var (hit, onButton) = HitTab(e.Location);
        if (hit == null)
        {
            return;
        }

        var panel = _form.Panel;
        if (e.Button == MouseButtons.Middle)
        {
            panel.ClosePane(hit);
            return;
        }

        if (e.Button == MouseButtons.Right)
        {
            panel.ActivatePane(hit);
            panel.ShowPaneMenu(hit, this, e.Location);
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (onButton)
        {
            if (hit.IsPinned)
            {
                hit.IsPinned = false;
            }
            else
            {
                panel.ClosePane(hit);
            }

            return;
        }

        panel.ActivatePane(hit);
        _armed = hit;
        _down = e.Location;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_armed != null && e.Button == MouseButtons.Left)
        {
            // dragging a tab off the strip tears it out into its own floating window
            if (Math.Abs(e.Y - _down.Y) > S(12) || e.X < -S(8) || e.X > Width + S(8))
            {
                var pane = _armed;
                _armed = null;
                Capture = false;
                _form.Panel.TearOutFloat(pane, PointToScreen(e.Location));
                return;
            }

            // sideways inside the strip: reorder (pinned and unpinned tabs stay apart)
            var target = HitTab(e.Location).Pane;
            if (target != null && target != _armed && target.IsPinned == _armed.IsPinned)
            {
                var list = _form.Panes.ToList();
                int from = list.IndexOf(_armed);
                int to = list.IndexOf(target);
                list.RemoveAt(from);
                list.Insert(to, _armed);
                for (int i = 0; i < list.Count; i++)
                {
                    list[i].DockOrder = i;
                }

                _form.Resort();
                Invalidate();
            }

            return;
        }

        var (hot, onButton) = HitTab(e.Location);
        if (hot != _hot || onButton != _hotButton)
        {
            _hot = hot;
            _hotButton = onButton;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _armed = null;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = null;
        Invalidate();
    }
}
