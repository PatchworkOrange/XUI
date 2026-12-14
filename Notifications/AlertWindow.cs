using System.ComponentModel;
using System.Diagnostics;
using XUI.Drawing;
using XUI.Native;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Notifications;

/// <summary>
/// One toast: a borderless, non-activating, top-most window painted by hand.
/// </summary>
internal sealed class AlertWindow : Form
{
    private readonly XAlertManager _m;
    public readonly XAlert Alert;
    private readonly AnimatedValue _show = new(0) { Easing = Easing.EaseOutCubic };
    private readonly AnimatedValue _x = new();
    private readonly AnimatedValue _y = new();
    private double _elapsed;
    private long _last;
    private bool _hover;
    private bool _closing;
    private AlertCloseReason _reason;
    private Rectangle _closeBtn;
    private readonly List<(Rectangle Bounds, AlertButton Button)> _buttons = [];
    private int _hotButton = -1;
    private bool _hotClose;
    private Font? _bold;
    private Font? _small;

    /// <summary>
    /// Corner shape of the toast surface and its buttons.
    /// </summary>
    [System.ComponentModel.Category("Appearance"), System.ComponentModel.DefaultValue(CornerShape.Rounded)]
    [System.ComponentModel.Description("Corner shape of the toast surface and its buttons.")]
    public CornerShape CornerShape { get; set; } = CornerShape.Rounded;

    public AlertWindow(XAlertManager m, XAlert alert)
    {
        _m = m;
        Alert = alert;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        DoubleBuffered = true;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw,
            true);
        Font = m.Font;
        Location = new Point(-32000, -32000);
        _ = Handle;
        Size = new Size(XAlertManager.Scale(m.AlertWidth, DeviceDpi), 10);
        Height = Measure();
        Alert.Changed += AlertChanged;
        Opacity = m.Animation is AlertAnimation.Fade or AlertAnimation.SlideAndFade ? 0 : 1;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOPMOST;
            cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int round = 2; // DWMWCP_ROUND
        NativeMethods.SetDwmInt(Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, round);
        var b = ThemeManager.Current.MenuBorder;
        NativeMethods.SetDwmInt(Handle, NativeMethods.DWMWA_BORDER_COLOR, b.R | b.G << 8 | b.B << 16);
    }

    private int S(int v) => XAlertManager.Scale(v, DeviceDpi);

    private Font Bold => _bold ??= new Font(Font, FontStyle.Bold);
    private Font Small => _small ??= new Font(Font.FontFamily, Font.Size * 0.9f, FontStyle.Regular);

    private int Duration => Alert.Duration ?? _m.Duration;
    private bool CountsDown => Duration > 0 && !(Alert.Progress is double p && p < 1);

    public void ShowNoActivate()
    {
        _last = Stopwatch.GetTimestamp();
        Show();
        _show.AnimateTo(1, _m.Animation == AlertAnimation.None ? 0 : _m.AnimationDuration);
        Apply();
        Invalidate();
    }

    public void MoveTo(int x, int y, bool snap)
    {
        int ms = snap ? 0 : _m.AnimationDuration;
        if (snap)
        {
            _x.Snap(x);
            _y.Snap(y);
        }
        else
        {
            _x.AnimateTo(x, ms);
            _y.AnimateTo(y, ms);
        }

        Apply();
        Invalidate();
    }

    public void BeginClose(AlertCloseReason reason)
    {
        if (_closing)
        {
            return;
        }

        _closing = true;
        _reason = reason;
        _show.AnimateTo(0, _m.Animation == AlertAnimation.None ? 0 : (int)(_m.AnimationDuration * 0.8));
        Invalidate();
        if (!_show.IsAnimating)
        {
            Finish();
        }
    }

    private void Finish()
    {
        if (IsDisposed)
        {
            return;
        }

        Alert.Changed -= AlertChanged;
        Hide();
        _m.WindowGone(this, _reason);
        BeginInvoke(Dispose);
    }

    /// <summary>
    /// Position and opacity from the show / slide animations.
    /// </summary>
    private void Apply()
    {
        if (IsDisposed)
        {
            return;
        }

        float s = _show.Value;
        var slide = _m.Animation is AlertAnimation.Slide or AlertAnimation.SlideAndFade ? _m.SlideVector(Width, DeviceDpi) : Point.Empty;
        var loc = new Point((int)Math.Round(_x.Value + slide.X * (1 - s)), (int)Math.Round(_y.Value + slide.Y * (1 - s)));
        if (Location != loc)
        {
            Location = loc;
        }

        if (_m.Animation is AlertAnimation.Fade or AlertAnimation.SlideAndFade)
        {
            double o = Math.Clamp(s, 0, 1) * 0.98 + 0.02;
            if (Math.Abs(Opacity - o) > 0.004)
            {
                Opacity = o;
            }
        }
    }

    /// <summary>
    /// Moves the countdown on (by real time, or by <paramref name="ms"/>) and closes on time-out.
    /// </summary>
    public void Advance(int ms = -1)
    {
        if (IsDisposed)
        {
            return;
        }

        long now = Stopwatch.GetTimestamp();
        double dt = ms >= 0 ? ms : Stopwatch.GetElapsedTime(_last, now).TotalMilliseconds;
        _last = now;
        if (_closing)
        {
            if (!_show.IsAnimating)
            {
                Finish();
            }

            return;
        }

        if (!(_hover && _m.PauseOnHover) && CountsDown)
        {
            _elapsed += dt;
        }

        if (CountsDown && _elapsed >= Duration)
        {
            _m.Close(Alert, AlertCloseReason.Timeout);
        }
    }

    /// <summary>
    /// Fraction of the time left (1 → 0).
    /// </summary>
    internal double Remaining => Duration <= 0 ? 1 : Math.Clamp(1 - _elapsed / Duration, 0, 1);

    private void AlertChanged(object? s, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => AlertChanged(s, e));
            return;
        }

        int h = Measure();
        if (h != Height)
        {
            Height = h;
            _m.Relayout(false);
        }

        Invalidate();
    }

    #region Measure and paint

    private int TextLeft => S(4) + S(14) + S(32) + S(12);

    private int TextRight => Width - S(14) - (Alert.ShowCloseButton ? S(26) : 0);

    private int Measure()
    {
        int w = TextRight - TextLeft;
        int y = S(14);
        y += TextRenderer.MeasureText(
            Alert.Caption.Length > 0 ? Alert.Caption : " ",
            Bold,
            new Size(w, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        if (Alert.Source.Length > 0)
        {
            y += Small.Height + S(2);
        }

        if (Alert.Text.Length > 0)
        {
            int lineH = Font.Height;
            int h = TextRenderer.MeasureText(
                Alert.Text,
                Font,
                new Size(w, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            y += S(4) + Math.Min(h, lineH * Math.Max(1, _m.MaxTextLines));
        }

        if (Alert.Progress != null)
        {
            y += S(12) + S(6) + Small.Height;
        }

        y = Math.Max(y, S(14) + S(32));
        if (Alert.Buttons.Count > 0)
        {
            y += S(12) + S(30);
        }

        return y + S(14) + (_m.ShowCountdown ? S(3) : 0);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.HighQuality();
        var t = ThemeManager.Current;
        var back = t.MenuBack;
        var accent = Alert.Color(t);
        using (var b = new SolidBrush(back))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        // severity stripe
        using (var sb = new SolidBrush(accent))
        {
            g.FillRectangle(sb, 0, 0, S(4), Height);
        }

        // icon
        var icon = new Rectangle(S(4) + S(14), S(14), S(32), S(32));
        if (Alert.Image != null)
        {
            Painter.DrawImage(g, Alert.Image, icon, true);
        }
        else
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(accent, t.IsDark ? 56 : 36), icon, S(8), CornerShape);
            GlyphPainter.Draw(g, Alert.IconGlyph, icon, accent, S(18));
        }

        int x = TextLeft;
        int w = TextRight - TextLeft;
        int y = S(14);
        var flags = TextFormatFlags.WordBreak
            | TextFormatFlags.NoPrefix
            | TextFormatFlags.Left
            | TextFormatFlags.Top
            | TextFormatFlags.EndEllipsis;
        int ch = TextRenderer.MeasureText(
            Alert.Caption.Length > 0 ? Alert.Caption : " ",
            Bold,
            new Size(w, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        TextRenderer.DrawText(g, Alert.Caption, Bold, new Rectangle(x, y, w, ch), t.Text, flags);
        y += ch;
        if (Alert.Source.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                Alert.Source,
                Small,
                new Rectangle(x, y + S(1), w, Small.Height),
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            y += Small.Height + S(2);
        }

        if (Alert.Text.Length > 0)
        {
            int h = Math.Min(
                TextRenderer.MeasureText(
                    Alert.Text,
                    Font,
                    new Size(w, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height,
                Font.Height * Math.Max(1, _m.MaxTextLines));
            TextRenderer.DrawText(
                g,
                Alert.Text,
                Font,
                new Rectangle(x, y + S(4), w, h),
                ColorUtil.Blend(t.Text, back, 0.18f),
                flags | TextFormatFlags.TextBoxControl);
            y += S(4) + h;
        }

        if (Alert.Progress is double p)
        {
            y += S(12);
            var track = new Rectangle(x, y, w, S(6));
            Painter.FillShape(g, ColorUtil.Blend(back, t.Text, 0.12f), track, S(3), CornerShape);
            if (p > 0)
            {
                Painter.FillShape(
                    g,
                    accent,
                    new Rectangle(track.Left, track.Top, Math.Max(S(6), (int)(track.Width * p)), track.Height),
                    S(3),
                    CornerShape);
            }

            TextRenderer.DrawText(
                g,
                p >= 1 ? "Done" : p.ToString("0%"),
                Small,
                new Rectangle(x, track.Bottom + S(2), w, Small.Height),
                t.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.NoPrefix);
            y = track.Bottom + S(2) + Small.Height;
        }

        // buttons, right-aligned
        _buttons.Clear();
        if (Alert.Buttons.Count > 0)
        {
            int by = Height - S(14) - (_m.ShowCountdown ? S(3) : 0) - S(30);
            int bx = Width - S(14);
            for (int i = Alert.Buttons.Count - 1; i >= 0; i--)
            {
                var btn = Alert.Buttons[i];
                int bw = TextRenderer.MeasureText(btn.Text, Font).Width + S(24);
                var r = new Rectangle(bx - bw, by, bw, S(30));
                bool hot = _hotButton == i;
                var fill = btn.IsPrimary
                    ? (hot ? t.AccentHover : t.Accent)
                    : hot ? ColorUtil.Blend(back, t.Text, 0.14f) : ColorUtil.Blend(back, t.Text, 0.07f);
                Painter.FillShape(g, fill, r, S(5), CornerShape);
                if (!btn.IsPrimary)
                {
                    Painter.DrawShape(g, ColorUtil.Blend(back, t.Text, 0.2f), 1f, r, S(5), CornerShape);
                }

                TextRenderer.DrawText(
                    g,
                    btn.Text,
                    Font,
                    r,
                    btn.IsPrimary ? t.AccentText : t.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                _buttons.Insert(0, (r, btn));
                bx = r.Left - S(8);
            }
        }

        // close button
        _closeBtn = Rectangle.Empty;
        if (Alert.ShowCloseButton)
        {
            _closeBtn = new Rectangle(Width - S(10) - S(24), S(10), S(24), S(24));
            if (_hotClose)
            {
                Painter.FillShape(g, ColorUtil.Blend(back, t.Text, 0.12f), _closeBtn, S(4), CornerShape);
            }

            GlyphPainter.Draw(g, "E711", _closeBtn, _hover ? t.Text : t.TextMuted, S(11));
        }

        // countdown
        if (_m.ShowCountdown && CountsDown && !_closing)
        {
            int cw = (int)(Width * Remaining);
            using var cb = new SolidBrush(ColorUtil.WithAlpha(accent, _hover && _m.PauseOnHover ? 90 : 200));
            g.FillRectangle(cb, 0, Height - S(3), cw, S(3));
        }

        using (var bp = new Pen(t.MenuBorder))
        {
            g.DrawRectangle(bp, 0, 0, Width - 1, Height - 1);
        }

        // drive the animation and the clock
        Advance();
        Apply();
        bool moving = _show.IsAnimating || _x.IsAnimating || _y.IsAnimating;
        if (_closing && !moving)
        {
            Finish();
            return;
        }

        if (moving || (CountsDown && !(_hover && _m.PauseOnHover)))
        {
            FramePacer.EndFrame();
            if (moving)
            {
                Invalidate();
            }
            else
            {
                Invalidate(new Rectangle(0, Height - S(3), Width, S(3)));
            }
        }
    }

    #endregion

    #region Mouse

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        _hotButton = -1;
        _hotClose = false;
        _last = Stopwatch.GetTimestamp();
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_hover)
        {
            _hover = true;
            Invalidate();
        }

        int hb = _buttons.FindIndex(b => b.Bounds.Contains(e.Location));
        bool hc = _closeBtn.Contains(e.Location);
        if (hb != _hotButton || hc != _hotClose)
        {
            _hotButton = hb;
            _hotClose = hc;
            Invalidate();
        }

        Cursor = hb >= 0 || hc ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _closing)
        {
            return;
        }

        if (_closeBtn.Contains(e.Location))
        {
            _m.Close(Alert, AlertCloseReason.User);
            return;
        }

        int i = _buttons.FindIndex(b => b.Bounds.Contains(e.Location));
        if (i >= 0)
        {
            var b = _buttons[i].Button;
            _m.RaiseButton(Alert, b);
            if (b.ClosesAlert)
            {
                _m.Close(Alert, AlertCloseReason.Button);
            }

            return;
        }

        _m.RaiseClick(Alert);
        if (_m.CloseOnClick)
        {
            _m.Close(Alert, AlertCloseReason.Click);
        }
    }

    internal void ClickButton(int index)
    {
        var b = Alert.Buttons[index];
        _m.RaiseButton(Alert, b);
        if (b.ClosesAlert)
        {
            _m.Close(Alert, AlertCloseReason.Button);
        }
    }

    internal void SetHover(bool on)
    {
        _hover = on;
        Invalidate();
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Alert.Changed -= AlertChanged;
            _bold?.Dispose();
            _small?.Dispose();
        }

        base.Dispose(disposing);
    }
}
