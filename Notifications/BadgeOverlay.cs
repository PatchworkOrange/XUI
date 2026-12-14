using System.Drawing.Drawing2D;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Notifications;

/// <summary>
/// The pill drawn over a control's corner: a sibling control shaped by a region, kept above its target.
/// </summary>
internal sealed class BadgeOverlay : Control
{
    private readonly XBadge _owner;
    private readonly Control _target;
    private readonly AnimatedValue _pop = new(1) { Easing = Easing.EaseOutBack };

    public string Raw { get; private set; } = "";
    public string Shown { get; private set; } = "";

    public Color OwnColor;
    private Font? _font;

    public BadgeOverlay(XBadge owner, Control target)
    {
        _owner = owner;
        _target = target;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        SetStyle(ControlStyles.Selectable, false);
        DoubleBuffered = true;
        Visible = false;
        target.LocationChanged += (_, _) => Reposition();
        target.SizeChanged += (_, _) => Reposition();
        target.VisibleChanged += (_, _) => Reposition();
        target.ParentChanged += (_, _) => Reposition();
        ThemeManager.ThemeChanged += OnTheme;
    }

    private void OnTheme(object? s, EventArgs e) => Invalidate();

    private int S(int v) => (int)Math.Round(v * (_target.IsHandleCreated ? _target.DeviceDpi : 96) / 96f);

    public void SetText(string raw)
    {
        bool changed = raw != Raw;
        Raw = raw;
        Shown = _owner.Display(raw);
        Reposition();
        if (changed && Shown.Length > 0 && Visible)
        {
            _pop.Snap(0.55f);
            _pop.AnimateTo(1, 320);
        }

        Invalidate();
    }

    private readonly List<Control> _hooked = [];

    /// <summary>
    /// The container the badge lives in: the nearest ancestor that doesn't arrange its own children.
    /// </summary>
    private Control? HostFor()
    {
        var p = _target.Parent;
        while (p is FlowLayoutPanel or TableLayoutPanel or ToolStrip or SplitterPanel { Parent: null })
        {
            p = p.Parent;
        }

        return p;
    }

    /// <summary>
    /// Follow every container between the target and the host (a flow panel re-wrapping moves the target without moving it inside its parent).
    /// </summary>
    private void HookChain(Control? host)
    {
        foreach (var c in _hooked)
        {
            c.LocationChanged -= ChainMoved;
            c.SizeChanged -= ChainMoved;
        }

        _hooked.Clear();
        for (var p = _target.Parent; p != null && p != host; p = p.Parent)
        {
            p.LocationChanged += ChainMoved;
            p.SizeChanged += ChainMoved;
            _hooked.Add(p);
        }
    }

    private void ChainMoved(object? s, EventArgs e) => Reposition();

    public void Reposition()
    {
        if (_owner.InDesign)
        {
            return;
        }

        var parent = HostFor();
        bool show = Shown.Length > 0 && _target.Visible && parent != null;
        if (!show)
        {
            Visible = false;
            return;
        }

        if (Parent != parent)
        {
            Parent?.Controls.Remove(this);
            parent!.Controls.Add(this);
            HookChain(parent);
        }

        float size = Math.Max(7f, _target.Font.Size * 0.78f);
        if (_font == null || _font.Size != size || _font.FontFamily.Name != _target.Font.FontFamily.Name)
        {
            _font?.Dispose();
            Font = _font = new Font(_target.Font.FontFamily, size, FontStyle.Bold);
        }

        int h = S(18);
        int w = Shown.Length <= 1
            ? h
            : Math.Max(h, TextRenderer.MeasureText(Shown, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(10));
        var o = new Point(S(_owner.Offset.X), S(_owner.Offset.Y));
        var t = parent!.RectangleToClient(_target.RectangleToScreen(_target.ClientRectangle));
        int x = _owner.Position is BadgePosition.TopLeft or BadgePosition.BottomLeft ? t.Left + o.X : t.Right - w - o.X;
        int y = _owner.Position is BadgePosition.TopRight or BadgePosition.TopLeft ? t.Top + o.Y : t.Bottom - h - o.Y;
        SetBounds(x, y, w, h);
        using (var path = Pill(new Rectangle(0, 0, w, h)))
        {
            Region = new Region(path);
        }

        Visible = true;
        BringToFront();
        Invalidate();
    }

    private static GraphicsPath Pill(Rectangle r)
    {
        var p = new GraphicsPath();
        int d = r.Height;
        p.AddArc(r.Left, r.Top, d, d, 90, 180);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 180);
        p.CloseFigure();
        return p;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.HighQuality();
        var t = ThemeManager.Current;
        var color = !OwnColor.IsEmpty ? OwnColor : !_owner.Color.IsEmpty ? _owner.Color : t.Danger;
        float s = _pop.Value;
        var full = new RectangleF(0, 0, Width, Height);
        var r = new RectangleF(full.Width * (1 - s) / 2, full.Height * (1 - s) / 2, full.Width * s, full.Height * s);
        using (var bg = new SolidBrush(Parent?.BackColor ?? t.Surface))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        using (var path = Pill(Rectangle.Round(r)))
        {
            using (var b = new SolidBrush(color))
            {
                g.FillPath(b, path);
            }
        }

        if (s > 0.8f)
        {
            TextRenderer.DrawText(
                g,
                Shown,
                Font,
                ClientRectangle,
                _owner.TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        if (_pop.IsAnimating)
        {
            FramePacer.EndFrame();
            Invalidate();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemeManager.ThemeChanged -= OnTheme;
            HookChain(null);
            Parent?.Controls.Remove(this);
            _font?.Dispose();
        }

        base.Dispose(disposing);
    }
}
