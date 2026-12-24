using System.ComponentModel;
using System.Globalization;
using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Boards;

public partial class XKanban
{
    #region Selection

    private readonly List<KanbanCard> _selection = [];

    private KanbanCard? _focused;

    [Browsable(false)]
    public IReadOnlyList<KanbanCard> SelectedCards => Cards.Where(_selection.Contains).ToList();

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public KanbanCard? FocusedCard
    {
        get => _focused;
        set => SelectCard(value);
    }

    public void SelectCard(KanbanCard? card, bool toggle = false)
    {
        if (card == null)
        {
            _selection.Clear();
        }
        else if (toggle)
        {
            if (!_selection.Remove(card))
            {
                _selection.Add(card);
            }
        }
        else
        {
            _selection.Clear();
            _selection.Add(card);
        }

        _focused = card;
        if (card != null)
        {
            EnsureVisible(card);
        }

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Scrolls a card into view.
    /// </summary>
    public void EnsureVisible(KanbanCard card)
    {
        EnsureLayout();
        if (!_cardRects.TryGetValue(card, out var r))
        {
            return;
        }

        var body = BodyRect;
        int vh = body.Height;
        int vw = body.Width;
        if (r.Top - S(8) < _scrollY)
        {
            _scrollY = Math.Max(0, r.Top - S(8));
        }
        else if (r.Bottom + S(8) > _scrollY + vh)
        {
            _scrollY = r.Bottom + S(8) - vh;
        }

        if (r.Left - S(8) < _scrollX)
        {
            _scrollX = Math.Max(0, r.Left - S(8));
        }
        else if (r.Right + S(8) > _scrollX + vw)
        {
            _scrollX = r.Right + S(8) - vw;
        }

        _dirty = true;
        Invalidate();
    }

    #endregion

    #region Commands

    /// <summary>
    /// Adds a card at the end of a cell (raising CardAdding / CardAdded); null when cancelled.
    /// </summary>
    public KanbanCard? AddCard(string title, string columnKey, string swimlaneKey = "")
    {
        var card = new KanbanCard(title, columnKey, swimlaneKey) { Created = Clock() };
        var args = new KanbanCardCancelEventArgs(card);
        CardAdding?.Invoke(this, args);
        if (args.Cancel)
        {
            return null;
        }

        using (Undoable("Add card"))
        {
            // after the cell's last card, so it shows at the bottom of that cell
            var last = Cards.LastOrDefault(c => c.ColumnKey == columnKey
                && (!LanesOn || LaneOf(c) == (swimlaneKey.Length > 0 ? swimlaneKey : LaneOf(card))));
            Cards.Insert(last == null ? Cards.Count : Cards.IndexOf(last) + 1, card);
            AddRow(card);
        }

        CardAdded?.Invoke(this, new KanbanCardEventArgs(card));
        return card;
    }

    /// <summary>
    /// Deletes a card (raising CardDeleting); returns false when cancelled.
    /// </summary>
    public bool DeleteCard(KanbanCard card)
    {
        var args = new KanbanCardCancelEventArgs(card);
        CardDeleting?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        using (Undoable("Delete " + card.Title))
        {
            Cards.Remove(card);
            RemoveRow(card);
        }

        return true;
    }

    public void DeleteSelection()
    {
        if (!_allowEdit || _selection.Count == 0)
        {
            return;
        }

        using (Undoable(_selection.Count > 1 ? $"Delete {_selection.Count} cards" : "Delete " + _selection[0].Title))
        {
            foreach (var c in SelectedCards)
            {
                DeleteCard(c);
            }
        }
    }

    /// <summary>
    /// Moves cards (in board order) into a cell at a position among its other cards, raising CardMoving (which can
    /// redirect or cancel each card) and CardMoved. With <see cref="EnforceWipLimits"/> a move that would overfill the
    /// target column is refused. One undo step. Returns how many cards moved.
    /// </summary>
    public int MoveCards(IReadOnlyList<KanbanCard> cards, string columnKey, string? swimlaneKey, int index)
    {
        var moving = Cards.Where(cards.Contains).ToList();
        if (moving.Count == 0)
        {
            return 0;
        }

        var col = FindColumn(columnKey);
        if (col != null && _enforceWip && col.WipLimit > 0)
        {
            int incoming = moving.Count(c => c.ColumnKey != columnKey);
            if (incoming > 0 && Cards.Count(c => c.ColumnKey == columnKey) + incoming > col.WipLimit)
            {
                WipRefused?.Invoke(this, EventArgs.Empty);
                _lastRefusal = col;
                return 0;
            }
        }

        int moved = 0;
        var from = moving.ToDictionary(c => c, c => (c.ColumnKey, c.SwimlaneKey));
        using (Undoable(moving.Count == 1 ? "Move " + moving[0].Title : $"Move {moving.Count} cards"))
        {
            // work on a copy of the order, then swap it in: no per-card notifications, selection untouched
            var order = Cards.ToList();
            var pending = new HashSet<KanbanCard>(moving);
            _restoring = true;
            try
            {
                foreach (var card in moving)
                {
                    pending.Remove(card);
                    var args = new KanbanCardMovingEventArgs(card, columnKey, swimlaneKey ?? card.SwimlaneKey, index + moved);
                    CardMoving?.Invoke(this, args);
                    if (args.Cancel)
                    {
                        continue;
                    }

                    string lane = args.ToSwimlane;
                    string shown = LanesOn ? (Swimlanes.Any(s => s.Key == lane) ? lane : Swimlanes[0].Key) : "";
                    order.Remove(card);
                    var others = order
                        .Where(c => !pending.Contains(c) && c.ColumnKey == args.ToColumn && (!LanesOn || LaneOf(c) == shown))
                        .ToList();
                    int at = args.ToIndex >= 0 && args.ToIndex < others.Count
                        ? order.IndexOf(others[args.ToIndex])
                        : others.Count > 0 ? order.IndexOf(others[^1]) + 1 : order.Count;
                    card.ColumnKey = args.ToColumn;
                    card.SwimlaneKey = lane;
                    order.Insert(Math.Clamp(at, 0, order.Count), card);
                    moved++;
                }

                Cards.ReplaceAll(order);
            }
            finally
            {
                _restoring = false;
            }

            int before = _history.Count;
            foreach (var c in moving)
            {
                Record(c, from[c].ColumnKey, from[c].SwimlaneKey);
                WriteRow(c);
            }

            WriteOrder();
            if (_history.Count != before)
            {
                HistoryChanged?.Invoke(this, EventArgs.Empty);
            }

            OnLayoutChanged();
        }

        foreach (var c in moving)
        {
            CardMoved?.Invoke(this, new KanbanCardEventArgs(c));
        }

        return moved;
    }

    /// <summary>
    /// A move was refused because of a WIP limit (with EnforceWipLimits).
    /// </summary>
    public event EventHandler? WipRefused;

    private KanbanColumn? _lastRefusal;

    /// <summary>
    /// Changes card fields in one undo step (what the editor and the menus use).
    /// </summary>
    public void EditCard(KanbanCard card, Action<KanbanCard> edit, string label = "Edit card")
    {
        using (Undoable(label))
        {
            edit(card);
        }

        CardChanged?.Invoke(this, new KanbanCardEventArgs(card));
    }

    /// <summary>
    /// Opens the built-in card editor; returns true when saved or deleted.
    /// </summary>
    public bool ShowCardEditor(KanbanCard card)
    {
        if (!_allowEdit)
        {
            return false;
        }

        using var f = new KanbanCardEditorForm(this, card);
        var r = f.ShowDialog(FindForm());
        if (r == DialogResult.Abort)
        {
            return DeleteCard(card);
        }

        return r == DialogResult.OK;
    }

    public KanbanColumn AddColumn(string title, string? key = null)
    {
        var col = new KanbanColumn(key ?? Guid.NewGuid().ToString("N")[..8], title);
        using (Undoable("Add column"))
        {
            Columns.Add(col);
        }

        ColumnsChanged?.Invoke(this, EventArgs.Empty);
        return col;
    }

    public void MoveColumn(KanbanColumn col, int index)
    {
        int from = Columns.IndexOf(col);
        if (from < 0)
        {
            return;
        }

        index = Math.Clamp(index, 0, Columns.Count - 1);
        if (from == index)
        {
            return;
        }

        using (Undoable("Move column"))
        {
            Columns.Move(from, index);
        }

        ColumnsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Removes a column and its cards (one undo step).
    /// </summary>
    public void DeleteColumn(KanbanColumn col)
    {
        using (Undoable("Delete column " + col.Title))
        {
            foreach (var c in Cards.Where(c => c.ColumnKey == col.Key).ToList())
            {
                Cards.Remove(c);
            }

            Columns.Remove(col);
        }

        ColumnsChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion
    #region Undo / redo

    private readonly List<Memento> _undo = [];

    private readonly List<Memento> _redo = [];
    private int _groupDepth;
    private Memento? _groupStart;
    private bool _restoring;

    public event EventHandler? UndoStackChanged;

    [Browsable(false)]
    public bool CanUndo => _undo.Count > 0;

    [Browsable(false)]
    public bool CanRedo => _redo.Count > 0;

    [Browsable(false)]
    public string UndoText => _undo.Count > 0 ? _undo[^1].Label : "";

    [Browsable(false)]
    public string RedoText => _redo.Count > 0 ? _redo[^1].Label : "";

    private Memento CaptureState(string label)
    {
        var cards = Cards.Select(c => (c, c.CloneValues())).ToList();
        var cols = Columns.Select(c => (c, c.Title, c.WipLimit, c.Collapsed, c.ColorSlot)).ToList();
        var lanes = Swimlanes.Select(l => (l, l.Collapsed)).ToList();
        string sig = string.Join(
            "|",
            cards.Select(x => $"{x.c.GetHashCode()}:{x.Item2.Title}:{x.Item2.Description}:{x.Item2.ColumnKey}:{x.Item2.SwimlaneKey}:{x.Item2.Assignee}:{x.Item2.DueDate}:{x.Item2.Priority}:{string.Join(",", x.Item2.Tags)}:{x.Item2.ColorSlot}:{x.Item2.ChecklistDone}/{x.Item2.ChecklistTotal}:{x.Item2.Comments}"))
            + "#" + string.Join(
                "|",
                cols.Select(x => $"{x.c.GetHashCode()}:{x.Title}:{x.WipLimit}:{x.Collapsed}:{x.ColorSlot}")) + "#" + string.Join(
                    "|",
                    lanes.Select(x => $"{x.l.GetHashCode()}:{x.Collapsed}"));
        return new Memento(label, cards, cols, lanes, sig) { History = [.. _history] };
    }

    /// <summary>
    /// Groups the changes that follow into one undo step (built-in commands do this themselves).
    /// </summary>
    public void BeginUndoGroup(string label)
    {
        if (!_restoring && _groupDepth++ == 0)
        {
            _groupStart = CaptureState(label);
        }
    }

    public void EndUndoGroup()
    {
        if (_restoring || _groupDepth == 0 || --_groupDepth > 0 || _groupStart == null)
        {
            return;
        }

        var start = _groupStart;
        _groupStart = null;
        if (CaptureState("").Signature == start.Signature)
        {
            return;
        }

        _undo.Add(start);
        _redo.Clear();
        if (_undo.Count > 100)
        {
            _undo.RemoveAt(0);
        }

        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    private UndoScope Undoable(string label)
    {
        BeginUndoGroup(label);
        return new UndoScope(this);
    }

    public void ClearUndo()
    {
        _undo.Clear();
        _redo.Clear();
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool Undo() => Step(_undo, _redo);
    public bool Redo() => Step(_redo, _undo);

    private bool Step(List<Memento> from, List<Memento> to)
    {
        if (from.Count == 0 || _groupDepth > 0)
        {
            return false;
        }

        CancelInline();
        var m = from[^1];
        from.RemoveAt(from.Count - 1);
        to.Add(CaptureState(m.Label));
        _restoring = true;
        try
        {
            Cards.ReplaceAll(m.Cards.Select(x => x.Card));
            foreach (var (card, values) in m.Cards)
            {
                card.CopyValues(values);
            }

            Columns.ReplaceAll(m.Columns.Select(x => x.Col));
            foreach (var (col, title, wip, collapsed, color) in m.Columns)
            {
                col.Title = title;
                col.WipLimit = wip;
                col.Collapsed = collapsed;
                col.ColorSlot = color;
            }

            foreach (var (lane, collapsed) in m.Lanes)
            {
                lane.Collapsed = collapsed;
            }

            _history.Clear();
            _history.AddRange(m.History);
        }
        finally
        {
            _restoring = false;
        }

        SyncAllToData();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
        _selection.RemoveAll(c => !Cards.Contains(c));
        if (_focused != null && !Cards.Contains(_focused))
        {
            _focused = null;
        }

        OnLayoutChanged();
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    #endregion
    #region Hit testing

    private Hit HitTest(Point p)
    {
        EnsureLayout();
        if (p.Y < HeaderH)
        {
            foreach (var (col, x, w) in _cols)
            {
                var r = new Rectangle(x - _scrollX, 0, w, HeaderH);
                if (!r.Contains(p))
                {
                    continue;
                }

                if (col.Collapsed)
                {
                    return new(HitKind.Collapsed, Column: col);
                }

                if (p.X >= r.Right - S(36))
                {
                    return new(HitKind.HeaderMenu, Column: col);
                }

                return new(HitKind.Header, Column: col);
            }

            return new(HitKind.None);
        }

        if (!BodyRect.Contains(p))
        {
            return new(HitKind.None);
        }

        var cp = ToContent(p);
        foreach (var (col, x, w) in _cols)
        {
            if (col.Collapsed && cp.X >= x && cp.X < x + w)
            {
                return new(HitKind.Collapsed, Column: col);
            }
        }

        foreach (var (lane, hr) in _laneHeaders)
        {
            if (hr.Contains(cp))
            {
                return new(HitKind.Lane, Lane: lane);
            }
        }

        foreach (var (card, _) in _cardRects)
        {
            var r = GetCardBounds(card);
            if (r.Contains(p))
            {
                return new(HitKind.Card, Card: card, Cell: CellOf(card), Column: FindColumn(card.ColumnKey));
            }
        }

        foreach (var cell in _cells)
        {
            if (!cell.Add.IsEmpty && cell.Add.Contains(cp))
            {
                return new(HitKind.Add, Cell: cell, Column: cell.Column, Lane: cell.Lane);
            }

            if (cell.Bounds.Contains(cp))
            {
                return new(HitKind.Cell, Cell: cell, Column: cell.Column, Lane: cell.Lane);
            }
        }

        return new(HitKind.None);
    }

    private Cell? CellOf(KanbanCard c) => _cells.FirstOrDefault(x => x.Cards.Contains(c));

    /// <summary>
    /// The cell under a point (any column, even between cards), for drops.
    /// </summary>
    private Cell? CellAt(Point p)
    {
        var cp = ToContent(p);
        foreach (var cell in _cells)
        {
            if (cp.X >= cell.Bounds.Left - Gap / 2
                && cp.X < cell.Bounds.Right + Gap / 2
                && cp.Y >= cell.Bounds.Top - S(40)
                && cp.Y < cell.Bounds.Bottom + Gap)
            {
                return cell;
            }
        }

        // above the first lane / below the last: nearest by column
        foreach (var cell in _cells)
        {
            if (cp.X >= cell.Bounds.Left - Gap / 2 && cp.X < cell.Bounds.Right + Gap / 2)
            {
                return cell;
            }
        }

        return null;
    }

    #endregion

    #region Mouse and drag

    private KanbanCard? _hotCard;

    private KanbanCard? _downCard;
    private Cell? _hotAdd;
    private KanbanColumn? _hotHeaderMenu;
    private KanbanColumn? _dragColumn;
    private KanbanColumn? _downColumn;
    private readonly List<KanbanCard> _dragCards = [];
    private bool _dragging;
    private bool _columnDragging;
    private Point _downPoint;
    private Point _dragPoint;
    private Size _grabOffset;
    private (Cell Cell, int Index, int Height)? _drop;
    private int _columnDropIndex = -1;
    private XToolTip? _tip;
    private object? _tipKey;

    private (Cell Cell, int Index, int Height)? DragTarget() => _dragging ? _drop : null;

    private Cell? DropCell => _dragging ? _drop?.Cell : null;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        CommitInline();
        _tip?.Hide(this);
        _tipKey = null;
        var hit = HitTest(e.Location);
        _downPoint = e.Location;
        if (e.Button == MouseButtons.Right)
        {
            if (hit.Card != null && !_selection.Contains(hit.Card))
            {
                SelectCard(hit.Card);
            }

            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        switch (hit.Kind)
        {
            case HitKind.Card:
                bool ctrl = ModifierKeys.HasFlag(Keys.Control);
                if (ctrl)
                {
                    SelectCard(hit.Card, toggle: true);
                }
                else if (!_selection.Contains(hit.Card!))
                {
                    SelectCard(hit.Card);
                }
                else
                {
                    _focused = hit.Card;
                }

                if (e.Clicks >= 2)
                {
                    var args = new KanbanCardCancelEventArgs(hit.Card!);
                    CardDoubleClick?.Invoke(this, args);
                    if (!args.Cancel)
                    {
                        ShowCardEditor(hit.Card!);
                    }

                    return;
                }

                CardClick?.Invoke(this, new KanbanCardEventArgs(hit.Card!));
                if (_allowDrag)
                {
                    _downCard = hit.Card;
                    _grabOffset = new Size(e.X - GetCardBounds(hit.Card!).X, e.Y - GetCardBounds(hit.Card!).Y);
                }

                break;
            case HitKind.Add:
                BeginInlineAdd(hit.Cell!);
                break;
            case HitKind.HeaderMenu:
                ShowColumnMenu(hit.Column!, new Point(e.X, HeaderH));
                break;
            case HitKind.Header:
                if (e.Clicks >= 2 && _allowEdit)
                {
                    BeginInlineRename(hit.Column!);
                    break;
                }

                if (_allowDrag)
                {
                    _downColumn = hit.Column;
                }

                break;
            case HitKind.Collapsed:
                using (Undoable("Expand column"))
                {
                    hit.Column!.Collapsed = false;
                }

                ColumnsChanged?.Invoke(this, EventArgs.Empty);
                break;
            case HitKind.Lane:
                using (Undoable("Collapse lane"))
                {
                    hit.Lane!.Collapsed = !hit.Lane.Collapsed;
                }

                break;
            default:
                if (!ModifierKeys.HasFlag(Keys.Control))
                {
                    SelectCard(null);
                }

                break;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Button == MouseButtons.Left && (_downCard != null || _downColumn != null))
        {
            if (!_dragging && !_columnDragging)
            {
                var sz = SystemInformation.DragSize;
                if (Math.Abs(e.X - _downPoint.X) < sz.Width && Math.Abs(e.Y - _downPoint.Y) < sz.Height)
                {
                    return;
                }

                if (_downCard != null)
                {
                    _dragCards.Clear();
                    _dragCards.AddRange(_selection.Contains(_downCard) ? SelectedCards : [_downCard]);
                    _dragging = true;
                }
                else
                {
                    _columnDragging = true;
                    _dragColumn = _downColumn;
                }
            }

            _dragPoint = e.Location;
            if (_dragging)
            {
                UpdateDrop(e.Location);
            }
            else
            {
                UpdateColumnDrop(e.Location);
            }

            AutoScrollAt(e.Location);
            Invalidate();
            return;
        }

        var hit = HitTest(e.Location);
        var hotCard = hit.Kind == HitKind.Card ? hit.Card : null;
        var hotAdd = hit.Kind == HitKind.Add ? hit.Cell : null;
        var hotMenu = hit.Kind == HitKind.HeaderMenu ? hit.Column : null;
        if (hotCard != _hotCard || hotAdd != _hotAdd || hotMenu != _hotHeaderMenu)
        {
            _hotCard = hotCard;
            _hotAdd = hotAdd;
            _hotHeaderMenu = hotMenu;
            Invalidate();
        }

        Cursor = hit.Kind is HitKind.Add or HitKind.HeaderMenu or HitKind.Collapsed or HitKind.Lane ? Cursors.Hand : Cursors.Default;
        UpdateTip(hotCard, e.Location);
    }

    private void UpdateDrop(Point p)
    {
        var cell = CellAt(p);
        if (cell == null || cell.Column.Collapsed && false)
        {
            _drop = null;
            return;
        }

        if (!cell.Column.AllowDrop)
        {
            _drop = null;
            return;
        }

        int height = _cardRects.Count > 0 && _dragCards.Count > 0 ? CardHeight(_dragCards[0], S(_columnWidth) - Pad * 2) : S(60);
        int index = 0;
        if (!cell.Column.Collapsed)
        {
            int y = ToContent(p).Y - _grabOffset.Height + height / 2;
            foreach (var c in cell.Cards)
            {
                if (_dragCards.Contains(c) || !_cardRects.TryGetValue(c, out var r))
                {
                    continue;
                }

                if (r.Top + r.Height / 2 < y)
                {
                    index++;
                }
            }
        }
        else
        {
            index = int.MaxValue;
        }

        var next = (cell, index, height);
        if (_drop is not { } d || d.Cell != cell || d.Index != index)
        {
            _drop = next;
            _dirty = true;
        }
    }

    private void UpdateColumnDrop(Point p)
    {
        int cx = p.X + _scrollX;
        int i = 0;
        foreach (var (col, x, w) in _cols)
        {
            if (x + w / 2 < cx)
            {
                i++;
            }
        }

        _columnDropIndex = i;
    }

    private void AutoScrollAt(Point p)
    {
        var body = BodyRect;
        int step = S(14);
        int vh = body.Height;
        int vw = body.Width;
        int y0 = _scrollY;
        int x0 = _scrollX;
        if (p.Y < body.Top + S(24))
        {
            _scrollY = Math.Max(0, _scrollY - step);
        }
        else if (p.Y > body.Bottom - S(24))
        {
            _scrollY = Math.Min(Math.Max(0, _content.Height - vh), _scrollY + step);
        }

        if (p.X < S(30))
        {
            _scrollX = Math.Max(0, _scrollX - step);
        }
        else if (p.X > body.Right - S(30))
        {
            _scrollX = Math.Min(Math.Max(0, _content.Width - vw), _scrollX + step);
        }

        if (y0 != _scrollY || x0 != _scrollX)
        {
            _snapLayout = true;
            _dirty = true;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right)
        {
            ShowContextMenu(e.Location);
            return;
        }

        EndDrag(true);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture && (_dragging || _columnDragging) && MouseButtons == MouseButtons.None)
        {
            EndDrag(true);
        }
    }

    private void EndDrag(bool commit)
    {
        var drop = _drop;
        bool cards = _dragging;
        bool cols = _columnDragging;
        var col = _dragColumn;
        int colIndex = _columnDropIndex;
        _dragging = _columnDragging = false;
        _downCard = null;
        _downColumn = null;
        _dragColumn = null;
        _drop = null;
        _columnDropIndex = -1;
        var moving = _dragCards.ToList();
        _dragCards.Clear();
        _dirty = true;
        Invalidate();
        if (!commit)
        {
            return;
        }

        if (cards && drop is { } d)
        {
            int index = d.Index == int.MaxValue ? int.MaxValue : d.Index;
            if (MoveCards(
                moving,
                d.Cell.Column.Key,
                d.Cell.Lane?.Key,
                index == int.MaxValue ? CardsIn(d.Cell.Column.Key, d.Cell.Lane?.Key).Count : index) == 0
                && _lastRefusal != null)
            {
                (_tip ??= new XToolTip()).ShowAt(
                    $"\"{_lastRefusal.Title}\" is at its limit of {_lastRefusal.WipLimit}.",
                    this,
                    PointToClient(Cursor.Position) + new Size(S(14), S(18)),
                    2500);
                _lastRefusal = null;
            }
        }

        if (cols && col != null && colIndex >= 0)
        {
            int from = Columns.IndexOf(col);
            int to = colIndex > from ? colIndex - 1 : colIndex;
            MoveColumn(col, to);
        }
    }

    private void PaintPlaceholder(Graphics g, XTheme t)
    {
        if (DragTarget() is not { } d || d.Cell.Column.Collapsed)
        {
            return;
        }

        // the gap the layout left open: find its top from the cards before it
        var before = d.Cell.Cards.Where(c => !_dragCards.Contains(c) && _cardRects.ContainsKey(c)).Take(d.Index).ToList();
        int top = before.Count == 0 ? d.Cell.Bounds.Top + Pad : _cardRects[before[^1]].Bottom + Pad;
        var r = ToClient(new Rectangle(d.Cell.Bounds.Left + Pad, top, d.Cell.Bounds.Width - Pad * 2, d.Height));
        Painter.FillShape(g, ColorUtil.Blend(ColumnBack, t.Accent, 0.12f), r, S(6f), CornerShape);
        using var p = new Pen(ColorUtil.WithAlpha(t.Accent, 160), S(1.5f)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        using var path = Painter.RoundRect(RectangleF.Inflate(r, -S(1f), -S(1f)), S(6f));
        g.DrawPath(p, path);
    }

    /// <summary>
    /// The cards being dragged follow the pointer, slightly tilted, with a count when there are several.
    /// </summary>
    private void PaintDragGhost(Graphics g, XTheme t)
    {
        if (_dragging && _dragCards.Count > 0)
        {
            var card = _dragCards[0];
            int w = S(_columnWidth) - Pad * 2;
            var r = new Rectangle(_dragPoint.X - _grabOffset.Width, _dragPoint.Y - _grabOffset.Height, w, CardHeight(card, w));
            var st = g.Save();
            g.TranslateTransform(r.Left + r.Width / 2f, r.Top + r.Height / 2f);
            g.RotateTransform(2.5f);
            g.TranslateTransform(-(r.Left + r.Width / 2f), -(r.Top + r.Height / 2f));
            if (_dragCards.Count > 1)
            {
                Painter.FillShape(g, CardBorder, new Rectangle(r.X + S(6), r.Y + S(6), r.Width, r.Height), S(6f), CornerShape);
            }

            using (var sb = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            {
                using (var sp = Painter.RoundRect(new RectangleF(r.X + S(3), r.Y + S(6), r.Width, r.Height), S(6f)))
                {
                    g.FillPath(sb, sp);
                }
            }

            PaintCard(g, t, card, r, true, false, 1f);
            if (_dragCards.Count > 1)
            {
                var badge = new Rectangle(r.Right - S(14), r.Top - S(10), S(24), S(24));
                using (var b = new SolidBrush(t.Accent))
                {
                    g.FillEllipse(b, badge);
                }

                DrawText(
                    g,
                    _dragCards.Count.ToString(CultureInfo.CurrentCulture),
                    SmallFont,
                    badge,
                    t.AccentText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            g.Restore(st);
        }

        if (_columnDragging && _columnDropIndex >= 0 && _cols.Count > 0)
        {
            int x = _columnDropIndex < _cols.Count ? _cols[_columnDropIndex].X - Gap / 2 : _cols[^1].X + _cols[^1].W + Gap / 2;
            using var b = new SolidBrush(t.Accent);
            g.FillRectangle(b, x - _scrollX - S(1.5f), S(6), S(3f), Height - S(12));
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        CommitInline();
        int step = Math.Sign(e.Delta) * S(48) * Math.Max(1, SystemInformation.MouseWheelScrollLines) / 3;
        if (ModifierKeys.HasFlag(Keys.Shift) || !_vbar.Visible)
        {
            _scrollX = Math.Clamp(_scrollX - step, 0, Math.Max(0, _content.Width - BodyRect.Width));
        }
        else
        {
            _scrollY = Math.Clamp(_scrollY - step, 0, Math.Max(0, _content.Height - BodyRect.Height));
        }

        _snapLayout = true;
        _dirty = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hotCard = null;
        _hotAdd = null;
        _hotHeaderMenu = null;
        _tip?.Hide(this);
        _tipKey = null;
        Invalidate();
    }

    private void UpdateTip(KanbanCard? c, Point p)
    {
        if (Equals(c, _tipKey))
        {
            return;
        }

        _tipKey = c;
        if (c == null)
        {
            _tip?.Hide(this);
            return;
        }

        var lines = new List<string> { c.Title };
        if (c.Description.Length > 0)
        {
            lines.Add(c.Description.Length > 200 ? c.Description[..200] + "…" : c.Description);
        }

        if (c.Assignee.Length > 0)
        {
            lines.Add("Assigned to " + c.Assignee);
        }

        if (c.DueDate is DateTime d)
        {
            lines.Add(c.IsOverdue && FindColumn(c.ColumnKey)?.MarksComplete != true ? $"Overdue since {d:D}" : $"Due {d:D}");
        }

        if (c.Priority != KanbanPriority.None)
        {
            lines.Add($"{c.Priority} priority");
        }

        if (c.ChecklistTotal > 0)
        {
            lines.Add($"Checklist {c.ChecklistDone} of {c.ChecklistTotal}");
        }
        (_tip ??= new XToolTip()).ShowAt(string.Join("\n", lines), this, new Point(p.X + S(14), p.Y + S(18)), 6000);
    }

    #endregion

    #region Inline add / rename

    private TextBox? _inline;

    private Cell? _inlineCell;
    private KanbanColumn? _inlineColumn;

    /// <summary>
    /// Opens the "+ Add card" box of a column's cell (Enter adds and keeps it open; Esc closes).
    /// </summary>
    public void BeginInlineAdd(string columnKey, string? swimlaneKey = null)
    {
        EnsureLayout();
        var cell = _cells.FirstOrDefault(c => c.Column.Key == columnKey
            && (swimlaneKey == null || c.Lane?.Key == swimlaneKey)
            && !c.Add.IsEmpty);
        if (cell != null)
        {
            BeginInlineAdd(cell);
        }
    }

    private void BeginInlineAdd(Cell cell)
    {
        CancelInline();
        _inlineCell = cell;
        _inlineColumn = null;
        _inline = MakeInline("");
        _inline.PlaceholderText = "Enter a title for this card…";
        PositionInline();
        _inline.Focus();
    }

    private void BeginInlineRename(KanbanColumn col)
    {
        CancelInline();
        _inlineColumn = col;
        _inlineCell = null;
        _inline = MakeInline(col.Title);
        PositionInline();
        _inline.Focus();
        _inline.SelectAll();
    }

    private TextBox MakeInline(string text)
    {
        var tb = new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            Font = Font,
            Text = text,
            BackColor = Theme.InputBack,
            ForeColor = Theme.Text
        };
        tb.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                CancelInline();
                Focus();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CommitInline(keepOpen: _inlineCell != null);
            }
        };
        tb.LostFocus += (_, _) => BeginInvoke(() =>
        {
            if (_inline == tb)
            {
                CommitInline();
            }
        });
        Controls.Add(tb);
        return tb;
    }

    private void PositionInline()
    {
        if (_inline == null)
        {
            return;
        }

        if (_inlineCell != null)
        {
            var cell = _cells.FirstOrDefault(c => c.Column == _inlineCell.Column && c.Lane == _inlineCell.Lane);
            if (cell == null || cell.Add.IsEmpty)
            {
                CancelInline();
                return;
            }

            _inlineCell = cell;
            var r = ToClient(cell.Add);
            _inline.SetBounds(r.Left, r.Top + (r.Height - _inline.PreferredHeight) / 2, r.Width, _inline.PreferredHeight);
        }
        else if (_inlineColumn != null)
        {
            var c = _cols.FirstOrDefault(x => x.Column == _inlineColumn);
            if (c.Column == null)
            {
                CancelInline();
                return;
            }

            _inline.SetBounds(
                c.X - _scrollX + S(8),
                S(6) + (HeaderH - S(6) - _inline.PreferredHeight) / 2,
                c.W - S(48),
                _inline.PreferredHeight);
        }
    }

    private void CommitInline(bool keepOpen = false)
    {
        if (_inline == null)
        {
            return;
        }

        var text = _inline.Text.Trim();
        var cell = _inlineCell;
        var col = _inlineColumn;
        if (cell != null && text.Length > 0)
        {
            var card = AddCard(text, cell.Column.Key, cell.Lane?.Key ?? "");
            if (keepOpen && card != null)
            {
                _inline.Text = "";
                EnsureLayout();
                PositionInline();
                if (_inlineCell != null)
                {
                    EnsureVisibleRect(_inlineCell.Add);
                }

                return;
            }
        }
        else if (col != null && text.Length > 0 && text != col.Title)
        {
            using (Undoable("Rename column"))
            {
                col.Title = text;
            }

            ColumnsChanged?.Invoke(this, EventArgs.Empty);
        }

        CancelInline();
    }

    private void EnsureVisibleRect(Rectangle content)
    {
        int vh = BodyRect.Height;
        if (content.Bottom + S(8) > _scrollY + vh)
        {
            _scrollY = content.Bottom + S(8) - vh;
            _dirty = true;
            EnsureLayout();
            PositionInline();
        }
    }

    public void CancelInline()
    {
        var tb = _inline;
        _inline = null;
        _inlineCell = null;
        _inlineColumn = null;
        if (tb != null)
        {
            Controls.Remove(tb);
            tb.Dispose();
        }
    }

    #endregion

    #region Keyboard

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up
            or Keys.Down
            or Keys.Left
            or Keys.Right
            or Keys.Enter
            or Keys.Delete
            or Keys.Escape
            or Keys.Insert
            || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        EnsureLayout();
        var f = _focused;
        if (e.Control)
        {
            switch (e.KeyCode)
            {
                case Keys.Z when e.Shift:
                    Redo();
                    break;
                case Keys.Z:
                    Undo();
                    break;
                case Keys.Y:
                    Redo();
                    break;
                case Keys.A:
                    _selection.Clear();
                    _selection.AddRange(_cardRects.Keys);
                    Invalidate();
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                    break;
                case Keys.Left or Keys.Right when f != null && _allowDrag:
                    MoveFocusedColumn(e.KeyCode == Keys.Left ? -1 : 1);
                    break;
                case Keys.Up or Keys.Down when f != null && _allowDrag:
                    MoveFocusedVertical(e.KeyCode == Keys.Up ? -1 : 1);
                    break;
                default:
                    return;
            }

            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Escape when _dragging || _columnDragging:
                EndDrag(false);
                break;
            case Keys.Escape:
                SelectCard(null);
                break;
            case Keys.Up or Keys.Down or Keys.Left or Keys.Right:
                Navigate(e.KeyCode);
                break;
            case Keys.Enter when f != null:
                var args = new KanbanCardCancelEventArgs(f);
                CardDoubleClick?.Invoke(this, args);
                if (!args.Cancel)
                {
                    ShowCardEditor(f);
                }

                break;
            case Keys.Delete when _allowEdit:
                DeleteSelection();
                break;
            case Keys.Insert or Keys.N when _allowAdd:
                {
                    var cell = f != null ? CellOf(f) : _cells.FirstOrDefault(c => !c.Add.IsEmpty);
                    if (cell != null && !cell.Add.IsEmpty)
                    {
                        BeginInlineAdd(cell);
                    }

                    break;
                }

            default:
                return;
        }

        e.Handled = true;
    }

    /// <summary>
    /// Arrow keys move the focus between cards: up / down in a column, left / right to the neighbouring column.
    /// </summary>
    private void Navigate(Keys key)
    {
        var f = _focused;
        if (f == null || !_cardRects.ContainsKey(f))
        {
            var first = _cells.SelectMany(c => c.Cards).FirstOrDefault(_cardRects.ContainsKey);
            if (first != null)
            {
                SelectCard(first);
            }

            return;
        }

        var cell = CellOf(f)!;
        var list = cell.Cards.Where(_cardRects.ContainsKey).ToList();
        int i = list.IndexOf(f);
        if (key is Keys.Up or Keys.Down)
        {
            int j = i + (key == Keys.Up ? -1 : 1);
            if (j >= 0 && j < list.Count)
            {
                SelectCard(list[j]);
            }

            return;
        }

        int ci = _cols.FindIndex(c => c.Column == cell.Column);
        int dir = key == Keys.Left ? -1 : 1;
        for (int k = ci + dir; k >= 0 && k < _cols.Count; k += dir)
        {
            var other = _cells.FirstOrDefault(c => c.Column == _cols[k].Column && c.Lane == cell.Lane);
            var cards = other?.Cards.Where(_cardRects.ContainsKey).ToList();
            if (cards is { Count: > 0 })
            {
                SelectCard(cards[Math.Min(i, cards.Count - 1)]);
                return;
            }
        }
    }

    private void MoveFocusedColumn(int dir)
    {
        var f = _focused!;
        int ci = _cols.FindIndex(c => c.Column.Key == f.ColumnKey);
        int k = ci + dir;
        while (k >= 0 && k < _cols.Count && !_cols[k].Column.AllowDrop)
        {
            k += dir;
        }

        if (k < 0 || k >= _cols.Count)
        {
            return;
        }

        var cell = CellOf(f);
        int index = cell?.Cards.Where(_cardRects.ContainsKey).ToList().IndexOf(f) ?? 0;
        var sel = _selection.Contains(f) ? SelectedCards : [f];
        MoveCards(sel, _cols[k].Column.Key, cell?.Lane?.Key, Math.Max(0, index));
        EnsureVisible(f);
    }

    private void MoveFocusedVertical(int dir)
    {
        var f = _focused!;
        var cell = CellOf(f);
        if (cell == null)
        {
            return;
        }

        var list = cell.Cards.Where(c => c != f).ToList();
        int i = cell.Cards.IndexOf(f) + dir;
        if (i < 0 || i > list.Count)
        {
            return;
        }

        MoveCards([f], f.ColumnKey, cell.Lane?.Key, i);
        EnsureVisible(f);
    }

    #endregion

    #region Menus

    private void ShowContextMenu(Point p)
    {
        var hit = HitTest(p);
        var menu = new XContextMenuStrip();
        if (hit.Card is { } card)
        {
            var sel = _selection.Contains(card) ? SelectedCards : [card];
            menu.Items.Add(new ToolStripMenuItem("Open…", null, (_, _) => ShowCardEditor(card))
            {
                Enabled = _allowEdit,
                ShortcutKeyDisplayString = "Enter"
            });
            var move = new ToolStripMenuItem("Move to") { Enabled = _allowDrag };
            foreach (var col in Columns.Where(c => c.Visible))
            {
                move.DropDownItems.Add(new ToolStripMenuItem(
                    col.Title,
                    null,
                    (_, _) => MoveCards(sel, col.Key, null, CardsIn(col.Key, LanesOn ? LaneOf(card) : null).Count))
                {
                    Checked = card.ColumnKey == col.Key,
                    Enabled = col.AllowDrop
                });
            }

            menu.Items.Add(move);
            if (LanesOn)
            {
                var lanes = new ToolStripMenuItem("Swimlane") { Enabled = _allowDrag };
                foreach (var lane in Swimlanes)
                {
                    lanes.DropDownItems.Add(new ToolStripMenuItem(
                        lane.Title,
                        null,
                        (_, _) => MoveCards(sel, card.ColumnKey, lane.Key, int.MaxValue / 2))
                    { Checked = LaneOf(card) == lane.Key });
                }

                menu.Items.Add(lanes);
            }

            var prio = new ToolStripMenuItem("Priority") { Enabled = _allowEdit };
            foreach (var pr in Enum.GetValues<KanbanPriority>())
            {
                prio.DropDownItems.Add(new ToolStripMenuItem(pr.ToString(), null, (_, _) =>
                {
                    using (Undoable("Priority"))
                    {
                        foreach (var s in sel)
                        {
                            s.Priority = pr;
                        }
                    }
                })
                {
                    Checked = card.Priority == pr
                });
            }

            menu.Items.Add(prio);
            var color = new ToolStripMenuItem("Color") { Enabled = _allowEdit };
            for (int i = -1; i < ChartPalette.SlotCount; i++)
            {
                int slot = i;
                Bitmap? sw = null;
                if (slot >= 0)
                {
                    sw = new Bitmap(S(12), S(12));
                    using var g = Graphics.FromImage(sw);
                    using var b = new SolidBrush(ChartPalette.Series(slot, Theme.IsDark));
                    g.FillRectangle(b, 0, 0, sw.Width, sw.Height);
                }

                color.DropDownItems.Add(new ToolStripMenuItem(slot < 0 ? "None" : $"Color {slot + 1}", sw, (_, _) =>
                {
                    using (Undoable("Color"))
                    {
                        foreach (var s in sel)
                        {
                            s.ColorSlot = slot;
                        }
                    }
                })
                {
                    Checked = card.ColorSlot == slot
                });
            }

            menu.Items.Add(color);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(sel.Count > 1 ? $"Delete {sel.Count} cards" : "Delete", null, (_, _) => DeleteSelection())
            {
                Enabled = _allowEdit,
                ShortcutKeyDisplayString = "Del"
            });
        }
        else if (hit.Column is { } col && hit.Kind is HitKind.Header or HitKind.HeaderMenu or HitKind.Collapsed)
        {
            ShowColumnMenu(col, p);
            menu.Dispose();
            return;
        }
        else
        {
            menu.Items.Add(new ToolStripMenuItem("Add column", null, (_, _) =>
            {
                var c = AddColumn("New column");
                BeginInlineRename(c);
            })
            {
                Enabled = _allowEdit
            });
            if (hit.Cell is { } cell && !cell.Add.IsEmpty)
            {
                menu.Items.Add(new ToolStripMenuItem("Add card", null, (_, _) => BeginInlineAdd(cell))
                {
                    Enabled = _allowAdd,
                    ShortcutKeyDisplayString = "Ins"
                });
            }
        }

        AddUndoItems(menu);
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, p);
    }

    private void AddUndoItems(ContextMenuStrip menu)
    {
        if (!CanUndo && !CanRedo)
        {
            return;
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(CanUndo ? $"Undo {UndoText}" : "Undo", null, (_, _) => Undo())
        {
            Enabled = CanUndo,
            ShortcutKeyDisplayString = "Ctrl+Z"
        });
        menu.Items.Add(new ToolStripMenuItem(CanRedo ? $"Redo {RedoText}" : "Redo", null, (_, _) => Redo())
        {
            Enabled = CanRedo,
            ShortcutKeyDisplayString = "Ctrl+Y"
        });
    }

    private void ShowColumnMenu(KanbanColumn col, Point p)
    {
        var menu = new XContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Add card", null, (_, _) =>
        {
            if (col.Collapsed)
            {
                col.Collapsed = false;
            }

            BeginInlineAdd(col.Key);
        })
        {
            Enabled = _allowAdd
        });
        menu.Items.Add(new ToolStripMenuItem("Rename", null, (_, _) => BeginInlineRename(col)) { Enabled = _allowEdit && !col.Collapsed });
        var wip = new ToolStripMenuItem("WIP limit") { Enabled = _allowEdit };
        foreach (int n in new[] { 0, 1, 2, 3, 4, 5, 6, 8, 10, 15 })
        {
            wip.DropDownItems.Add(new ToolStripMenuItem(n == 0 ? "None" : n.ToString(CultureInfo.CurrentCulture), null, (_, _) =>
            {
                using (Undoable("WIP limit"))
                {
                    col.WipLimit = n;
                }

                ColumnsChanged?.Invoke(this, EventArgs.Empty);
            })
            {
                Checked = col.WipLimit == n
            });
        }

        menu.Items.Add(wip);
        var color = new ToolStripMenuItem("Color") { Enabled = _allowEdit };
        for (int i = -1; i < ChartPalette.SlotCount; i++)
        {
            int slot = i;
            color.DropDownItems.Add(new ToolStripMenuItem(slot < 0 ? "None" : $"Color {slot + 1}", null, (_, _) =>
            {
                using (Undoable("Column color"))
                {
                    col.ColorSlot = slot;
                }
            })
            {
                Checked = col.ColorSlot == slot
            });
        }

        menu.Items.Add(color);
        menu.Items.Add(new ToolStripMenuItem(col.Collapsed ? "Expand" : "Collapse", null, (_, _) =>
        {
            using (Undoable(col.Collapsed ? "Expand column" : "Collapse column"))
            {
                col.Collapsed = !col.Collapsed;
            }

            ColumnsChanged?.Invoke(this, EventArgs.Empty);
        }));
        menu.Items.Add(new ToolStripSeparator());
        int idx = Columns.IndexOf(col);
        menu.Items.Add(new ToolStripMenuItem("Move left", null, (_, _) => MoveColumn(col, idx - 1)) { Enabled = idx > 0 });
        menu.Items.Add(new ToolStripMenuItem("Move right", null, (_, _) => MoveColumn(col, idx + 1)) { Enabled = idx < Columns.Count - 1 });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Delete column", null, (_, _) => DeleteColumn(col)) { Enabled = _allowEdit });
        AddUndoItems(menu);
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, p);
    }

    #endregion
}
