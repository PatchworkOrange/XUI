using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Navigation;

namespace XUI.Notifications;

/// <summary>
/// A bell button with the store's unread count; it rings when new notifications arrive and opens a notification
/// center in a drop-down.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Store), nameof(MarkReadOnOpen), nameof(DropDownSize))]
[DefaultEvent(nameof(Click)), DefaultProperty(nameof(Store))]
[Description("Bell button with an unread badge that opens the notification center.")]
public class XNotificationBell : XControl
{
    private XNotificationStore? _store;
    private int _lastUnread;
    private readonly AnimatedValue _ring;
    private Size _dropSize = new(380, 480);
    private ToolStripDropDown? _drop;

    public XNotificationBell()
    {
        _ring = CreateAnimation(0);
        _ring.Easing = Easing.Linear;
        SetStyle(ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
    }

    protected override Size DefaultSize => new(40, 40);

    [Category("Data"), DefaultValue(null)]
    public XNotificationStore? Store
    {
        get => _store;
        set
        {
            if (_store == value)
            {
                return;
            }

            if (_store != null)
            {
                _store.Changed -= StoreChanged;
            }

            _store = value;
            if (_store != null)
            {
                _store.Changed += StoreChanged;
            }

            _lastUnread = _store?.UnreadCount ?? 0;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Opening the drop-down marks everything read.")]
    public bool MarkReadOnOpen { get; set; }

    [Category("Layout"), Description("Drop-down size (logical pixels).")]
    public Size DropDownSize
    {
        get => _dropSize;
        set => _dropSize = value;
    }

    private bool ShouldSerializeDropDownSize() => _dropSize != new Size(380, 480);
    private void ResetDropDownSize() => _dropSize = new Size(380, 480);

    /// <summary>
    /// The center shown in the drop-down (created on first open).
    /// </summary>
    [Browsable(false)]
    public XNotificationCenter? DropDownCenter { get; private set; }

    private void StoreChanged(object? s, EventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => StoreChanged(s, e));
            return;
        }

        int u = _store?.UnreadCount ?? 0;
        if (u > _lastUnread)
        {
            _ring.Snap(0);
            _ring.AnimateTo(1, 900);
        }

        _lastUnread = u;
        Invalidate();
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var bb = new SolidBrush(Parent?.BackColor ?? t.Surface))
        {
            g.FillRectangle(bb, ClientRectangle);
        }

        var rc = Rectangle.Inflate(ClientRectangle, -S(2), -S(2));
        if (IsPressed)
        {
            Painter.FillShape(g, t.SurfacePressed, rc, S(6), CornerShape);
        }
        else if (IsHovered || _drop is { Visible: true })
        {
            Painter.FillShape(g, t.SurfaceHover, rc, S(6), CornerShape);
        }

        // the bell swings for a moment when something new arrives
        float a = _ring.Value;
        float angle = a <= 0 || a >= 1 ? 0 : (float)(Math.Sin(a * Math.PI * 6) * 18 * (1 - a));
        var state = g.Save();
        g.TranslateTransform(Width / 2f, Height / 2f - S(2));
        g.RotateTransform(angle);
        using (var gb = new SolidBrush(t.Text))
        {
            using (var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
            {
                g.DrawString(
                    GlyphPainter.Resolve("EA8F"),
                    GlyphPainter.GetFont(S(18)),
                    gb,
                    new RectangleF(-Width / 2f, -Height / 2f + S(4), Width, Height),
                    sf);
            }
        }

        g.Restore(state);
        int unread = _store?.UnreadCount ?? 0;
        if (unread > 0)
        {
            string u = unread > 99 ? "99+" : unread.ToString();
            using var f = new Font(Font.FontFamily, Math.Max(6.5f, Font.Size * 0.72f), FontStyle.Bold);
            int h = S(16);
            int w = Math.Max(h, TextRenderer.MeasureText(u, f, Size.Empty, TextFormatFlags.NoPadding).Width + S(8));
            var pill = new Rectangle(Width / 2 + S(1), S(4), w, h);
            Painter.FillShape(g, t.Danger, pill, h / 2, CornerShape);
            TextRenderer.DrawText(
                g,
                u,
                f,
                pill,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        ToggleDropDown();
    }

    /// <summary>
    /// Opens (or closes) the notification center under the bell.
    /// </summary>
    public void ToggleDropDown()
    {
        if (_drop is { Visible: true })
        {
            _drop.Close();
            return;
        }

        if (DropDownCenter == null)
        {
            DropDownCenter = new XNotificationCenter
            {
                Store = _store,
                Font = Font,
                Size = new Size(S(_dropSize.Width), S(_dropSize.Height))
            };
            _drop = new ToolStripDropDown
            {
                AutoSize = false,
                Padding = Padding.Empty,
                DropShadowEnabled = true,
                Size = DropDownCenter.Size
            };
            _drop.Items.Add(new ToolStripControlHost(DropDownCenter)
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = false,
                Size = DropDownCenter.Size
            });
            _drop.Closed += (_, _) => Invalidate();
        }

        DropDownCenter.Store = _store;
        if (MarkReadOnOpen)
        {
            _store?.MarkAllRead();
        }

        var screen = Screen.FromControl(this).WorkingArea;
        // under the bell, starting at its left edge; flipped to end at its right edge if that would leave the screen
        var p = PointToScreen(new Point(0, Height + S(4)));
        if (p.X + _drop!.Width > screen.Right)
        {
            p.X = PointToScreen(new Point(Width - _drop.Width, 0)).X;
        }

        if (p.X < screen.Left)
        {
            p.X = screen.Left;
        }

        _drop.Show(p);
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_store != null)
            {
                _store.Changed -= StoreChanged;
            }

            _drop?.Dispose();
        }

        base.Dispose(disposing);
    }
}
