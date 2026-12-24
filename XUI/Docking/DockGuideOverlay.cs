using System.Xml.Linq;
using XUI.Theming;
using static XUI.Native.NativeMethods;

namespace XUI.Docking;

/// <summary>
/// Click-through, non-activating overlay that draws the dock guides.
/// </summary>
internal sealed class DockGuideOverlay : Form
{
    private List<(XDockPanel.GuideKind Kind, Rectangle Rect)> _guides = [];
    private XDockPanel.GuideKind _hot;

    public DockGuideOverlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        TopMost = true;
        DoubleBuffered = true;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOPMOST;
            return cp;
        }
    }

    public void ShowNoActivate()
    {
        if (!Visible)
        {
            Show();
        }
    }

    public void BringToFrontNoActivate() => SetWindowPos(
        Handle,
        new IntPtr(-1) /*HWND_TOPMOST*/,
        0,
        0,
        0,
        0,
        SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);

    public void SetGuides(List<(XDockPanel.GuideKind, Rectangle)> guides, XDockPanel.GuideKind hot)
    {
        _guides = guides;
        _hot = hot;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var t = ThemeManager.Current;
        float dpi = DeviceDpi / 96f;
        foreach (var (kind, r) in _guides)
        {
            bool hot = kind == _hot;
            // solid shapes only: TransparencyKey windows can't blend edges
            using (var b = new SolidBrush(hot ? t.Accent : t.Surface))
            {
                g.FillRectangle(b, r);
            }

            using (var p = new Pen(t.Accent, 2 * dpi))
            {
                g.DrawRectangle(p, r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
            }

            var fore = hot ? t.AccentText : t.Accent;
            var inner = Rectangle.Inflate(r, -(int)(8 * dpi), -(int)(8 * dpi));
            using var fb = new SolidBrush(fore);
            switch (kind)
            {
                case XDockPanel.GuideKind.Center:
                    g.FillRectangle(fb, inner.X, inner.Y, inner.Width, (int)(4 * dpi));
                    using (var p = new Pen(fore, 1.5f * dpi))
                    {
                        g.DrawRectangle(p, inner);
                    }

                    break;
                case XDockPanel.GuideKind.EdgeLeft or XDockPanel.GuideKind.SplitLeft:
                    g.FillRectangle(fb, inner.X, inner.Y, inner.Width / 2, inner.Height);
                    break;
                case XDockPanel.GuideKind.EdgeRight or XDockPanel.GuideKind.SplitRight:
                    g.FillRectangle(fb, inner.X + inner.Width / 2, inner.Y, inner.Width - inner.Width / 2, inner.Height);
                    break;
                case XDockPanel.GuideKind.EdgeTop or XDockPanel.GuideKind.SplitTop:
                    g.FillRectangle(fb, inner.X, inner.Y, inner.Width, inner.Height / 2);
                    break;
                default:
                    g.FillRectangle(fb, inner.X, inner.Y + inner.Height / 2, inner.Width, inner.Height - inner.Height / 2);
                    break;
            }
        }
    }
}
