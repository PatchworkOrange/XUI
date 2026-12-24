using System.ComponentModel;
using System.Globalization;
using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Boards;

/// <summary>
/// The move history of an <see cref="XKanban"/>: with a card selected, a bar of how long it spent in each column
/// and its moves; otherwise every move, newest first, grouped by day. Click an entry to select its card.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Kanban), nameof(FollowSelection), nameof(ShowUser))]
[DefaultProperty(nameof(Kanban))]
[Description("Timeline of an XKanban's card moves, with time spent per column.")]
public class XKanbanTimeline : XControl
{
    private readonly XScrollBar _bar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private XKanban? _kanban;
    private bool _follow = true;
    private bool _user = true;
    private int _scroll;
    private int _contentH;
    private int _hot = -1;
    private readonly List<(Rectangle Bounds, KanbanMove? Move, string? Header)> _rows = [];
    private Font? _bold;
    private Font? _small;

    public XKanbanTimeline()
    {
        SetStyle(ControlStyles.Selectable, false);
        AnimationDuration = 0;
        _bar.Scroll += (_, _) =>
        {
            _scroll = _bar.Value;
            Invalidate();
        };
        Controls.Add(_bar);
    }

    protected override Size DefaultSize => new(320, 420);

    [Category("Data"), DefaultValue(null), Description("The board whose moves are shown.")]
    public XKanban? Kanban
    {
        get => _kanban;
        set
        {
            if (_kanban == value)
            {
                return;
            }

            if (_kanban != null)
            {
                _kanban.HistoryChanged -= OnChanged;
                _kanban.SelectionChanged -= OnChanged;
            }

            _kanban = value;
            if (_kanban != null)
            {
                _kanban.HistoryChanged += OnChanged;
                _kanban.SelectionChanged += OnChanged;
            }

            _scroll = 0;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("With a card selected on the board, show only that card (with its time per column).")]
    public bool FollowSelection
    {
        get => _follow;
        set
        {
            _follow = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Write who made each move.")]
    public bool ShowUser
    {
        get => _user;
        set
        {
            _user = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The card shown (the board's focused card when following the selection).
    /// </summary>
    [Browsable(false)]
    public KanbanCard? Card => _follow ? _kanban?.FocusedCard : null;

    /// <summary>
    /// The moves listed, newest first.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<KanbanMove> Moves => _kanban == null
        ? []
        : [.. (Card is { } c ? _kanban.GetHistory(c) : _kanban.History).Reverse()];

    private void OnChanged(object? sender, EventArgs e)
    {
        _scroll = 0;
        Invalidate();
    }

    private Font Bold => _bold ??= new Font(Font, FontStyle.Bold);
    private Font Small => _small ??= new Font(Font.FontFamily, Font.Size * 0.9f);

    protected override void OnFontChanged(EventArgs e)
    {
        _bold?.Dispose();
        _bold = null;
        _small?.Dispose();
        _small = null;
        base.OnFontChanged(e);
    }

    private string ColumnTitle(string key) => _kanban?.FindColumn(key)?.Title ?? key;

    private Color ColumnColor(string key, XTheme t)
    {
        if (_kanban == null)
        {
            return t.Accent;
        }

        var col = _kanban.FindColumn(key);
        int i = col == null ? 0 : _kanban.Columns.IndexOf(col);
        int slot = col?.ColorSlot >= 0 ? col.ColorSlot : Math.Max(0, i) % ChartPalette.SlotCount;
        return ChartPalette.Series(slot, t.IsDark);
    }

    /// <summary>
    /// "2d 4h", "3h 10m", "12m".
    /// </summary>
    public static string FormatDuration(TimeSpan t) =>
        t.TotalDays >= 1
            ? $"{(int)t.TotalDays}d {t.Hours}h"
            : t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes}m" : $"{Math.Max(0, (int)t.TotalMinutes)}m";

    private string Ago(DateTime when)
    {
        var d = (_kanban?.Clock() ?? DateTime.Now) - when;
        return d.TotalMinutes < 1
            ? "just now"
            : d.TotalHours < 1
                ? $"{(int)d.TotalMinutes} min ago"
                : d.TotalDays < 1
                    ? $"{(int)d.TotalHours} h ago"
                    : d.TotalDays < 7 ? $"{(int)d.TotalDays} d ago" : when.ToString("d MMM", CultureInfo.CurrentCulture);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var back = t.Surface;
        using (var b = new SolidBrush(back))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        _rows.Clear();
        int pad = S(12);
        int w = Width - (_bar.Visible ? S(12) : 0) - 2 * pad;
        int y = pad - _scroll;
        var flags = TextFormatFlags.Left
            | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis
            | TextFormatFlags.NoPrefix
            | TextFormatFlags.NoPadding;
        if (_kanban == null)
        {
            TextRenderer.DrawText(
                g,
                "Set Kanban to a board to see its moves",
                Font,
                ClientRectangle,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }

        var card = Card;
        if (card != null)
        {
            TextRenderer.DrawText(g, card.Title, Bold, new Rectangle(pad, y, w, Bold.Height), t.Text, flags);
            y += Bold.Height + S(4);
            string sub = $"{ColumnTitle(card.ColumnKey)} for {FormatDuration(_kanban.GetTimeInCurrentColumn(card))}" + (_kanban.GetLeadTime(card) is TimeSpan lt
                ? $" · done in {FormatDuration(lt)}"
                : "");
            TextRenderer.DrawText(g, sub, Small, new Rectangle(pad, y, w, Small.Height), t.TextMuted, flags);
            y += Small.Height + S(10);
            // time per column: one stacked bar (thin segments with a surface gap), then a legend with the durations
            var spans = _kanban.GetTimeInColumns(card);
            double total = Math.Max(1, spans.Sum(s => s.Time.TotalMinutes));
            float x = pad;
            float barH = S(12);
            foreach (var (col, time) in spans)
            {
                float sw = (float)(w * time.TotalMinutes / total);
                if (sw >= 1)
                {
                    Painter.FillShape(g, ColumnColor(col, t), new RectangleF(x, y, Math.Max(2, sw - S(2)), barH), S(3), CornerShape);
                }

                x += sw;
            }

            y += (int)barH + S(8);
            foreach (var (col, time) in spans)
            {
                using (var b = new SolidBrush(ColumnColor(col, t)))
                {
                    g.FillEllipse(b, pad, y + (Small.Height - S(8)) / 2, S(8), S(8));
                }

                TextRenderer.DrawText(g, ColumnTitle(col), Small, new Rectangle(pad + S(14), y, w / 2, Small.Height), t.Text, flags);
                TextRenderer.DrawText(
                    g,
                    FormatDuration(time),
                    Small,
                    new Rectangle(pad, y, w, Small.Height),
                    t.TextMuted,
                    flags & ~TextFormatFlags.Left | TextFormatFlags.Right);
                y += Small.Height + S(4);
            }

            y += S(8);
            using (var p = new Pen(ColorUtil.Blend(back, t.Text, 0.12f)))
            {
                g.DrawLine(p, pad, y, pad + w, y);
            }

            y += S(8);
        }

        var moves = Moves;
        if (moves.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                card != null ? "Not moved yet" : "No moves yet: drag a card to another column",
                Small,
                new Rectangle(pad, y, w, Small.Height * 2),
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.WordBreak);
            y += Small.Height * 2;
        }

        DateTime? day = null;
        int rowH = Font.Height + Small.Height + S(12);
        foreach (var m in moves)
        {
            if (card == null && m.Time.Date != day)
            {
                day = m.Time.Date;
                var hr = new Rectangle(pad, y + S(4), w, Small.Height + S(4));
                string label = day == DateTime.Today
                    ? "Today"
                    : day == DateTime.Today.AddDays(-1) ? "Yesterday" : day.Value.ToString("dddd d MMMM", CultureInfo.CurrentCulture);
                TextRenderer.DrawText(g, label.ToUpper(CultureInfo.CurrentCulture), Small, hr, t.TextMuted, flags);
                _rows.Add((hr, null, label));
                y = hr.Bottom + S(4);
            }

            var r = new Rectangle(pad - S(4), y, w + S(8), rowH);
            int index = _rows.Count;
            _rows.Add((r, m, null));
            if (r.Bottom >= 0 && r.Top <= Height)
            {
                if (index == _hot)
                {
                    Painter.FillShape(g, t.SurfaceHover, r, S(6), CornerShape);
                }

                var c = ColumnColor(m.ToColumn, t);
                // timeline rail with a dot in the destination column's color
                using (var rail = new Pen(ColorUtil.Blend(back, t.Text, 0.15f), S(2)))
                {
                    g.DrawLine(rail, r.Left + S(10), r.Top, r.Left + S(10), r.Bottom);
                }

                using (var b = new SolidBrush(c))
                {
                    g.FillEllipse(b, r.Left + S(5), r.Top + S(8), S(10), S(10));
                }

                int tx = r.Left + S(24);
                int tw = r.Right - tx - S(6);
                string what = m.ChangedColumn
                    ? $"{ColumnTitle(m.FromColumn)} → {ColumnTitle(m.ToColumn)}"
                    : $"lane {m.FromSwimlane} → {m.ToSwimlane}";
                string line1 = card == null ? m.Card.Title : what;
                TextRenderer.DrawText(
                    g,
                    line1,
                    card == null ? Bold : Font,
                    new Rectangle(tx, r.Top + S(4), tw, Font.Height),
                    t.Text,
                    flags);
                string line2 = (card == null ? what + " · " : "") + (_user && m.User.Length > 0 ? m.User + " · " : "") + Ago(m.Time);
                TextRenderer.DrawText(g, line2, Small, new Rectangle(tx, r.Top + S(6) + Font.Height, tw, Small.Height), t.TextMuted, flags);
            }

            y += rowH;
        }

        int content = y + _scroll + pad;
        if (content != _contentH)
        {
            _contentH = content;
            UpdateBar();
        }
    }

    private void UpdateBar()
    {
        bool need = _contentH > Height;
        if (_bar.Visible != need)
        {
            _bar.Visible = need;
            Invalidate();
        }

        if (need)
        {
            _bar.SetBounds(Width - S(12), 0, S(12), Height);
            _bar.Maximum = _contentH;
            _bar.LargeChange = Math.Max(1, Height);
            _bar.SmallChange = S(40);
        }

        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, _contentH - Height));
        if (need)
        {
            _bar.Value = _scroll;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateBar();
        Invalidate();
    }

    private int RowAt(Point p) => _rows.FindIndex(r => r.Move != null && r.Bounds.Contains(p));

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = RowAt(e.Location);
        if (h != _hot)
        {
            _hot = h;
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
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
        if (RowAt(e.Location) is >= 0 and var i && _rows[i].Move is { } m && _kanban != null && _kanban.Cards.Contains(m.Card))
        {
            _kanban.SelectCard(m.Card);
            _kanban.EnsureVisible(m.Card);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_bar.Visible)
        {
            return;
        }

        _scroll = Math.Clamp(_scroll - Math.Sign(e.Delta) * S(48), 0, Math.Max(0, _contentH - Height));
        _bar.Value = _scroll;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Kanban = null;
            _bold?.Dispose();
            _small?.Dispose();
        }

        base.Dispose(disposing);
    }
}
