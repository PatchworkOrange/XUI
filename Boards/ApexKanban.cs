using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Boards;

/// <summary>
/// Kanban board: columns (workflow stages) with work-in-progress limits and collapse, optional swimlanes, and cards
/// with assignee avatars, due dates (overdue / due soon), priority, colored tags, checklist and comment counts.
/// Drag cards between columns and lanes with an animated placeholder (several at once with Ctrl-click), drag column
/// headers to reorder, add cards inline, edit them in a dialog, move them from the keyboard, filter as you type,
/// and undo every change. Scroll bars are themed.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(CardMoved)), DefaultProperty(nameof(Columns))]
[Designer(typeof(Design.XKanbanDesigner))]
[Design.SmartTag(nameof(DataSource), nameof(ColumnMember), nameof(TitleMember), nameof(CardParts), nameof(CardFields), nameof(ColumnWidth), nameof(ShowSwimlanes), nameof(EnforceWipLimits), nameof(CardDensity), nameof(ShowDescriptions), nameof(AllowDrag), nameof(AllowAdd), nameof(AllowEdit), nameof(RecordHistory))]
[Docking(DockingBehavior.Ask)]
[Description("Kanban board with columns, WIP limits, swimlanes, rich cards, drag-and-drop and undo.")]
public partial class XKanban : XControl
{
    private int _columnWidth = 280;
    private int _scrollX;
    private int _scrollY;
    private bool _showLanes = true;
    private bool _enforceWip;
    private bool _showDescriptions = true;
    private bool _allowDrag = true;
    private bool _allowAdd = true;
    private bool _allowEdit = true;
    private bool _dirty = true;
    private KanbanCardDensity _density = KanbanCardDensity.Normal;
    private string _filter = "";

    private readonly XScrollBar _vbar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private readonly XScrollBar _hbar = new()
    {
        Orientation = Orientation.Horizontal,
        Visible = false
    };

    private Font? _small;
    private Font? _bold;

    public XKanban()
    {
        Cards = new KanbanCollection<KanbanCard>(this, (c, o) => c.Owner = o);
        Columns = new KanbanCollection<KanbanColumn>(this, (c, o) => c.Owner = o);
        Swimlanes = new KanbanCollection<KanbanSwimlane>(this, (c, o) => c.Owner = o);
        SetStyle(ControlStyles.Selectable, true);
        _vbar.Scroll += (_, _) =>
        {
            _scrollY = _vbar.Value;
            CancelInline();
            Invalidate();
        };
        _hbar.Scroll += (_, _) =>
        {
            _scrollX = _hbar.Value;
            CancelInline();
            Invalidate();
        };
        Controls.Add(_vbar);
        Controls.Add(_hbar);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(900, 520);

    #region Events

    public event EventHandler<KanbanCardEventArgs>? CardClick;

    /// <summary>
    /// Double-click / Enter on a card; cancel to stop the built-in editor.
    /// </summary>
    public event EventHandler<KanbanCardCancelEventArgs>? CardDoubleClick;

    public event EventHandler<KanbanCardMovingEventArgs>? CardMoving;
    public event EventHandler<KanbanCardEventArgs>? CardMoved;
    public event EventHandler<KanbanCardCancelEventArgs>? CardAdding;
    public event EventHandler<KanbanCardEventArgs>? CardAdded;
    public event EventHandler<KanbanCardCancelEventArgs>? CardDeleting;

    /// <summary>
    /// A card's fields were changed through the board (editor, menu, inline add).
    /// </summary>
    public event EventHandler<KanbanCardEventArgs>? CardChanged;

    public event EventHandler<KanbanCardFormattingEventArgs>? CardFormatting;
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// Columns were reordered, collapsed, renamed or their WIP limit changed from the UI.
    /// </summary>
    public event EventHandler? ColumnsChanged;

    #endregion

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public KanbanCollection<KanbanCard> Cards
 { get; }

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public KanbanCollection<KanbanColumn> Columns
 { get; }

    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public KanbanCollection<KanbanSwimlane> Swimlanes
 { get; }

    [Category("Layout"), DefaultValue(280), Description("Width of a column (96-DPI pixels).")]
    public int ColumnWidth
    {
        get => _columnWidth;
        set
        {
            _columnWidth = Math.Clamp(value, 140, 800);
            OnLayoutChanged();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Groups cards into the Swimlanes (when there are any).")]
    public bool ShowSwimlanes
    {
        get => _showLanes;
        set
        {
            _showLanes = value;
            OnLayoutChanged();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Refuses drops that would put a column over its WIP limit.")]
    public bool EnforceWipLimits
    {
        get => _enforceWip;
        set => _enforceWip = value;
    }

    [Category("Appearance"), DefaultValue(KanbanCardDensity.Normal)]
    public KanbanCardDensity CardDensity
    {
        get => _density;
        set
        {
            _density = value;
            OnLayoutChanged();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Shows the first lines of each card's description.")]
    public bool ShowDescriptions
    {
        get => _showDescriptions;
        set
        {
            _showDescriptions = value;
            OnLayoutChanged();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowDrag
    {
        get => _allowDrag;
        set => _allowDrag = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("\"+ Add card\" at the bottom of each column.")]
    public bool AllowAdd
    {
        get => _allowAdd;
        set
        {
            _allowAdd = value;
            OnLayoutChanged();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Card editor, delete, renaming and the context menu.")]
    public bool AllowEdit
    {
        get => _allowEdit;
        set => _allowEdit = value;
    }

    /// <summary>
    /// Shows only cards whose title, description, tags or assignee contain this text.
    /// </summary>
    [Category("Behavior"), DefaultValue("")]
    public string FilterText
    {
        get => _filter;
        set
        {
            _filter = value ?? "";
            OnLayoutChanged();
        }
    }

    #endregion

    #region Data plumbing

    internal void OnCardChanged(KanbanCard c, bool layout)
    {
        if (_restoring)
        {
            return;
        }

        if (_list != null && !_readingData)
        {
            WriteRow(c);
        }

        if (layout)
        {
            OnLayoutChanged();
        }
        else
        {
            Invalidate();
        }
    }

    internal void OnLayoutChanged()
    {
        if (_restoring)
        {
            return;
        }

        _dirty = true;
        Invalidate();
    }

    internal void OnItemsChanged() => OnLayoutChanged();

    internal void OnItemRemoved(object? item)
    {
        if (item is KanbanCard c)
        {
            _selection.Remove(c);
        }
        else if (item == null)
        {
            _selection.RemoveAll(s => !Cards.Contains(s));
        }

        if (_focused != null && !Cards.Contains(_focused))
        {
            _focused = _selection.LastOrDefault();
        }

        OnLayoutChanged();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public KanbanColumn? FindColumn(string key) => Columns.FirstOrDefault(c => c.Key == key);
    public KanbanSwimlane? FindSwimlane(string key) => Swimlanes.FirstOrDefault(s => s.Key == key);

    private bool LanesOn => _showLanes && Swimlanes.Count > 0;

    /// <summary>
    /// Whether a card passes <see cref="FilterText"/>.
    /// </summary>
    public bool Matches(KanbanCard c) =>
        _filter.Length == 0 || c.Title.Contains(
            _filter,
            StringComparison.CurrentCultureIgnoreCase) || c.Description.Contains(_filter, StringComparison.CurrentCultureIgnoreCase)
        || c.Assignee.Contains(
            _filter,
            StringComparison.CurrentCultureIgnoreCase) || c.Tags.Any(t => t.Contains(_filter, StringComparison.CurrentCultureIgnoreCase));

    /// <summary>
    /// The cards of a cell, in board order (the lane is ignored when swimlanes are off).
    /// </summary>
    public IReadOnlyList<KanbanCard> CardsIn(string columnKey, string? swimlaneKey = null) =>
        Cards.Where(c => c.ColumnKey == columnKey && (swimlaneKey == null || !LanesOn || LaneOf(c) == swimlaneKey)).ToList();

    /// <summary>
    /// The lane a card is shown in (unknown lane keys go to the first lane).
    /// </summary>
    private string LaneOf(KanbanCard c) => Swimlanes.Any(s => s.Key == c.SwimlaneKey)
        ? c.SwimlaneKey
        : Swimlanes.Count > 0 ? Swimlanes[0].Key : "";

    #endregion
    #region Layout

    private readonly List<(KanbanColumn Column, int X, int W)> _cols = [];

    private readonly List<Cell> _cells = [];
    private readonly List<(KanbanSwimlane Lane, Rectangle Header)> _laneHeaders = [];
    private readonly Dictionary<KanbanCard, Rectangle> _cardRects = [];
    private readonly Dictionary<KanbanCard, AnimatedValue> _animY = [];
    private Size _content;

    private int HeaderH => S(46);
    private int Gap => S(12);
    private int Pad => S(8);
    private int LaneH => S(36);
    private int CollapsedW => S(46);
    private int BarW => S(12);
    private Rectangle BodyRect => Rectangle.FromLTRB(0, HeaderH, Width - (_vbar.Visible ? BarW : 0), Height - (_hbar.Visible ? BarW : 0));
    private Font SmallFont => _small ??= new Font(Font.FontFamily, Font.Size * 0.88f);
    private Font BoldFont => _bold ??= new Font(Font, FontStyle.Bold);

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _small?.Dispose();
        _small = null;
        _bold?.Dispose();
        _bold = null;
        OnLayoutChanged();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        OnLayoutChanged();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        OnLayoutChanged();
    }

    private void EnsureLayout()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        _cols.Clear();
        _cells.Clear();
        _laneHeaders.Clear();
        _cardRects.Clear();
        int x = Gap;
        foreach (var col in Columns.Where(c => c.Visible))
        {
            int w = col.Collapsed ? CollapsedW : S(_columnWidth);
            _cols.Add((col, x, w));
            x += w + Gap;
        }

        int contentW = x;
        var lanes = LanesOn ? Swimlanes.Cast<KanbanSwimlane?>().ToList() : [null];
        var visible = Cards.Where(Matches).ToList();
        int y = S(4);
        var drag = DragTarget();
        foreach (var lane in lanes)
        {
            if (lane != null)
            {
                _laneHeaders.Add((lane, new Rectangle(Gap, y, Math.Max(S(200), contentW - Gap * 2), LaneH)));
                y += LaneH + S(4);
                if (lane.Collapsed)
                {
                    y += S(4);
                    continue;
                }
            }

            int laneTop = y;
            int laneBottom = y;
            var laneCells = new List<Cell>();
            foreach (var (col, cx, cw) in _cols)
            {
                var cell = new Cell
                {
                    Column = col,
                    Lane = lane
                };
                laneCells.Add(cell);
                int cy = laneTop + Pad;
                if (!col.Collapsed)
                {
                    var cards = visible.Where(c => c.ColumnKey == col.Key && (lane == null || LaneOf(c) == lane.Key)).ToList();
                    cell.Cards.AddRange(cards);
                    int cardW = cw - Pad * 2;
                    int index = 0;
                    foreach (var card in cards)
                    {
                        if (drag is { } d && d.Cell.Column == col && d.Cell.Lane == lane && d.Index == index)
                        {
                            cy += d.Height + Pad;
                        }

                        if (_dragCards.Contains(card) && _dragging)
                        {
                            continue;
                        }

                        int h = CardHeight(card, cardW);
                        _cardRects[card] = new Rectangle(cx + Pad, cy, cardW, h);
                        cy += h + Pad;
                        index++;
                    }

                    if (drag is { } d2 && d2.Cell.Column == col && d2.Cell.Lane == lane && d2.Index >= index)
                    {
                        cy += d2.Height + Pad;
                    }

                    if (_allowAdd)
                    {
                        cell.Add = new Rectangle(cx + Pad, cy, cw - Pad * 2, S(32));
                        cy += S(32) + Pad;
                    }
                }

                laneBottom = Math.Max(laneBottom, cy);
            }

            int bottom = Math.Max(laneBottom, laneTop + S(60));
            if (lane == null)
            {
                bottom = Math.Max(bottom, Height - HeaderH - S(16));
            }

            for (int i = 0; i < laneCells.Count; i++)
            {
                var (_, cx, cw) = _cols[i];
                laneCells[i].Bounds = new Rectangle(cx, laneTop, cw, bottom - laneTop);
            }

            _cells.AddRange(laneCells);
            y = bottom + Gap;
        }

        _content = new Size(contentW, y);

        // animate cards toward their new places (paint-driven, no timers)
        foreach (var (card, r) in _cardRects)
        {
            if (!_animY.TryGetValue(card, out var a))
            {
                _animY[card] = new AnimatedValue(r.Y);
                continue;
            }

            if (Math.Abs(a.Target - r.Y) > 0.5f)
            {
                a.AnimateTo(r.Y, _snapLayout ? 0 : 160);
            }
        }

        foreach (var gone in _animY.Keys.Where(k => !_cardRects.ContainsKey(k)).ToList())
        {
            _animY.Remove(gone);
        }

        _snapLayout = false;

        // scroll bars
        var body = new Size(Width, Height - HeaderH);
        bool needH = _content.Width > body.Width;
        bool needV = _content.Height > body.Height - (needH ? BarW : 0);
        if (needV && !needH)
        {
            needH = _content.Width > body.Width - BarW;
        }

        _hbar.Visible = needH;
        _vbar.Visible = needV;
        int vw = Width - (needV ? BarW : 0);
        int vh = Height - HeaderH - (needH ? BarW : 0);
        if (needV)
        {
            _vbar.SetBounds(Width - BarW, HeaderH, BarW, vh);
            _vbar.Maximum = _content.Height;
            _vbar.LargeChange = Math.Max(1, vh);
            _vbar.SmallChange = S(40);
        }

        if (needH)
        {
            _hbar.SetBounds(0, Height - BarW, vw, BarW);
            _hbar.Maximum = _content.Width;
            _hbar.LargeChange = Math.Max(1, vw);
            _hbar.SmallChange = S(60);
        }

        _scrollY = needV ? Math.Clamp(_scrollY, 0, Math.Max(0, _content.Height - vh)) : 0;
        _scrollX = needH ? Math.Clamp(_scrollX, 0, Math.Max(0, _content.Width - vw)) : 0;
        if (needV)
        {
            _vbar.Value = _scrollY;
        }

        if (needH)
        {
            _hbar.Value = _scrollX;
        }

        PositionInline();
    }

    private bool _snapLayout;

    /// <summary>
    /// Content → client coordinates (body area, below the sticky column headers).
    /// </summary>
    private Rectangle ToClient(Rectangle r) => new(r.X - _scrollX, r.Y - _scrollY + HeaderH, r.Width, r.Height);

    private Point ToContent(Point p) => new(p.X + _scrollX, p.Y - HeaderH + _scrollY);

    /// <summary>
    /// A card's rectangle on screen (animated position), or empty when hidden.
    /// </summary>
    public Rectangle GetCardBounds(KanbanCard card)
    {
        EnsureLayout();
        if (!_cardRects.TryGetValue(card, out var r))
        {
            return Rectangle.Empty;
        }

        if (_animY.TryGetValue(card, out var a))
        {
            r.Y = (int)Math.Round(a.Value);
        }

        return ToClient(r);
    }

    private int LineH(Font f) => f.Height;

    private int TitleLineCap => _density == KanbanCardDensity.Compact ? Math.Min(2, _titleLines) : _titleLines;

    private int CardHeight(KanbanCard c, int width)
    {
        if (MeasureCard != null)
        {
            var me = new KanbanCardMeasureEventArgs(c, width);
            MeasureCard(this, me);
            if (me.Height > 0)
            {
                return me.Height;
            }
        }

        bool compact = _density == KanbanCardDensity.Compact;
        int pad = compact ? S(7) : S(10);
        int inner = width - pad * 2 - (StripeOf(c).IsEmpty ? 0 : S(3));
        int h = pad;
        using var g = CreateGraphics();
        var flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        if (IdText(c).Length > 0)
        {
            h += LineH(SmallFont) + S(2);
        }

        if (Shows(KanbanCardParts.Title))
        {
            int titleH = TextRenderer.MeasureText(g, c.Title.Length > 0 ? c.Title : " ", Font, new Size(inner, int.MaxValue), flags).Height;
            h += Math.Min(titleH, LineH(Font) * TitleLineCap);
        }

        if (_showDescriptions && Shows(KanbanCardParts.Description) && !compact && c.Description.Length > 0)
        {
            h += S(4) + Math.Min(
                TextRenderer.MeasureText(g, c.Description, SmallFont, new Size(inner, int.MaxValue), flags).Height,
                LineH(SmallFont) * _descriptionLines);
        }

        int fieldLines = FieldLines(c).Count();
        if (fieldLines > 0)
        {
            h += S(4) + fieldLines * (LineH(SmallFont) + S(2));
        }

        if (Shows(KanbanCardParts.Tags) && c.Tags.Length > 0)
        {
            h += S(6) + TagRows(g, c, inner).Count * (S(20) + S(4)) - S(4);
        }

        if (HasFooter(c))
        {
            h += S(8) + S(22);
        }

        return h + pad;
    }

    private bool HasFooter(KanbanCard c) =>
        Shows(KanbanCardParts.DueDate) && c.DueDate != null || Shows(KanbanCardParts.Checklist)
            && c.ChecklistTotal > 0 || Shows(KanbanCardParts.Comments) && c.Comments > 0
        || Shows(KanbanCardParts.Assignee) && c.Assignee.Length > 0 || Shows(KanbanCardParts.Priority)
            && c.Priority != KanbanPriority.None || Shows(KanbanCardParts.Age);

    /// <summary>
    /// Tag chips flowed into rows (rectangles relative to the content origin of the card).
    /// </summary>
    private List<List<(string Tag, int W)>> TagRows(Graphics g, KanbanCard c, int inner)
    {
        var rows = new List<List<(string, int)>> { new() };
        int x = 0;
        foreach (var t in c.Tags)
        {
            int w = Math.Min(inner, TextRenderer.MeasureText(g, t, SmallFont, Size.Empty, TextFormatFlags.NoPadding).Width + S(24));
            if (x > 0 && x + w > inner)
            {
                rows.Add([]);
                x = 0;
            }

            rows[^1].Add((t, w));
            x += w + S(4);
        }

        return rows;
    }

    #endregion

    #region Colors

    private Color BoardBack => BackColor.A == 255 && BackColor != SystemColors.Control ? BackColor : Theme.Window;

    private Color ColumnBack => ColorUtil.Blend(BoardBack, Theme.Text, Theme.IsDark ? 0.05f : 0.055f);
    private Color CardBack => Theme.IsDark
        ? ColorUtil.Blend(BoardBack, Theme.Text, 0.11f)
        : ColorUtil.Blend(Theme.Surface, Color.White, 0.6f);
    private Color CardBorder => ColorUtil.Blend(CardBack, Theme.Text, Theme.IsDark ? 0.10f : 0.13f);

    /// <summary>
    /// A stable palette color for a word (tags and people keep their color everywhere).
    /// </summary>
    internal Color HashColor(string s)
    {
        int h = 17;
        foreach (char ch in s.ToUpperInvariant())
        {
            h = unchecked(h * 31 + ch);
        }

        return ChartPalette.Series(Math.Abs(h % ChartPalette.SlotCount), Theme.IsDark);
    }

    private Color StripeOf(KanbanCard c) => c.ColorSlot >= 0 ? ChartPalette.Series(c.ColorSlot, Theme.IsDark) : Color.Empty;

    /// <summary>
    /// "Kelly Keagy" → "KK" (the avatar text).
    /// </summary>
    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0
            ? "?"
            : parts.Length == 1
                ? parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant()
                : $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
    }

    private static Color BestText(Color fill) => ThemeContrast.Ratio(Color.White, fill) >= ThemeContrast.Ratio(Color.Black, fill)
        ? Color.White
        : Color.Black;

    #endregion

    #region Paint

    private static void DrawText(Graphics g, string? text, Font font, Rectangle r, Color color, TextFormatFlags flags) =>
        TextRenderer.DrawText(g, text, font, r, color, flags | TextFormatFlags.PreserveGraphicsClipping | TextFormatFlags.NoPrefix);

    protected override void PaintControl(PaintEventArgs e)
    {
        EnsureLayout();
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(BoardBack))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        var body = BodyRect;

        // body: column backgrounds, lane headers, cards
        var state = g.Save();
        g.SetClip(body);
        foreach (var cell in _cells)
        {
            var r = ToClient(cell.Bounds);
            if (!r.IntersectsWith(body))
            {
                continue;
            }

            bool top = cell.Lane == null || _cells.First(c => c.Column == cell.Column) == cell;
            var bg = Rectangle.FromLTRB(r.Left, cell.Lane == null ? Math.Min(r.Top, HeaderH - S(10)) : r.Top, r.Right, r.Bottom);
            var cb = ColumnBack;
            if (DropCell == cell)
            {
                cb = ColorUtil.Blend(cb, t.Accent, 0.10f);
            }

            if (cell.Column.WipLimit > 0 && CountIn(cell.Column) > cell.Column.WipLimit)
            {
                cb = ColorUtil.Blend(cb, t.Warning, 0.07f);
            }

            Painter.FillShape(g, cb, bg, S(8f), CornerShape);
            if (cell.Column.Collapsed)
            {
                continue;
            }

            if (!cell.Add.IsEmpty)
            {
                PaintAddButton(g, t, cell, ToClient(cell.Add));
            }
        }

        foreach (var (lane, hr) in _laneHeaders)
        {
            PaintLaneHeader(g, t, lane, ToClient(hr));
        }

        foreach (var (card, _) in _cardRects)
        {
            var r = GetCardBounds(card);
            if (r.IntersectsWith(body))
            {
                PaintCard(g, t, card, r, _selection.Contains(card), _hotCard == card, 1f);
            }
        }

        PaintPlaceholder(g, t);
        g.Restore(state);

        // sticky column headers
        state = g.Save();
        g.SetClip(new Rectangle(0, 0, body.Width, HeaderH));
        using (var b = new SolidBrush(BoardBack))
        {
            g.FillRectangle(b, 0, 0, Width, HeaderH);
        }

        foreach (var (col, x, w) in _cols)
        {
            PaintColumnHeader(g, t, col, new Rectangle(x - _scrollX, S(6), w, HeaderH - S(6)));
        }

        g.Restore(state);
        PaintCollapsedColumns(g, t, body);

        PaintDragGhost(g, t);
        if (_inline == null && _cards0 && Columns.Count == 0)
        {
            DrawText(
                g,
                "Add columns to start the board",
                Font,
                body,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        // card movement animation keeps painting until settled
        if (_animY.Values.Any(a => a.IsAnimating))
        {
            FramePacer.EndFrame();
            Invalidate();
        }
    }

    private bool _cards0 => Cards.Count == 0;

    private int CountIn(KanbanColumn col) => Cards.Count(c => c.ColumnKey == col.Key && Matches(c));

    private void PaintColumnHeader(Graphics g, XTheme t, KanbanColumn col, Rectangle r)
    {
        int n = CountIn(col);
        bool over = col.WipLimit > 0 && n > col.WipLimit;
        var back = ColumnBack;
        if (over)
        {
            back = ColorUtil.Blend(back, t.Warning, 0.07f);
        }

        if (_dragColumn == col)
        {
            back = ColorUtil.Blend(back, t.Accent, 0.15f);
        }

        using (var path = TopRound(r, S(8f)))
        {
            using (var b = new SolidBrush(back))
            {
                g.FillPath(b, path);
            }
        }

        if (col.ColorSlot >= 0)
        {
            Painter.FillShape(
                g,
                ChartPalette.Series(col.ColorSlot, t.IsDark),
                new RectangleF(r.Left + S(10), r.Top + S(4), r.Width - S(20), S(3f)),
                S(1.5f),
                CornerShape);
        }

        if (col.Collapsed)
        {
            return;
        }

        var text = Rectangle.FromLTRB(r.Left + S(12), r.Top, r.Right - S(40), r.Bottom);
        string count = col.WipLimit > 0 ? $"{n} / {col.WipLimit}" : n.ToString(CultureInfo.CurrentCulture);
        int cw = TextRenderer.MeasureText(g, count, SmallFont, Size.Empty, TextFormatFlags.NoPadding).Width + S(14);
        int tw = Math.Min(
            TextRenderer.MeasureText(g, col.Title, BoldFont, Size.Empty, TextFormatFlags.NoPadding).Width,
            Math.Max(0, text.Width - cw - S(8)));
        DrawText(
            g,
            col.Title,
            BoldFont,
            new Rectangle(text.Left, text.Top, tw + S(2), text.Height),
            t.Text,
            TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPadding);
        var chip = new Rectangle(text.Left + tw + S(8), r.Top + (r.Height - S(20)) / 2, cw, S(20));
        Painter.FillShape(g, over ? t.Warning : ColorUtil.Blend(back, t.Text, 0.10f), chip, S(10f), CornerShape);
        DrawText(
            g,
            count,
            SmallFont,
            chip,
            over ? BestText(t.Warning) : t.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        // the "⋯" menu button
        var more = new Rectangle(r.Right - S(34), r.Top + (r.Height - S(26)) / 2, S(26), S(26));
        if (_hotHeaderMenu == col)
        {
            Painter.FillShape(g, ColorUtil.Blend(back, t.Text, 0.12f), more, S(4f), CornerShape);
        }

        using var dot = new SolidBrush(t.TextMuted);
        for (int i = -1; i <= 1; i++)
        {
            g.FillEllipse(dot, more.Left + more.Width / 2 + i * S(5) - S(1.5f), more.Top + more.Height / 2 - S(1.5f), S(3f), S(3f));
        }
    }

    private static GraphicsPath TopRound(Rectangle r, float rad)
    {
        var p = new GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddLine(r.Right, r.Bottom, r.Left, r.Bottom);
        p.CloseFigure();
        return p;
    }

    /// <summary>
    /// Collapsed columns: a narrow strip with the title written downwards and the count.
    /// </summary>
    private void PaintCollapsedColumns(Graphics g, XTheme t, Rectangle body)
    {
        foreach (var (col, x, w) in _cols)
        {
            if (!col.Collapsed)
            {
                continue;
            }

            var r = new Rectangle(x - _scrollX, S(6), w, body.Bottom - S(10));
            if (r.Right < 0 || r.Left > body.Right)
            {
                continue;
            }

            var st = g.Save();
            g.SetClip(Rectangle.FromLTRB(Math.Max(0, r.Left), 0, Math.Min(body.Right, r.Right), body.Bottom));
            Painter.Chevron(g, t.TextMuted, new RectangleF(r.Left, r.Top + S(8), r.Width, S(16)), S(8f), ArrowDirection.Right, S(1.4f));
            int n = CountIn(col);
            var chip = new Rectangle(r.Left + (r.Width - S(28)) / 2, r.Top + S(30), S(28), S(20));
            Painter.FillShape(g, ColorUtil.Blend(ColumnBack, t.Text, 0.10f), chip, S(10f), CornerShape);
            DrawText(
                g,
                n.ToString(CultureInfo.CurrentCulture),
                SmallFont,
                chip,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            g.TranslateTransform(r.Left + r.Width / 2f + BoldFont.Height / 2f, r.Top + S(62));
            g.RotateTransform(90);
            // GDI+ text: TextRenderer ignores the rotation
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var tb = new SolidBrush(t.Text))
            {
                using (var sf = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
                {
                    g.DrawString(col.Title, BoldFont, tb, new RectangleF(0, 0, Math.Max(0, r.Height - S(70)), BoldFont.Height + S(2)), sf);
                }
            }

            g.Restore(st);
        }
    }

    private void PaintLaneHeader(Graphics g, XTheme t, KanbanSwimlane lane, Rectangle r)
    {
        var x = Math.Max(r.Left, S(4));
        Painter.Chevron(
            g,
            t.TextMuted,
            new RectangleF(x, r.Top, S(20), r.Height),
            S(8f),
            lane.Collapsed ? ArrowDirection.Right : ArrowDirection.Down,
            S(1.4f));
        int n = Cards.Count(c => LaneOf(c) == lane.Key && Matches(c));
        string text = $"{lane.Title}";
        int tw = TextRenderer.MeasureText(g, text, BoldFont, Size.Empty, TextFormatFlags.NoPadding).Width;
        DrawText(
            g,
            text,
            BoldFont,
            new Rectangle(x + S(24), r.Top, tw + S(4), r.Height),
            t.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        DrawText(
            g,
            n == 1 ? "1 card" : $"{n} cards",
            SmallFont,
            new Rectangle(x + S(32) + tw, r.Top, S(100), r.Height),
            t.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        using var p = new Pen(ColorUtil.Blend(BoardBack, t.Text, 0.12f));
        g.DrawLine(p, x + S(40) + tw + S(70), r.Top + r.Height / 2, r.Right, r.Top + r.Height / 2);
    }

    private void PaintAddButton(Graphics g, XTheme t, Cell cell, Rectangle r)
    {
        bool hot = _hotAdd == cell;
        if (hot)
        {
            Painter.FillShape(g, ColorUtil.Blend(ColumnBack, t.Text, 0.08f), r, S(6f), CornerShape);
        }

        Painter.PlusGlyph(g, hot ? t.Text : t.TextMuted, new RectangleF(r.Left + S(8), r.Top, S(16), r.Height), S(9f), S(1.4f));
        DrawText(
            g,
            "Add card",
            Font,
            Rectangle.FromLTRB(r.Left + S(30), r.Top, r.Right, r.Bottom),
            hot ? t.Text : t.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    /// <summary>
    /// One card: shadow, fill, color stripe, title, description, tag chips and the footer (priority, due, checklist, comments, avatar).
    /// </summary>
    private void PaintCard(Graphics g, XTheme t, KanbanCard c, Rectangle r, bool selected, bool hot, float alpha)
    {
        if (CustomDrawCard != null)
        {
            var pe = new KanbanCardPaintEventArgs(g, c, r, selected);
            CustomDrawCard(this, pe);
            if (pe.Handled)
            {
                return;
            }
        }

        bool compact = _density == KanbanCardDensity.Compact;
        int pad = compact ? S(7) : S(10);
        float rad = S(6f);
        var stripe = StripeOf(c);
        string badge = "";
        var badgeColor = Color.Empty;
        if (CardFormatting != null)
        {
            var fe = new KanbanCardFormattingEventArgs(c, stripe);
            CardFormatting(this, fe);
            stripe = fe.Stripe;
            badge = fe.Badge;
            badgeColor = fe.BadgeColor;
        }

        // soft shadow
        using (var sb = new SolidBrush(Color.FromArgb(t.IsDark ? 60 : 22, 0, 0, 0)))
        {
            using (var sp = Painter.RoundRect(new RectangleF(r.X, r.Y + S(1.5f), r.Width, r.Height), rad))
            {
                g.FillPath(sb, sp);
            }
        }

        Painter.FillShape(g, CardBack, r, rad, CornerShape);
        if (!stripe.IsEmpty)
        {
            var st = g.Save();
            using (var clip = Painter.RoundRect(r, rad))
            {
                g.SetClip(clip, CombineMode.Intersect);
            }

            using (var b = new SolidBrush(stripe))
            {
                g.FillRectangle(b, r.Left, r.Top, S(4), r.Height);
            }

            g.Restore(st);
        }

        Painter.DrawShape(
            g,
            selected ? t.Accent : hot ? ColorUtil.Blend(CardBorder, t.Text, 0.25f) : CardBorder,
            selected ? S(2f) : S(1f),
            RectangleF.Inflate(r, selected ? -S(1f) : -0.5f, selected ? -S(1f) : -0.5f),
            rad,
            CornerShape);

        int left = r.Left + pad + (stripe.IsEmpty ? 0 : S(3));
        int inner = r.Right - pad - left;
        int y = r.Top + pad;
        var wrap = TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
        if (badge.Length > 0)
        {
            int bw = TextRenderer.MeasureText(g, badge, SmallFont, Size.Empty, TextFormatFlags.NoPadding).Width + S(12);
            var br = new Rectangle(r.Right - pad - bw, y, bw, S(18));
            var bc = badgeColor.IsEmpty ? t.Accent : badgeColor;
            Painter.FillShape(g, bc, br, S(9f), CornerShape);
            DrawText(
                g,
                badge,
                SmallFont,
                br,
                BestText(bc),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            inner -= bw + S(6);
        }

        if (IdText(c) is { Length: > 0 } idText)
        {
            DrawText(
                g,
                idText,
                SmallFont,
                new Rectangle(left, y, inner, LineH(SmallFont)),
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            y += LineH(SmallFont) + S(2);
        }

        if (Shows(KanbanCardParts.Title))
        {
            int titleH = Math.Min(
                TextRenderer.MeasureText(
                    g,
                    c.Title.Length > 0 ? c.Title : " ",
                    Font,
                    new Size(inner, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height,
                LineH(Font) * TitleLineCap);
            DrawText(g, c.Title, Font, new Rectangle(left, y, inner, titleH), t.Text, wrap);
            y += titleH;
        }

        inner = r.Right - pad - left;
        if (_showDescriptions && Shows(KanbanCardParts.Description) && !compact && c.Description.Length > 0)
        {
            int dh = Math.Min(
                TextRenderer.MeasureText(
                    g,
                    c.Description,
                    SmallFont,
                    new Size(inner, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height,
                LineH(SmallFont) * _descriptionLines);
            DrawText(g, c.Description, SmallFont, new Rectangle(left, y + S(4), inner, dh), t.TextMuted, wrap);
            y += S(4) + dh;
        }

        var lines = FieldLines(c).ToList();
        if (lines.Count > 0)
        {
            y += S(4);
            int lh = LineH(SmallFont);
            int capW = lines.Max(l => TextRenderer.MeasureText(
                g,
                l.Caption,
                SmallFont,
                Size.Empty,
                TextFormatFlags.NoPadding).Width) + S(8);
            capW = Math.Min(capW, inner / 2);
            foreach (var (caption, glyph, text) in lines)
            {
                int x = left;
                // only a real glyph (an unknown name would print as letters in the icon font)
                if (glyph.Length > 0 && Navigation.GlyphPainter.Resolve(glyph) is { Length: >= 1 and <= 2 } gs)
                {
                    Navigation.GlyphPainter.Draw(g, gs, new Rectangle(x, y, lh, lh), t.TextMuted, lh * 0.8f);
                    x += lh + S(4);
                }

                DrawText(
                    g,
                    caption,
                    SmallFont,
                    new Rectangle(x, y, capW, lh),
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                DrawText(
                    g,
                    text,
                    SmallFont,
                    Rectangle.FromLTRB(x + capW, y, left + inner, y + lh),
                    t.Text,
                    TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                y += lh + S(2);
            }
        }

        if (Shows(KanbanCardParts.Tags) && c.Tags.Length > 0)
        {
            y += S(6);
            foreach (var row in TagRows(g, c, inner))
            {
                int x = left;
                foreach (var (tag, w) in row)
                {
                    var tc = HashColor(tag);
                    var chip = new Rectangle(x, y, w, S(20));
                    Painter.FillShape(g, ColorUtil.Blend(CardBack, tc, t.IsDark ? 0.30f : 0.20f), chip, S(10f), CornerShape);
                    using (var db = new SolidBrush(tc))
                    {
                        g.FillEllipse(db, chip.Left + S(6), chip.Top + (chip.Height - S(6)) / 2f, S(6), S(6));
                    }

                    DrawText(
                        g,
                        tag,
                        SmallFont,
                        Rectangle.FromLTRB(chip.Left + S(16), chip.Top, chip.Right - S(4), chip.Bottom),
                        t.Text,
                        TextFormatFlags.Left
                            | TextFormatFlags.VerticalCenter
                            | TextFormatFlags.SingleLine
                            | TextFormatFlags.EndEllipsis
                            | TextFormatFlags.NoPadding);
                    x += w + S(4);
                }

                y += S(24);
            }

            y -= S(4);
        }

        if (HasFooter(c))
        {
            PaintFooter(g, t, c, new Rectangle(left, y + S(8), inner, S(22)));
        }
    }

    private void PaintFooter(Graphics g, XTheme t, KanbanCard c, Rectangle r)
    {
        int x = r.Left;
        var icon = Navigation.GlyphPainter.GetFont(SmallFont.Height * 0.85f);
        var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        if (Shows(KanbanCardParts.Priority) && c.Priority != KanbanPriority.None)
        {
            // signal bars: 1-4 filled by priority
            int level = (int)c.Priority;
            var pc = c.Priority switch
            {
                KanbanPriority.Critical => t.Danger,
                KanbanPriority.High => t.Warning,
                _ => t.TextMuted
            };
            for (int i = 0; i < 4; i++)
            {
                int bh = S(4) + i * S(3);
                var br = new RectangleF(x + i * S(4), r.Top + r.Height / 2f + S(7) - bh, S(3), bh);
                using var b = new SolidBrush(i < level ? pc : ColorUtil.Blend(CardBack, t.Text, 0.15f));
                g.FillRectangle(b, br);
            }

            x += S(22);
        }

        if (Shows(KanbanCardParts.DueDate) && c.DueDate is DateTime due)
        {
            string s = due.ToString(due.Year == DateTime.Today.Year ? "d MMM" : "d MMM yy", CultureInfo.CurrentCulture);
            int w = TextRenderer.MeasureText(g, s, SmallFont, Size.Empty, TextFormatFlags.NoPadding).Width + S(26);
            bool finished = FindColumn(c.ColumnKey)?.MarksComplete == true;
            bool overdue = c.IsOverdue && !finished;
            bool soon = !overdue && !finished && !c.IsComplete && (due - DateTime.Today).TotalDays <= 2;
            var fill = overdue ? t.Danger : soon ? t.Warning : Color.Empty;
            var chip = new Rectangle(x, r.Top, w, r.Height);
            if (!fill.IsEmpty)
            {
                Painter.FillShape(g, fill, chip, S(4f), CornerShape);
            }

            var fore = fill.IsEmpty ? t.TextMuted : BestText(fill);
            DrawText(g, "", icon, new Rectangle(chip.Left + S(5), chip.Top, S(16), chip.Height), fore, flags);
            DrawText(g, s, SmallFont, Rectangle.FromLTRB(chip.Left + S(21), chip.Top, chip.Right, chip.Bottom), fore, flags);
            x += w + S(8);
        }

        if (Shows(KanbanCardParts.Checklist) && c.ChecklistTotal > 0)
        {
            string s = $"{Math.Min(c.ChecklistDone, c.ChecklistTotal)}/{c.ChecklistTotal}";
            var fore = c.IsComplete ? t.Success : t.TextMuted;
            int w = TextRenderer.MeasureText(g, s, SmallFont, Size.Empty, TextFormatFlags.NoPadding).Width + S(20);
            DrawText(g, "", icon, new Rectangle(x, r.Top, S(16), r.Height), fore, flags);
            DrawText(g, s, SmallFont, new Rectangle(x + S(18), r.Top, w, r.Height), fore, flags);
            x += w + S(8);
        }

        if (Shows(KanbanCardParts.Comments) && c.Comments > 0)
        {
            string s = c.Comments.ToString(CultureInfo.CurrentCulture);
            DrawText(g, "", icon, new Rectangle(x, r.Top, S(16), r.Height), t.TextMuted, flags);
            DrawText(g, s, SmallFont, new Rectangle(x + S(18), r.Top, S(40), r.Height), t.TextMuted, flags);
            x += S(18) + TextRenderer.MeasureText(g, s, SmallFont, Size.Empty, TextFormatFlags.NoPadding).Width + S(8);
        }

        if (Shows(KanbanCardParts.Age))
        {
            Navigation.GlyphPainter.Draw(g, "Recent", new Rectangle(x, r.Top, S(16), r.Height), t.TextMuted, SmallFont.Height * 0.85f);
            DrawText(g, AgeText(c), SmallFont, new Rectangle(x + S(18), r.Top, S(48), r.Height), t.TextMuted, flags);
        }

        if (Shows(KanbanCardParts.Assignee) && c.Assignee.Length > 0)
        {
            int d = r.Height;
            var ar = new Rectangle(r.Right - d, r.Top, d, d);
            var ac = HashColor(c.Assignee);
            using (var b = new SolidBrush(ac))
            {
                g.FillEllipse(b, ar);
            }

            using var f = new Font(SmallFont.FontFamily, SmallFont.Size * 0.85f, FontStyle.Bold);
            DrawText(
                g,
                Initials(c.Assignee),
                f,
                ar,
                BestText(ac),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _small?.Dispose();
            _bold?.Dispose();
            _tip?.Dispose();
            CancelInline();
        }

        base.Dispose(disposing);
    }
}
