using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Notifications;

/// <summary>
/// The notification history from an <see cref="XNotificationStore"/>: grouped by Today / Yesterday / Earlier,
/// unread ones marked, click to open (and mark read), hover to dismiss, "Mark all read" and "Clear all".
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Store), nameof(Title), nameof(ShowHeader), nameof(GroupByDay), nameof(MaxTextLines))]
[DefaultEvent(nameof(ItemClick)), DefaultProperty(nameof(Store))]
[Description("Notification history list grouped by day, with read state, dismiss and clear.")]
public partial class XNotificationCenter : XControl
{
    private XNotificationStore? _store;
    private string _title = "Notifications";
    private bool _header = true;
    private bool _group = true;
    private int _maxLines = 3;

    private readonly XScrollBar _bar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private int _scroll;
    private readonly List<Entry> _entries = [];
    private int _contentH;
    private int _hot = -1;
    private int _hotLink = -1;
    private bool _hotDismiss;
    private Rectangle _markRead;
    private Rectangle _clearAll;
    private Font? _bold;
    private Font? _small;
    private Font? _titleFont;

    public XNotificationCenter()
    {
        _bar.Scroll += (_, _) =>
        {
            _scroll = _bar.Value;
            Invalidate();
        };
        Controls.Add(_bar);
    }

    protected override Size DefaultSize => new(360, 440);

    [Category("Action")]
    public event EventHandler<AlertEventArgs>? ItemClick;

    [Category("Action")]
    public event EventHandler<AlertEventArgs>? ItemDismissed;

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

            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue("Notifications"), Localizable(true)]
    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowHeader
    {
        get => _header;
        set
        {
            _header = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool GroupByDay
    {
        get => _group;
        set
        {
            _group = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(3)]
    public int MaxTextLines
    {
        get => _maxLines;
        set
        {
            _maxLines = Math.Max(1, value);
            Relayout();
        }
    }

    private void StoreChanged(object? s, EventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(Relayout);
        }
        else
        {
            Relayout();
        }
    }

    private Font Bold => _bold != null && _bold.Size == Font.Size ? _bold : (_bold = new Font(Font, FontStyle.Bold));
    private Font Small => _small != null && Math.Abs(_small.Size - Font.Size * 0.88f) < 0.01f
        ? _small
        : (_small = new Font(Font.FontFamily, Font.Size * 0.88f));
    private Font TitleFont => _titleFont != null && Math.Abs(_titleFont.Size - Font.Size * 1.25f) < 0.01f
        ? _titleFont
        : (_titleFont = new Font(Font.FontFamily, Font.Size * 1.25f, FontStyle.Bold));

    private int HeaderH => _header ? S(52) : 0;
    private int BarW => S(12);
    private Rectangle ListRect => Rectangle.FromLTRB(0, HeaderH, Width - (_bar.Visible ? BarW : 0), Height);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Relayout();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        _bold = _small = _titleFont = null;
        base.OnFontChanged(e);
        Relayout();
    }

    private int TextLeft => S(16) + S(32) + S(12);

    private void Relayout()
    {
        _entries.Clear();
        int y = 0;
        int w = Width - BarW - TextLeft - S(40);
        var now = DateTime.Now;
        string? last = null;
        foreach (var a in _store?.Items ?? [])
        {
            if (_group)
            {
                string g = a.Time.Date == now.Date ? "Today" : a.Time.Date == now.Date.AddDays(-1) ? "Yesterday" : "Earlier";
                if (g != last)
                {
                    _entries.Add(new Entry(null, g, y, S(30)));
                    y += S(30);
                    last = g;
                }
            }

            int h = S(12) + Bold.Height;
            if (a.Text.Length > 0)
            {
                h += S(2) + Math.Min(
                    TextRenderer.MeasureText(
                        a.Text,
                        Font,
                        new Size(Math.Max(S(40), w), int.MaxValue),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height,
                    Font.Height * _maxLines);
            }

            h += S(4) + Small.Height + S(12);
            h = Math.Max(h, S(64));
            _entries.Add(new Entry(a, null, y, h));
            y += h;
        }

        _contentH = y;
        int view = Height - HeaderH;
        _bar.Visible = _contentH > view;
        if (_bar.Visible)
        {
            _bar.SetBounds(Width - BarW, HeaderH, BarW, Math.Max(0, view));
            _bar.Maximum = _contentH;
            _bar.LargeChange = Math.Max(1, view);
            _bar.SmallChange = S(40);
        }

        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, _contentH - view));
        if (_bar.Visible)
        {
            _bar.Value = _scroll;
        }

        Invalidate();
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.Surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        _markRead = _clearAll = Rectangle.Empty;
        if (_header)
        {
            int unread = _store?.UnreadCount ?? 0;
            TextRenderer.DrawText(
                g,
                _title,
                TitleFont,
                new Rectangle(S(16), 0, Width, HeaderH),
                t.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            int x = S(16) + TextRenderer.MeasureText(g, _title, TitleFont, Size.Empty, TextFormatFlags.NoPadding).Width + S(10);
            if (unread > 0)
            {
                string u = unread.ToString();
                int pw = Math.Max(S(20), TextRenderer.MeasureText(u, Small).Width + S(8));
                var pill = new Rectangle(x, (HeaderH - S(20)) / 2, pw, S(20));
                Painter.FillShape(g, t.Accent, pill, S(10), CornerShape);
                TextRenderer.DrawText(g, u, Small, pill, t.AccentText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            int rx = Width - S(14);
            Rectangle Link(string text, int idx, bool enabled)
            {
                int lw = TextRenderer.MeasureText(g, text, Small, Size.Empty, TextFormatFlags.NoPadding).Width;
                var r = new Rectangle(rx - lw, (HeaderH - Small.Height) / 2, lw, Small.Height);
                TextRenderer.DrawText(
                    g,
                    text,
                    Small,
                    r,
                    !enabled ? t.TextDisabled : _hotLink == idx ? t.AccentHover : t.Accent,
                    TextFormatFlags.NoPadding);
                rx = r.Left - S(14);
                return enabled ? Rectangle.Inflate(r, S(4), S(6)) : Rectangle.Empty;
            }

            bool any = (_store?.Items.Count ?? 0) > 0;
            _clearAll = Link("Clear all", 1, any);
            _markRead = Link("Mark all read", 0, unread > 0);
            using var p = new Pen(ColorUtil.Blend(t.Surface, t.Text, 0.12f));
            g.DrawLine(p, 0, HeaderH - 1, Width, HeaderH - 1);
        }

        var list = ListRect;
        g.SetClip(list);
        if (_entries.Count == 0)
        {
            var box = new Rectangle(list.Left, list.Top + list.Height / 2 - S(50), list.Width, S(40));
            GlyphPainter.Draw(g, "E8FB", box, t.TextMuted, S(28));
            TextRenderer.DrawText(
                g,
                "You're all caught up",
                Font,
                new Rectangle(list.Left, box.Bottom + S(6), list.Width, Font.Height + S(4)),
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
        }

        var now = DateTime.Now;
        for (int i = 0; i < _entries.Count; i++)
        {
            var en = _entries[i];
            int y = list.Top + en.Top - _scroll;
            if (y + en.Height < list.Top || y > list.Bottom)
            {
                continue;
            }

            var r = new Rectangle(0, y, list.Width, en.Height);
            if (en.Group != null)
            {
                TextRenderer.DrawText(
                    g,
                    en.Group,
                    Small,
                    Rectangle.FromLTRB(S(16), r.Top + S(6), r.Right, r.Bottom),
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                continue;
            }

            var a = en.Alert!;
            var card = Rectangle.Inflate(r, -S(8), -S(3));
            if (i == _hot)
            {
                Painter.FillShape(g, t.SurfaceHover, card, S(6), CornerShape);
            }

            var accent = a.Color(t);
            var icon = new Rectangle(S(16), r.Top + S(12), S(32), S(32));
            if (a.Image != null)
            {
                Painter.DrawImage(g, a.Image, icon, true);
            }
            else
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(accent, t.IsDark ? 56 : 36), icon, S(8), CornerShape);
                GlyphPainter.Draw(g, a.IconGlyph, icon, accent, S(16));
            }

            if (!a.IsRead)
            {
                using (var db = new SolidBrush(t.Accent))
                {
                    g.FillEllipse(db, S(6), icon.Top + icon.Height / 2 - S(3), S(6), S(6));
                }
            }

            int x = TextLeft;
            int w = card.Right - x - S(34);
            int ty = r.Top + S(12);
            TextRenderer.DrawText(
                g,
                a.Caption,
                a.IsRead ? Font : Bold,
                new Rectangle(x, ty, w, Bold.Height),
                a.IsRead ? ColorUtil.Blend(t.Text, t.Surface, 0.15f) : t.Text,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            ty += Bold.Height;
            if (a.Text.Length > 0)
            {
                int h = Math.Min(
                    TextRenderer.MeasureText(
                        a.Text,
                        Font,
                        new Size(Math.Max(S(40), Width - BarW - TextLeft - S(40)), int.MaxValue),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height,
                    Font.Height * _maxLines);
                TextRenderer.DrawText(
                    g,
                    a.Text,
                    Font,
                    new Rectangle(x, ty + S(2), w, h),
                    t.TextMuted,
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl);
                ty += S(2) + h;
            }

            string meta = XAlert.TimeAgo(a.Time, now) + (a.Source.Length > 0 ? " · " + a.Source : "");
            TextRenderer.DrawText(
                g,
                meta,
                Small,
                new Rectangle(x, ty + S(4), w, Small.Height),
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            if (a.Progress is double p && p < 1)
            {
                var track = new Rectangle(x, ty + S(4) + Small.Height + S(4), w, S(4));
                Painter.FillShape(g, ColorUtil.Blend(t.Surface, t.Text, 0.12f), track, S(2), CornerShape);
                Painter.FillShape(
                    g,
                    accent,
                    new Rectangle(track.Left, track.Top, Math.Max(S(4), (int)(track.Width * p)), track.Height),
                    S(2),
                    CornerShape);
            }

            if (i == _hot)
            {
                var dr = DismissRect(r);
                if (_hotDismiss)
                {
                    Painter.FillShape(g, ColorUtil.Blend(t.SurfaceHover, t.Text, 0.12f), dr, S(4), CornerShape);
                }

                GlyphPainter.Draw(g, "E711", dr, t.Text, S(10));
            }
        }

        g.ResetClip();
    }

    private Rectangle DismissRect(Rectangle row) => new(row.Right - S(14) - S(24), row.Top + S(10), S(24), S(24));

    private int HitIndex(Point p)
    {
        if (!ListRect.Contains(p))
        {
            return -1;
        }

        int y = p.Y - HeaderH + _scroll;
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].Alert != null && y >= _entries[i].Top && y < _entries[i].Top + _entries[i].Height)
            {
                return i;
            }
        }

        return -1;
    }

    private Rectangle RowRect(int i) => new(0, HeaderH + _entries[i].Top - _scroll, ListRect.Width, _entries[i].Height);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hot = HitIndex(e.Location);
        bool dismiss = hot >= 0 && DismissRect(RowRect(hot)).Contains(e.Location);
        int link = _markRead.Contains(e.Location) ? 0 : _clearAll.Contains(e.Location) ? 1 : -1;
        if (hot != _hot || dismiss != _hotDismiss || link != _hotLink)
        {
            _hot = hot;
            _hotDismiss = dismiss;
            _hotLink = link;
            Invalidate();
        }

        Cursor = hot >= 0 || link >= 0 ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        _hotLink = -1;
        _hotDismiss = false;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _store == null)
        {
            return;
        }

        if (_markRead.Contains(e.Location))
        {
            _store.MarkAllRead();
            return;
        }

        if (_clearAll.Contains(e.Location))
        {
            _store.Clear();
            return;
        }

        int i = HitIndex(e.Location);
        if (i < 0)
        {
            return;
        }

        var a = _entries[i].Alert!;
        if (DismissRect(RowRect(i)).Contains(e.Location))
        {
            Dismiss(a);
            return;
        }

        Open(a);
    }

    /// <summary>
    /// What clicking an item does: marks it read and raises ItemClick.
    /// </summary>
    public void Open(XAlert a)
    {
        a.IsRead = true;
        ItemClick?.Invoke(this, new AlertEventArgs(a));
    }

    /// <summary>
    /// Removes an item from the store (its toast, if any, closes too).
    /// </summary>
    public void Dismiss(XAlert a)
    {
        a.Close();
        _store?.Remove(a);
        _hot = -1;
        ItemDismissed?.Invoke(this, new AlertEventArgs(a));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_bar.Visible)
        {
            return;
        }

        _scroll = Math.Clamp(_scroll - Math.Sign(e.Delta) * S(60), 0, Math.Max(0, _contentH - (Height - HeaderH)));
        _bar.Value = _scroll;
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

            _bold?.Dispose();
            _small?.Dispose();
            _titleFont?.Dispose();
        }

        base.Dispose(disposing);
    }
}
