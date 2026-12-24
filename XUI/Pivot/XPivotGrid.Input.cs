using System.ComponentModel;
using System.Text;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Pivot;

public partial class XPivotGrid
{
    internal const string DragFormat = "XUI.PivotField";

    #region Field areas (chips)

    private readonly List<Chip> _chips = [];

    private readonly List<(PivotArea Area, Rectangle Bounds)> _zones = [];
    private (PivotArea Area, int Index, Rectangle Zone)? _dropTarget;

    private void PaintFieldAreas(Graphics g, XTheme t)
    {
        _zones.Clear();
        if (!_fieldHeaders)
        {
            return;
        }

        using (var b = new SolidBrush(ColorUtil.Blend(CellBack, t.Text, t.IsDark ? 0.03f : 0.02f)))
        {
            g.FillRectangle(b, 0, 0, Width, _headerTop);
        }

        if (_filterArea)
        {
            var z = new Rectangle(0, _filterTop, Width, _stripH);
            _zones.Add((PivotArea.Filter, z));
            PaintChipRow(g, t, PivotArea.Filter, z, "Drop filter fields here");
        }

        var dz = new Rectangle(0, _fieldTop, Math.Max(RowHeaderW, S(140)), _stripH);
        var cz = Rectangle.FromLTRB(dz.Right, _fieldTop, Width, _fieldTop + _stripH);
        _zones.Add((PivotArea.Data, dz));
        _zones.Add((PivotArea.Column, cz));
        PaintChipRow(g, t, PivotArea.Data, dz, "Drop data fields here");
        PaintChipRow(g, t, PivotArea.Column, cz, "Drop column fields here");
        using var p = new Pen(ColorUtil.Blend(CellBack, t.Text, 0.12f));
        g.DrawLine(p, 0, _headerTop - 1, Width, _headerTop - 1);
        if (_filterArea)
        {
            g.DrawLine(p, 0, _fieldTop - 1, Width, _fieldTop - 1);
        }
    }

    private void PaintChipRow(Graphics g, XTheme t, PivotArea area, Rectangle zone, string placeholder)
    {
        var fields = _fields.InArea(area);
        int x = zone.Left + S(8);
        int h = _rowH - S(4);
        int y = zone.Top + (zone.Height - h) / 2;
        if (fields.Count == 0)
        {
            DrawText(
                g,
                placeholder,
                Font,
                Rectangle.FromLTRB(x, zone.Top, zone.Right - S(8), zone.Bottom),
                t.TextMuted,
                TextFormatFlags.Left);
            return;
        }

        for (int i = 0; i < fields.Count; i++)
        {
            var f = fields[i];
            int w = ChipWidth(f, area);
            var rc = new Rectangle(x, y, Math.Min(w, Math.Max(S(40), zone.Right - x - S(4))), h);
            DrawChip(g, t, f, area, i, rc);
            x = rc.Right + S(6);
        }
    }

    private int ChipWidth(PivotField f, PivotArea area) =>
        TextRenderer.MeasureText(
            area == PivotArea.Data ? f.DataCaption : f.DisplayCaption,
            Font,
            Size.Empty,
            TextFormatFlags.NoPadding).Width + S(20) + (area is PivotArea.Row or PivotArea.Column && f.AllowSort
                ? S(14)
                : 0) + (area != PivotArea.Data && f.AllowFilter ? S(20) : 0);

    private void DrawChip(Graphics g, XTheme t, PivotField f, PivotArea area, int index, Rectangle rc)
    {
        var back = area == PivotArea.Data ? ColorUtil.Blend(ChipBack, t.Accent, 0.18f) : ChipBack;
        bool dragging = _dragField == f;
        Painter.FillShape(g, dragging ? ColorUtil.WithAlpha(back, 120) : back, rc, S(4), CornerShape);
        Painter.DrawShape(g, ColorUtil.Blend(back, t.Text, 0.25f), 1f, rc, S(4), CornerShape);
        int right = rc.Right - S(6);
        var filter = Rectangle.Empty;
        if (area != PivotArea.Data && f.AllowFilter)
        {
            filter = new Rectangle(right - S(16), rc.Top + (rc.Height - S(16)) / 2, S(16), S(16));
            var old = g.SmoothingMode;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            float cx = filter.Left + filter.Width / 2f;
            float top = filter.Top + filter.Height * .22f;
            float mid = filter.Top + filter.Height * .52f;
            float bot = filter.Top + filter.Height * .80f;
            float w = filter.Width * .34f;
            var pts = new[] {
                new PointF(cx - w, top),
                new PointF(cx + w, top),
                new PointF(cx + w * .22f, mid),
                new PointF(cx + w * .22f, bot),
                new PointF(cx - w * .22f, bot - w * .35f),
                new PointF(cx - w * .22f, mid) };
            if (f.IsFiltered)
            {
                using var fb = new SolidBrush(t.Accent);
                g.FillPolygon(fb, pts);
            }
            else
            {
                using var fp = new Pen(t.TextMuted, Math.Max(1f, S(1)));
                g.DrawPolygon(fp, pts);
            }

            g.SmoothingMode = old;
            right = filter.Left - S(4);
        }

        if (area is PivotArea.Row or PivotArea.Column && f.AllowSort)
        {
            int cx = right - S(5);
            int cy = rc.Top + rc.Height / 2;
            int a = S(4);
            using var sb = new SolidBrush(f.SortBySummary.Length > 0 ? t.Accent : t.TextMuted);
            g.FillPolygon(
                sb,
                f.SortOrder == PivotSortOrder.Ascending
                    ? new[] { new Point(cx - a, cy + a / 2), new Point(cx + a, cy + a / 2), new Point(cx, cy - a / 2 - 1) }
                    : new[] { new Point(cx - a, cy - a / 2), new Point(cx + a, cy - a / 2), new Point(cx, cy + a / 2 + 1) });
            right -= S(14);
        }

        DrawText(
            g,
            area == PivotArea.Data ? f.DataCaption : f.DisplayCaption,
            Font,
            Rectangle.FromLTRB(rc.Left + S(8), rc.Top, right, rc.Bottom),
            t.Text,
            TextFormatFlags.Left);
        _chips.Add(new Chip(f, area, index, rc, filter));
    }

    private void PaintRowFieldChips(Graphics g, XTheme t, Rectangle corner)
    {
        if (!_fieldHeaders)
        {
            return;
        }

        var zone = Rectangle.FromLTRB(corner.Left, corner.Bottom - _rowH, corner.Right, corner.Bottom);
        _zones.Add((PivotArea.Row, zone));
        var fields = _fields.InArea(PivotArea.Row);
        if (fields.Count == 0)
        {
            DrawText(
                g,
                "Drop row fields here",
                Font,
                Rectangle.FromLTRB(zone.Left + S(8), zone.Top, zone.Right - S(4), zone.Bottom),
                t.TextMuted,
                TextFormatFlags.Left);
            return;
        }

        int h = _rowH - S(6);
        if (_rowLayout == PivotRowLayout.Tabular && _rowHeaderX.Length - 1 == fields.Count)
        {
            for (int k = 0; k < fields.Count; k++)
            {
                DrawChip(
                    g,
                    t,
                    fields[k],
                    PivotArea.Row,
                    k,
                    new Rectangle(_rowHeaderX[k] + S(3), zone.Top + S(3), _rowHeaderX[k + 1] - _rowHeaderX[k] - S(6), h));
            }

            return;
        }

        int x = zone.Left + S(4);
        bool fits = fields.Sum(f => ChipWidth(f, PivotArea.Row) + S(4)) <= zone.Width - S(8);
        for (int k = 0; k < fields.Count; k++)
        {
            int w = fits ? ChipWidth(fields[k], PivotArea.Row) : Math.Max(S(40), (zone.Width - S(8)) / fields.Count - S(4));
            DrawChip(g, t, fields[k], PivotArea.Row, k, new Rectangle(x, zone.Top + S(3), w, h));
            x += w + S(4);
        }
    }

    private void PaintDropMarker(Graphics g, XTheme t)
    {
        if (_dropTarget is not { } dt)
        {
            return;
        }

        var chips = _chips.Where(c => c.Area == dt.Area && c.Field != _dragField).ToList();
        int x = chips.Count == 0
            ? dt.Zone.Left + S(6)
            : dt.Index < chips.Count ? chips[dt.Index].Bounds.Left - S(3) : chips[^1].Bounds.Right + S(3);
        using var b = new SolidBrush(t.Accent);
        g.FillRectangle(b, x - S(1), dt.Zone.Top + S(4), S(3), dt.Zone.Height - S(8));
        using var p = new Pen(ColorUtil.WithAlpha(t.Accent, 140), 1f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        g.DrawRectangle(p, dt.Zone.Left + 1, dt.Zone.Top + 1, dt.Zone.Width - 3, dt.Zone.Height - 3);
    }

    /// <summary>
    /// Moves a field to an area at a position (−1 = last), renumbering the area; data fields that aren't numbers switch to Count.
    /// </summary>
    public void MoveField(PivotField field, PivotArea area, int index = -1)
    {
        var old = _fields.InArea(field.Area);
        var list = _fields.InArea(area);
        list.Remove(field);
        old.Remove(field);
        if (index < 0 || index > list.Count)
        {
            index = list.Count;
        }

        list.Insert(index, field);
        BeginUpdate();
        if (field.Area != area)
        {
            field.Area = area;
            if (area == PivotArea.Data
                && !field.IsNumeric
                && field.SummaryType is not (PivotSummaryType.Count or PivotSummaryType.CountDistinct))
            {
                field.SummaryType = PivotSummaryType.Count;
            }
        }

        for (int i = 0; i < list.Count; i++)
        {
            list[i].AreaIndex = i;
        }

        if (!ReferenceEquals(old, list))
        {
            for (int i = 0; i < old.Count; i++)
            {
                old[i].AreaIndex = i;
            }
        }

        EndUpdate();
        FieldAreaChanged?.Invoke(this, new PivotFieldEventArgs(field));
    }

    #endregion

    #region Selection

    private (int Row, int Col) _selAnchor = (-1, -1);

    private (int Row, int Col) _selEnd = (-1, -1);

    private Sel SelectionRect => _selAnchor.Row < 0
        ? new Sel(-1, -1, -2, -2)
        : new Sel(
            Math.Min(_selAnchor.Col, _selEnd.Col),
            Math.Min(_selAnchor.Row, _selEnd.Row),
            Math.Max(_selAnchor.Col, _selEnd.Col),
            Math.Max(_selAnchor.Row, _selEnd.Row));

    /// <summary>
    /// The selected cells (rows and data columns, inclusive), or null.
    /// </summary>
    [Browsable(false)]
    public (int Left, int Top, int Right, int Bottom)? Selection => _selAnchor.Row < 0
        ? null
        : (SelectionRect.Left, SelectionRect.Top, SelectionRect.Right, SelectionRect.Bottom);

    public void SelectCells(int row, int col, int row2 = -1, int col2 = -1)
    {
        EnsureLayout();
        if (_rowLines.Count == 0 || ColumnCount == 0)
        {
            _selAnchor = _selEnd = (-1, -1);
            return;
        }

        _selAnchor = (Math.Clamp(row, 0, _rowLines.Count - 1), Math.Clamp(col, 0, ColumnCount - 1));
        _selEnd = row2 < 0 ? _selAnchor : (Math.Clamp(row2, 0, _rowLines.Count - 1), Math.Clamp(col2, 0, ColumnCount - 1));
        ScrollToCell(_selEnd.Row, _selEnd.Col);
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ClampSelection()
    {
        if (_selAnchor.Row < 0)
        {
            return;
        }

        EnsureLayout();
        if (_rowLines.Count == 0 || ColumnCount == 0)
        {
            _selAnchor = _selEnd = (-1, -1);
            return;
        }

        _selAnchor = (Math.Min(_selAnchor.Row, _rowLines.Count - 1), Math.Min(_selAnchor.Col, ColumnCount - 1));
        _selEnd = (Math.Min(_selEnd.Row, _rowLines.Count - 1), Math.Min(_selEnd.Col, ColumnCount - 1));
    }

    public void ScrollToCell(int row, int col)
    {
        EnsureLayout();
        var body = BodyRect;
        int top = row * _rowH;
        int bottom = top + _rowH;
        if (top < _scrollY)
        {
            _scrollY = top;
        }
        else if (bottom > _scrollY + body.Height)
        {
            _scrollY = bottom - body.Height;
        }

        if (col >= 0 && col < ColumnCount)
        {
            int l = _colX[col];
            int r = _colX[col + 1];
            if (l < _scrollX)
            {
                _scrollX = l;
            }
            else if (r > _scrollX + body.Width)
            {
                _scrollX = Math.Min(l, r - body.Width);
            }
        }

        UpdateScrollBars();
    }

    /// <summary>
    /// The selection as tab-separated text with its row and column headers.
    /// </summary>
    public string CopySelectionText(bool headers = true)
    {
        EnsureLayout();
        if (_selAnchor.Row < 0)
        {
            return "";
        }

        var s = SelectionRect;
        var sb = new StringBuilder();
        if (headers)
        {
            sb.Append('\t');
            for (int c = s.Left; c <= s.Right; c++)
            {
                sb.Append(ColumnTitle(c));
                if (c < s.Right)
                {
                    sb.Append('\t');
                }
            }

            sb.Append("\r\n");
        }

        for (int i = s.Top; i <= s.Bottom; i++)
        {
            if (headers)
            {
                sb.Append(RowTitle(i)).Append('\t');
            }

            for (int c = s.Left; c <= s.Right; c++)
            {
                sb.Append(GetCellInfo(i, c).Text);
                if (c < s.Right)
                {
                    sb.Append('\t');
                }
            }

            sb.Append("\r\n");
        }

        return sb.ToString();
    }

    /// <summary>
    /// "2026 / Q3 / Revenue" for a data column.
    /// </summary>
    public string ColumnTitle(int col)
    {
        EnsureLayout();
        var line = _colLines[col / _nd];
        var parts = new List<string>();
        if (line.IsGrandTotal)
        {
            parts.Add("Grand Total");
        }
        else
        {
            var vals = new List<string>();
            for (var n = line.Node; !n.IsRoot; n = n.Parent!)
            {
                vals.Insert(0, n.Text);
            }

            parts.AddRange(vals);
            if (line.IsTotal)
            {
                parts[^1] += " Total";
            }
        }

        if (_result!.DataFields.Count > 1)
        {
            parts.Add(_result.DataFields[col % _nd].DataCaption);
        }

        return string.Join(" / ", parts);
    }

    public string RowTitle(int row)
    {
        EnsureLayout();
        var line = _rowLines[row];
        if (line.IsGrandTotal)
        {
            return "Grand Total";
        }

        var vals = new List<string>();
        for (var n = line.Node; !n.IsRoot; n = n.Parent!)
        {
            vals.Insert(0, n.Text);
        }

        return string.Join(" / ", vals) + (line.IsTotal ? " Total" : "");
    }

    #endregion

    #region Mouse

    private Chip? _pressChip;

    private Point _pressPoint;
    private PivotField? _dragField;
    private bool _selecting;
    private bool _dragCancelled;

    private Chip? ChipAt(Point p) => _chips.LastOrDefault(c => c.Bounds.Contains(p));

    /// <summary>
    /// The row or column value under a header point (null if none).
    /// </summary>
    public PivotNode? HeaderNodeAt(Point p)
    {
        EnsureLayout();
        if (p.X < RowHeaderW && p.Y >= _bodyTop && RowAt(p.Y) is var i && i >= 0)
        {
            var line = _rowLines[i];
            if (line.IsGrandTotal)
            {
                return null;
            }

            if (_rowLayout == PivotRowLayout.Compact)
            {
                return line.Node;
            }

            int k = 0;
            while (k + 1 < _rowHeaderX.Length - 1 && p.X >= _rowHeaderX[k + 1])
            {
                k++;
            }

            return k <= line.Node.Level ? Ancestor(line.Node, k) : line.Node;
        }

        if (p.X >= RowHeaderW && p.Y >= _headerTop && p.Y < _bodyTop && ColAt(p.X) is var c && c >= 0)
        {
            var line = _colLines[c / _nd];
            int k = (p.Y - _headerTop) / _rowH;
            if (line.IsGrandTotal || k >= _result!.ColumnFields.Count)
            {
                return null;
            }

            return k <= line.Node.Level ? Ancestor(line.Node, k) : line.Node;
        }

        return null;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        EnsureLayout();
        if (e.Button == MouseButtons.Left)
        {
            foreach (var (b, node) in _expanders)
            {
                if (b.Contains(e.Location))
                {
                    SetExpanded(node, !node.Expanded);
                    return;
                }
            }

            if (ChipAt(e.Location) is { } chip)
            {
                if (chip.FilterButton.Contains(e.Location))
                {
                    ShowFilterPopup(chip.Field, chip.Bounds);
                    return;
                }

                _pressChip = chip;
                _pressPoint = e.Location;
                return;
            }
        }

        if (BodyRect.Contains(e.Location) && RowAt(e.Y) is var row && row >= 0 && ColAt(e.X) is var col && col >= 0)
        {
            if (e.Button == MouseButtons.Right && SelectionRect.Contains(col, row))
            {
                return;
            }

            if (e.Button == MouseButtons.Left && ModifierKeys.HasFlag(Keys.Shift) && _selAnchor.Row >= 0)
            {
                _selEnd = (row, col);
                Invalidate();
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                SelectCells(row, col);
            }

            _selecting = e.Button == MouseButtons.Left;
            if (e.Button == MouseButtons.Left)
            {
                CellClick?.Invoke(this, new PivotCellEventArgs(GetCellInfo(row, col)));
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_pressChip is { } pc && e.Button == MouseButtons.Left)
        {
            var ds = SystemInformation.DragSize;
            if (_allowDrag && pc.Field.AllowDrag && (Math.Abs(e.X - _pressPoint.X) > ds.Width || Math.Abs(e.Y - _pressPoint.Y) > ds.Height))
            {
                _pressChip = null;
                StartFieldDrag(pc.Field);
            }

            return;
        }

        if (_selecting && e.Button == MouseButtons.Left)
        {
            var body = BodyRect;
            int row = RowAt(Math.Clamp(e.Y, body.Top, body.Bottom - 1));
            int col = ColAt(Math.Clamp(e.X, body.Left, body.Right - 1));
            if (e.Y > body.Bottom)
            {
                _scrollY += _rowH;
            }
            else if (e.Y < body.Top)
            {
                _scrollY -= _rowH;
            }

            if (e.X > body.Right)
            {
                _scrollX += S(40);
            }
            else if (e.X < body.Left)
            {
                _scrollX -= S(40);
            }

            UpdateScrollBars();
            if (row >= 0 && col >= 0 && (row, col) != _selEnd)
            {
                _selEnd = (row, col);
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }

            Invalidate();
            return;
        }

        bool hand = _expanders.Any(x => x.Bounds.Contains(e.Location)) || ChipAt(e.Location) is not null;
        Cursor = hand ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _selecting = false;
        if (_pressChip is { } pc && e.Button == MouseButtons.Left && pc.Bounds.Contains(e.Location))
        {
            // a click on a row / column field header flips its sort order
            if (pc.Area is PivotArea.Row or PivotArea.Column && pc.Field.AllowSort)
            {
                pc.Field.SortOrder = pc.Field.SortOrder == PivotSortOrder.Ascending ? PivotSortOrder.Descending : PivotSortOrder.Ascending;
            }
        }

        _pressChip = null;
        if (e.Button == MouseButtons.Right)
        {
            if (ChipAt(e.Location) is { } chip)
            {
                ShowFieldMenu(chip.Field, e.Location);
            }
            else if (HeaderNodeAt(e.Location) is { } node)
            {
                ShowHeaderMenu(node, e.Location);
            }
            else if (BodyRect.Contains(e.Location) && _selAnchor.Row >= 0)
            {
                ShowCellMenu(e.Location);
            }
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_expanders.Any(x => x.Bounds.Contains(e.Location)))
        {
            return;
        }

        if (HeaderNodeAt(e.Location) is { } node && node.Children.Count > 0)
        {
            SetExpanded(node, !node.Expanded);
            return;
        }

        if (BodyRect.Contains(e.Location) && RowAt(e.Y) is var row && row >= 0 && ColAt(e.X) is var col && col >= 0)
        {
            var args = new PivotCellEventArgs(GetCellInfo(row, col));
            CellDoubleClick?.Invoke(this, args);
            if (!args.Handled)
            {
                ShowDrillDown(args.Cell);
            }
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        int lines = Math.Max(1, SystemInformation.MouseWheelScrollLines) * -Math.Sign(e.Delta);
        if (ModifierKeys.HasFlag(Keys.Shift))
        {
            _scrollX += lines * S(40);
        }
        else
        {
            _scrollY += lines * _rowH;
        }

        UpdateScrollBars();
        Invalidate();
    }

    #endregion

    #region Drag and drop of fields

    private void StartFieldDrag(PivotField f)
    {
        _dragField = f;
        _dragCancelled = false;
        Invalidate();
        var result = DoDragDrop(new DataObject(DragFormat, f), DragDropEffects.Move);
        _dragField = null;
        _dropTarget = null;
        // dropped nowhere (outside every area and the field list): hide it, as DevExpress does
        if (result == DragDropEffects.None
            && !_dragCancelled
            && f.Area != PivotArea.Hidden
            && !ClientRectangle.Contains(PointToClient(MousePosition)))
        {
            MoveField(f, PivotArea.Hidden);
        }

        Invalidate();
    }

    protected override void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
        base.OnQueryContinueDrag(e);
        if (e.EscapePressed)
        {
            _dragCancelled = true;
        }
    }

    internal static PivotField? DraggedField(IDataObject? data) => data?.GetData(DragFormat) as PivotField;

    /// <summary>
    /// Where a field dropped at a client point would go.
    /// </summary>
    private (PivotArea Area, int Index, Rectangle Zone)? DropTargetAt(Point p, PivotField f)
    {
        foreach (var (area, zone) in _zones)
        {
            if (!zone.Contains(p))
            {
                continue;
            }

            var chips = _chips.Where(c => c.Area == area && c.Field != f).ToList();
            int i = 0;
            while (i < chips.Count && p.X > chips[i].Bounds.Left + chips[i].Bounds.Width / 2)
            {
                i++;
            }

            return (area, i, zone);
        }

        return null;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        if (DraggedField(e.Data) is not { } f || f._owner != this)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        var t = DropTargetAt(PointToClient(new Point(e.X, e.Y)), f);
        e.Effect = t != null ? DragDropEffects.Move : DragDropEffects.None;
        if (!Equals(t, _dropTarget))
        {
            _dropTarget = t;
            Invalidate();
        }
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        _dropTarget = null;
        Invalidate();
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        _dropTarget = null;
        if (DraggedField(e.Data) is not { } f || f._owner != this)
        {
            return;
        }

        if (DropTargetAt(PointToClient(new Point(e.X, e.Y)), f) is { } t)
        {
            MoveField(f, t.Area, t.Index);
        }

        Invalidate();
    }

    #endregion

    #region Keyboard

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Up
        or Keys.Down
        or Keys.Left
        or Keys.Right
        or Keys.Home
        or Keys.End
        or Keys.PageUp
        or Keys.PageDown
        or Keys.Enter
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        EnsureLayout();
        if (_rowLines.Count == 0 || ColumnCount == 0)
        {
            return;
        }

        if (_selAnchor.Row < 0)
        {
            if (e.KeyCode is Keys.Up or Keys.Down or Keys.Left or Keys.Right)
            {
                SelectCells(0, 0);
            }

            return;
        }

        int page = Math.Max(1, BodyRect.Height / _rowH - 1);
        (int dr, int dc) = e.KeyCode switch
        {
            Keys.Up => (-1, 0),
            Keys.Down => (1, 0),
            Keys.Left => (0, -1),
            Keys.Right => (0, 1),
            Keys.PageUp => (-page, 0),
            Keys.PageDown => (page, 0),
            _ => (0, 0)
        };
        if (e.Control && e.KeyCode == Keys.C)
        {
            var text = CopySelectionText();
            if (text.Length > 0)
            {
                Clipboard.SetText(text);
            }

            e.Handled = true;
            return;
        }

        if (e.Control && e.KeyCode == Keys.A)
        {
            SelectCells(0, 0, _rowLines.Count - 1, ColumnCount - 1);
            e.Handled = true;
            return;
        }

        if (e.KeyCode == Keys.Home)
        {
            dc = -ColumnCount;
            if (e.Control)
            {
                dr = -_rowLines.Count;
            }
        }

        if (e.KeyCode == Keys.End)
        {
            dc = ColumnCount;
            if (e.Control)
            {
                dr = _rowLines.Count;
            }
        }

        if (e.KeyCode == Keys.Enter)
        {
            ShowDrillDown(GetCellInfo(_selEnd.Row, _selEnd.Col));
            e.Handled = true;
            return;
        }

        if (e.KeyCode is Keys.Add or Keys.Subtract
            && GetCellInfo(_selEnd.Row, _selEnd.Col).RowLine.Node is { IsRoot: false } n
            && n.Children.Count > 0)
        {
            SetExpanded(n, e.KeyCode == Keys.Add);
            e.Handled = true;
            return;
        }

        if (dr == 0 && dc == 0)
        {
            return;
        }

        var to = (Math.Clamp(_selEnd.Row + dr, 0, _rowLines.Count - 1), Math.Clamp(_selEnd.Col + dc, 0, ColumnCount - 1));
        if (e.Shift)
        {
            _selEnd = to;
            ScrollToCell(to.Item1, to.Item2);
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            SelectCells(to.Item1, to.Item2);
        }

        e.Handled = true;
    }

    #endregion

    #region Menus

    private void ShowFieldMenu(PivotField f, Point p)
    {
        var menu = new XContextMenuStrip();
        ToolStripMenuItem Item(ToolStripItemCollection items, string text, Action a, bool check = false, bool enabled = true)
        {
            var i = new ToolStripMenuItem(text, null, (_, _) => a())
            {
                Checked = check,
                Enabled = enabled
            };
            items.Add(i);
            return i;
        }

        var area = f.Area;
        if (area is PivotArea.Row or PivotArea.Column)
        {
            Item(menu.Items, "Sort ascending", () =>
            {
                f.SortBySummary = "";
                f.SortOrder = PivotSortOrder.Ascending;
            }, f.SortBySummary.Length == 0 && f.SortOrder == PivotSortOrder.Ascending, f.AllowSort);
            Item(menu.Items, "Sort descending", () =>
            {
                f.SortBySummary = "";
                f.SortOrder = PivotSortOrder.Descending;
            }, f.SortBySummary.Length == 0 && f.SortOrder == PivotSortOrder.Descending, f.AllowSort);
            var data = _fields.InArea(PivotArea.Data);
            if (data.Count > 0)
            {
                var by = new ToolStripMenuItem("Sort by summary") { Enabled = f.AllowSort };
                foreach (var d in data)
                {
                    Item(by.DropDownItems, d.DataCaption, () =>
                    {
                        f.SortBySummary = d.FieldName;
                        f.SortOrder = PivotSortOrder.Descending;
                    }, string.Equals(f.SortBySummary, d.FieldName, StringComparison.OrdinalIgnoreCase));
                }

                menu.Items.Add(by);
            }

            var top = new ToolStripMenuItem("Show top");
            foreach (int n in new[] { 0, 3, 5, 10, 20 })
            {
                Item(top.DropDownItems, n == 0 ? "All values" : $"Top {n}", () => f.TopCount = n, f.TopCount == n);
            }

            menu.Items.Add(top);
            var grp = new ToolStripMenuItem("Group by");
            var options = f.IsDate ? new[] {
                PivotGroupInterval.None,
                PivotGroupInterval.Year,
                PivotGroupInterval.Quarter,
                PivotGroupInterval.Month,
                PivotGroupInterval.YearMonth,
                PivotGroupInterval.DayOfWeek,
                PivotGroupInterval.Date }
                : f.IsNumeric
                    ? new[] { PivotGroupInterval.None, PivotGroupInterval.Range }
                    : new[] { PivotGroupInterval.None, PivotGroupInterval.Alphabetical };
            foreach (var o in options)
            {
                Item(grp.DropDownItems, o switch
                {
                    PivotGroupInterval.None => "Values",
                    PivotGroupInterval.YearMonth => "Year and month",
                    PivotGroupInterval.DayOfWeek => "Day of week",
                    PivotGroupInterval.Alphabetical => "First letter",
                    PivotGroupInterval.Range => $"Ranges of {f.RangeSize:G}",
                    _ => o.ToString()
                }, () => f.GroupInterval = o, f.GroupInterval == o);
            }

            menu.Items.Add(grp);
            Item(menu.Items, "Expand all", () => SetFieldExpanded(f, true));
            Item(menu.Items, "Collapse all", () => SetFieldExpanded(f, false));
            if (f.AllowFilter)
            {
                Item(menu.Items, f.IsFiltered ? "Clear filter" : "Filter…", () =>
                {
                    if (f.IsFiltered)
                    {
                        f.FilterValues = null;
                    }
                    else
                    {
                        ShowFilterPopup(f, _chips.FirstOrDefault(c => c.Field == f)?.Bounds ?? new Rectangle(p, Size.Empty));
                    }
                });
            }

            menu.Items.Add(new ToolStripSeparator());
        }

        if (area == PivotArea.Data)
        {
            var sum = new ToolStripMenuItem("Summarize by");
            foreach (var st in Enum.GetValues<PivotSummaryType>())
            {
                Item(
                    sum.DropDownItems,
                    PivotField.SplitSummary(st),
                    () => f.SummaryType = st,
                    f.SummaryType == st,
                    f.IsNumeric || st is PivotSummaryType.Count or PivotSummaryType.CountDistinct);
            }

            menu.Items.Add(sum);
            var show = new ToolStripMenuItem("Show values as");
            foreach (var sa in Enum.GetValues<PivotShowAs>())
            {
                Item(show.DropDownItems, ShowAsText(sa), () => f.ShowAs = sa, f.ShowAs == sa);
            }

            menu.Items.Add(show);
            var vis = new ToolStripMenuItem("Visualize");
            foreach (var v in Enum.GetValues<PivotVisualization>())
            {
                Item(vis.DropDownItems, v switch
                {
                    PivotVisualization.None => "Nothing",
                    PivotVisualization.DataBar => "Data bars",
                    _ => "Color scale"
                }, () => f.Visualization = v, f.Visualization == v);
            }

            menu.Items.Add(vis);
            menu.Items.Add(new ToolStripSeparator());
        }

        var move = new ToolStripMenuItem("Move to");
        foreach (var a in new[] { PivotArea.Row, PivotArea.Column, PivotArea.Data, PivotArea.Filter })
        {
            Item(move.DropDownItems, a switch
            {
                PivotArea.Row => "Rows",
                PivotArea.Column => "Columns",
                PivotArea.Data => "Values",
                _ => "Filters"
            }, () => MoveField(f, a), area == a, area != a && f.AllowDrag);
        }

        menu.Items.Add(move);
        int idx = _fields.InArea(area).IndexOf(f);
        int count = _fields.InArea(area).Count;
        Item(menu.Items, "Move left", () => MoveField(f, area, idx - 1), false, idx > 0 && f.AllowDrag);
        Item(menu.Items, "Move right", () => MoveField(f, area, idx + 1), false, idx < count - 1 && f.AllowDrag);
        Item(menu.Items, "Hide", () => MoveField(f, PivotArea.Hidden), false, f.AllowDrag);
        menu.Items.Add(new ToolStripSeparator());
        Item(menu.Items, "Field list…", ShowFieldList);
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, p);
    }

    internal static string ShowAsText(PivotShowAs sa) => sa switch
    {
        PivotShowAs.Value => "Value",
        PivotShowAs.PercentOfGrandTotal => "% of grand total",
        PivotShowAs.PercentOfRowTotal => "% of row total",
        PivotShowAs.PercentOfColumnTotal => "% of column total",
        PivotShowAs.RunningTotal => "Running total",
        PivotShowAs.DifferenceFromPrevious => "Difference from previous",
        PivotShowAs.PercentDifferenceFromPrevious => "% difference from previous",
        _ => "Rank (largest = 1)",
    };

    private void ShowHeaderMenu(PivotNode node, Point p)
    {
        var menu = new XContextMenuStrip();
        if (node.Children.Count > 0)
        {
            menu.Items.Add(new ToolStripMenuItem(
                node.Expanded ? "Collapse" : "Expand",
                null,
                (_, _) => SetExpanded(node, !node.Expanded))
            { Enabled = _allowExpand });
        }

        if (node.Field != null)
        {
            menu.Items.Add(new ToolStripMenuItem(
                $"Expand all \"{node.Field.DisplayCaption}\"",
                null,
                (_, _) => SetFieldExpanded(node.Field, true)));
            menu.Items.Add(new ToolStripMenuItem(
                $"Collapse all \"{node.Field.DisplayCaption}\"",
                null,
                (_, _) => SetFieldExpanded(node.Field, false)));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(
                $"Show only \"{node.Text}\"",
                null,
                (_, _) => node.Field.FilterValues = [node.Text])
            { Enabled = node.Field.AllowFilter });
            menu.Items.Add(new ToolStripMenuItem(
                $"Hide \"{node.Text}\"",
                null,
                (_, _) => node.Field.FilterValues = AllValueTexts(node.Field)
                    .Where(v => v != node.Text && (node.Field.FilterValues == null || node.Field.FilterValues.Contains(v)))
                    .ToList())
            { Enabled = node.Field.AllowFilter });
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Expand everything", null, (_, _) => ExpandAll()));
        menu.Items.Add(new ToolStripMenuItem("Collapse everything", null, (_, _) => CollapseAll()));
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, p);
    }

    private void ShowCellMenu(Point p)
    {
        var menu = new XContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem(
            "Show the rows behind this value",
            null,
            (_, _) => ShowDrillDown(GetCellInfo(_selEnd.Row, _selEnd.Col)))
        { ShortcutKeyDisplayString = "Enter" });
        menu.Items.Add(new ToolStripMenuItem("Copy", null, (_, _) =>
        {
            var t = CopySelectionText();
            if (t.Length > 0)
            {
                Clipboard.SetText(t);
            }
        })
        {
            ShortcutKeyDisplayString = "Ctrl+C"
        });
        menu.Items.Add(new ToolStripMenuItem(
            "Select all",
            null,
            (_, _) => SelectCells(0, 0, _rowLines.Count - 1, ColumnCount - 1))
        { ShortcutKeyDisplayString = "Ctrl+A" });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Export to Excel…", null, (_, _) =>
        {
            using var d = new SaveFileDialog
            {
                Filter = "Excel workbook|*.xlsx|CSV|*.csv",
                FileName = "Pivot.xlsx"
            };
            if (d.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            if (d.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                ExportToCsv(d.FileName);
            }
            else
            {
                ExportToXlsx(d.FileName);
            }
        }));
        menu.Items.Add(new ToolStripMenuItem("Field list…", null, (_, _) => ShowFieldList()));
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, p);
    }

    #endregion

    #region Popups and dialogs

    /// <summary>
    /// Every value text of a field across all source rows (sorted like the field), for filters.
    /// </summary>
    public List<string> AllValueTexts(PivotField f)
    {
        var seen = new Dictionary<string, object?>(StringComparer.CurrentCultureIgnoreCase);
        if (_list != null)
        {
            foreach (var row in _list)
            {
                if (row != null)
                {
                    var v = f.GroupValue(f.RawValue(row));
                    seen.TryAdd(f.FormatValue(v), v);
                }
            }
        }

        return seen.OrderBy(kv => kv.Value, Comparer<object?>.Create(PivotMath.Compare)).Select(kv => kv.Key).ToList();
    }

    /// <summary>
    /// Opens a field's value filter under its header.
    /// </summary>
    public void ShowFilterPopup(PivotField f)
    {
        EnsureLayout();
        if (_chips.Count == 0)
        {
            using var bmp = new Bitmap(Math.Max(1, Width), Math.Max(1, Height));
            DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
        }

        ShowFilterPopup(f, _chips.FirstOrDefault(c => c.Field == f)?.Bounds ?? new Rectangle(S(8), 0, S(10), _rowH));
    }

    public void ShowFilterPopup(PivotField f, Rectangle anchor)
    {
        if (!f.AllowFilter)
        {
            return;
        }

        var popup = new PivotFilterPopup(this, f);
        popup.Show(this, new Point(Math.Max(0, Math.Min(anchor.Left, Width - popup.Width)), anchor.Bottom + 2));
    }

    private PivotFieldListForm? _fieldList;

    /// <summary>
    /// Opens the field list (drag fields between Filters, Columns, Rows and Values, or tick them on and off).
    /// </summary>
    public void ShowFieldList()
    {
        if (_fieldList == null || _fieldList.IsDisposed)
        {
            _fieldList = new PivotFieldListForm(this);
        }

        if (!_fieldList.Visible)
        {
            _fieldList.Show(FindForm());
        }

        _fieldList.Activate();
    }

    /// <summary>
    /// Shows the source rows behind a cell in a grid dialog.
    /// </summary>
    public void ShowDrillDown(PivotCellInfo cell)
    {
        var rows = cell.GetRows();
        using var f = new PivotDrillDownForm(this, cell, rows);
        f.ShowDialog(FindForm());
    }

    internal void NotifyFieldListChanged() => _fieldList?.Reload();

    #endregion
}
