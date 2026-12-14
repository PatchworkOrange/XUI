using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Docking;

/// <summary>
/// Auto-hide fly-out: caption with unpin / close, hosts the pane.
/// </summary>
internal sealed class DockFlyout : Control
{
    private readonly XDockPanel _panel;
    private int _hot = -1;

    [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public XDockPane? Pane
 { get; set; }

    public DockFlyout(XDockPanel panel)
    {
        _panel = panel;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw,
            true);
    }

    private int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);

    private Rectangle Caption => new(0, 0, Width, S(28));
    private Rectangle CloseRect => new(Width - S(26), S(3), S(22), S(22));
    private Rectangle PinRect => new(Width - S(50), S(3), S(22), S(22));

    public void LayoutPane()
    {
        if (Pane != null)
        {
            Pane.Bounds = new Rectangle(1, S(28), Math.Max(0, Width - 2), Math.Max(0, Height - S(28) - 1));
        }

        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutPane();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var t = ThemeManager.Current;
        using (var b = new SolidBrush(t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        using (var b = new SolidBrush(t.Accent))
        {
            g.FillRectangle(b, Caption);
        }

        if (Pane != null)
        {
            TextRenderer.DrawText(
                g,
                Pane.Text,
                Font,
                Rectangle.FromLTRB(S(8), 0, PinRect.Left - S(4), Caption.Bottom),
                t.AccentText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        foreach (var (r, glyph, i) in new[] { (PinRect, "E77A", 0), (CloseRect, "E8BB", 1) })
        {
            if (i == 1 && Pane?.AllowClose == false)
            {
                continue;
            }

            if (_hot == i)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.AccentText, 40), r, S(3), CornerShape.Rounded);
            }

            GlyphPainter.Draw(g, glyph, r, t.AccentText, S(i == 1 ? 9 : 11));
        }

        using (var p = new Pen(t.Accent))
        {
            g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hot = PinRect.Contains(e.Location) ? 0 : CloseRect.Contains(e.Location) ? 1 : -1;
        if (hot != _hot)
        {
            _hot = hot;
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
        if (Pane == null || e.Button != MouseButtons.Left)
        {
            return;
        }

        var pane = Pane;
        if (PinRect.Contains(e.Location))
        {
            _panel.ToggleAutoHide(pane);
        }
        else if (CloseRect.Contains(e.Location))
        {
            _panel.ClosePane(pane);
        }
        else
        {
            pane.Focus();
        }
    }
}
