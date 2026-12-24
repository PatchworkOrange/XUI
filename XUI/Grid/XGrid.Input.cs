using System.ComponentModel;
using System.ComponentModel.Design;
using System.Globalization;
using XUI.Controls;
using XUI.Forms;
using XUI.Theming;

namespace XUI.Grid;

public partial class XGrid
{
    private GridHitInfo _hover;
    private XGridColumn? _pressedHeader;
    private XGridColumn? _resizing;
    private int _resizeStartX;
    private int _resizeStartW;
    private DragState? _drag;
    private (int, XGridColumn)? _pressedButton;
    private int _focusView = -1;
    private int _focusCol;
    private int _anchorView = -1;
    private readonly HashSet<int> _selected = [];
    private Control? _editor;
    private int _editRow = -1;
    private XGridColumn? _editCol;
    private bool _editingFilter;
    private XToolTip? _tip;

    #region Focus & selection API

    /// <summary>
    /// Data-source index of the focused row (-1 = none or a group row).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int FocusedRowIndex
    {
        get => _focusView >= 0 && _focusView < _view.Count && _view[_focusView].IsData ? _view[_focusView].DataIndex : -1;
        set
        {
            int vi = _view.FindIndex(r => r.IsData && r.DataIndex == value);
            if (vi >= 0)
            {
                SetFocus(vi, _focusCol, select: true);
            }
        }
    }

    [Browsable(false)]
    public object? FocusedRow => GetRow(FocusedRowIndex);

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XGridColumn? FocusedColumn
    {
        get => _focusCol >= 0 && _focusCol < _visibleColumns.Count ? _visibleColumns[_focusCol].Column : null;
        set
        {
            int i = _visibleColumns.FindIndex(c => c.Column == value);
            if (i >= 0)
            {
                SetFocus(_focusView, i, select: false);
            }
        }
    }

    /// <summary>
    /// Data-source indexes of the selected rows, in display order.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<int> SelectedRowIndexes => _visibleData.Where(_selected.Contains).ToList();

    [Browsable(false)]
    public IReadOnlyList<object?> SelectedRows => SelectedRowIndexes.Select(GetRow).ToList();

    public void SelectAll()
    {
        if (!_multiSelect)
        {
            return;
        }

        _selected.Clear();
        foreach (int i in _visibleData)
        {
            _selected.Add(i);
        }

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ClearSelection()
    {
        _selected.Clear();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RestoreFocus(int dataIndex)
    {
        _selected.RemoveWhere(i => i >= RowCount);
        int vi = dataIndex >= 0 ? _view.FindIndex(r => r.IsData && r.DataIndex == dataIndex) : -1;
        _focusView = vi >= 0 ? vi : Math.Min(Math.Max(_focusView, _view.Count > 0 ? 0 : -1), _view.Count - 1);
        _focusCol = Math.Clamp(_focusCol, 0, Math.Max(0, _visibleColumns.Count - 1));
    }

    private void SetFocus(int viewRow, int col, bool select, bool extend = false, bool toggle = false)
    {
        if (_view.Count == 0)
        {
            return;
        }

        viewRow = Math.Clamp(viewRow, 0, _view.Count - 1);
        // detail slots are not focusable: keep moving in the same direction
        int dir = viewRow < _focusView ? -1 : 1;
        while (_view[viewRow].IsDetail)
        {
            int next = viewRow + dir;
            if (next < 0 || next >= _view.Count)
            {
                dir = -dir;
                next = viewRow + dir;
            }

            viewRow = next;
        }

        col = Math.Clamp(col, 0, Math.Max(0, _visibleColumns.Count - 1));
        bool rowChanged = viewRow != _focusView;
        _focusView = viewRow;
        _focusCol = col;
        if (select)
        {
            var vr = _view[viewRow];
            if (extend && _multiSelect && _anchorView >= 0)
            {
                if (!toggle)
                {
                    _selected.Clear();
                }

                int a = Math.Min(_anchorView, viewRow);
                int b = Math.Max(_anchorView, viewRow);
                for (int i = a; i <= b; i++)
                {
                    if (_view[i].IsData)
                    {
                        _selected.Add(_view[i].DataIndex);
                    }
                }
            }
            else if (toggle && _multiSelect && vr.IsData)
            {
                if (!_selected.Remove(vr.DataIndex))
                {
                    _selected.Add(vr.DataIndex);
                }

                _anchorView = viewRow;
            }
            else
            {
                _selected.Clear();
                if (vr.IsData)
                {
                    _selected.Add(vr.DataIndex);
                }

                _anchorView = viewRow;
            }

            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        EnsureVisible(viewRow, col);
        Invalidate();
        if (rowChanged)
        {
            FocusedRowChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void EnsureVisible(int viewRow, int col)
    {
        if (CardMode)
        {
            EnsureCardVisible(viewRow);
            return;
        }

        int cap = VisibleCapacity;
        if (viewRow < _topRow)
        {
            _topRow = viewRow;
        }
        else if (viewRow >= _topRow + cap)
        {
            _topRow = viewRow - cap + 1;
        }

        if (col >= 0 && col < _visibleColumns.Count && !_visibleColumns[col].Fixed && !_autoWidth)
        {
            var c = _visibleColumns[col];
            int viewW = Width - S(14) - _indicatorW - _fixedW;
            int left = c.X - _fixedW;
            if (left < _scrollX)
            {
                _scrollX = left;
            }
            else if (left + c.Width > _scrollX + viewW)
            {
                _scrollX = left + c.Width - viewW;
            }
        }

        UpdateScrollBars();
    }

    /// <summary>
    /// Scrolls so the data row is visible.
    /// </summary>
    public void ScrollToRow(int rowIndex)
    {
        int vi = _view.FindIndex(r => r.IsData && r.DataIndex == rowIndex);
        if (vi >= 0)
        {
            EnsureVisible(vi, -1);
            Invalidate();
        }
    }

    #endregion

    #region Hit testing

    public GridHitInfo HitTest(Point p)
    {
        if (_showSearch && _searchRect.Contains(p))
        {
            return new(HitArea.Search, -1, -1, null);
        }

        if (_showGroupPanel && _groupRect.Contains(p))
        {
            foreach (var (chipCol, r, close) in _chips)
            {
                if (close.Contains(p))
                {
                    return new(HitArea.GroupChipClose, -1, -1, chipCol);
                }

                if (r.Contains(p))
                {
                    return new(HitArea.GroupChip, -1, -1, chipCol);
                }
            }

            return new(HitArea.GroupPanel, -1, -1, null);
        }

        if (CardMode)
        {
            return CardHitTest(p);
        }

        var col = ColumnAt(p.X);
        if (_headerRect.Contains(p))
        {
            if (col != null && p.Y < HeaderCellRect(_visibleColumns.First(l => l.Column == col)).Top)
            {
                return new(HitArea.None, -1, -1, null); // a band caption
            }

            if (_allowResize)
            {
                foreach (var c in _visibleColumns)
                {
                    int right = ColLeft(c) + c.Width;
                    if (Math.Abs(p.X - right) <= S(4) && c.Column.AllowResize && (c.Fixed || right > _indicatorW + _fixedW))
                    {
                        return new(HitArea.HeaderResize, -1, -1, c.Column);
                    }
                }
            }

            if (col != null && HasFilterButton(col))
            {
                var lay = _visibleColumns.First(l => l.Column == col);
                if (FilterButtonRect(HeaderCellRect(lay)).Contains(p))
                {
                    return new(HitArea.HeaderFilterButton, -1, -1, col);
                }
            }

            return new(col != null ? HitArea.Header : HitArea.None, -1, -1, col);
        }

        if (_showFilterRow && _filterRect.Contains(p))
        {
            return new(HitArea.FilterRow, -1, -1, col);
        }

        if (!_newRowRect.IsEmpty && _newRowRect.Contains(p))
        {
            return new(HitArea.NewRow, -1, -1, null);
        }

        if (_showFooter && _footerRect.Contains(p))
        {
            return new(HitArea.Footer, -1, -1, col);
        }

        if (_rowsRect.Contains(p))
        {
            int vi = _topRow + (p.Y - _rowsRect.Top) / RowH;
            if (vi >= _view.Count)
            {
                return new(HitArea.None, -1, -1, null);
            }

            var vr = _view[vi];
            if (vr.IsDetail)
            {
                return new(HitArea.None, vi, -1, null);
            }

            if (vr.IsGroup)
            {
                int indent = _indicatorW + S(10) + vr.Group!.Level * S(20);
                return new(p.X >= indent - S(4) && p.X <= indent + S(20) ? HitArea.GroupExpander : HitArea.GroupRow, vi, -1, null);
            }

            if (p.X < _indicatorW)
            {
                return new(HitArea.RowIndicator, vi, vr.DataIndex, null);
            }

            return new(col != null ? HitArea.Cell : HitArea.None, vi, vr.DataIndex, col);
        }

        return new(HitArea.None, -1, -1, null);
    }

    private XGridColumn? ColumnAt(int x)
    {
        foreach (var c in _visibleColumns.Where(c => c.Fixed))
        {
            if (x >= ColLeft(c) && x < ColLeft(c) + c.Width)
            {
                return c.Column;
            }
        }

        if (x < _indicatorW + _fixedW)
        {
            return null;
        }

        foreach (var c in _visibleColumns.Where(c => !c.Fixed))
        {
            if (x >= ColLeft(c) && x < ColLeft(c) + c.Width)
            {
                return c.Column;
            }
        }

        return null;
    }

    private int LayoutIndex(XGridColumn? c) => _visibleColumns.FindIndex(l => l.Column == c);

    internal bool IsDesignerHit(Point client)
    {
        var h = HitTest(client);
        return h.Area is HitArea.Header or HitArea.HeaderResize or HitArea.GroupChipClose;
    }

    #endregion

    #region Mouse

    private XToolTip Tip => _tip ??= new XToolTip();

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_resizing != null)
        {
            int w = Math.Max(S(_resizing.MinWidth), _resizeStartW + e.X - _resizeStartX);
            _resizing.Width = (int)Math.Round(w * 96f / DeviceDpi);
            return;
        }

        if (_rowDragArmed && e.Button == MouseButtons.Left &&
            (Math.Abs(e.X - _rowDragStart.X) > SystemInformation.DragSize.Width
                || Math.Abs(e.Y - _rowDragStart.Y) > SystemInformation.DragSize.Height))
        {
            _rowDragArmed = false;
            _deferredSelect = false;
            StartRowDrag();
            return;
        }

        if (_drag != null && e.Button == MouseButtons.Left)
        {
            if (!_drag.Active
                && (Math.Abs(e.X - _drag.Start.X) > SystemInformation.DragSize.Width
                    || Math.Abs(e.Y - _drag.Start.Y) > SystemInformation.DragSize.Height))
            {
                _drag.Active = _allowReorder || (_allowGroup && _showGroupPanel);
            }

            if (_drag.Active)
            {
                _drag.Current = e.Location;
                _drag.OverGroupPanel = _showGroupPanel && _allowGroup && _drag.Column.AllowGroup && _groupRect.Contains(e.Location);
                _drag.DropIndex = -1;
                if (_allowReorder && Math.Abs(e.Y - (_headerRect.Top + _headerRect.Height / 2)) < _headerRect.Height * 1.5)
                {
                    int i = 0;
                    for (; i < _visibleColumns.Count; i++)
                    {
                        if (e.X < ColLeft(_visibleColumns[i]) + _visibleColumns[i].Width / 2)
                        {
                            break;
                        }
                    }

                    _drag.DropIndex = i;
                }

                Invalidate();
            }

            return;
        }

        var hit = HitTest(e.Location);
        Cursor = hit.Area switch
        {
            HitArea.HeaderResize => Cursors.VSplit,
            HitArea.FilterRow or HitArea.Cell when hit.Column?.EffectiveKind is GridColumnKind.Text or GridColumnKind.Number
                && hit.Area == HitArea.FilterRow => Cursors.IBeam,
            HitArea.GroupChipClose or HitArea.NewRow or HitArea.GroupExpander => Cursors.Hand,
            _ => Cursors.Default,
        };
        if (hit != _hover)
        {
            bool tipChanged = hit.Header != _hover.Header;
            _hover = hit;
            Invalidate();
            if (tipChanged)
            {
                if (hit.Header is { ToolTipText.Length: > 0 } hc)
                {
                    Tip.ShowAt(hc.ToolTipText, this, new Point(e.X, _headerRect.Bottom + S(4)));
                }
                else
                {
                    _tip?.Hide(this);
                }
            }
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = default;
        _tip?.Hide(this);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var hit = HitTest(e.Location);
        if (hit.Area != HitArea.FilterRow)
        {
            CommitEdit();
        }

        if (hit.Area != HitArea.Search)
        {
            Focus();
        }

        if (DesignMode)
        {
            if (hit.Area == HitArea.HeaderResize && hit.Column != null)
            {
                StartResize(hit.Column, e.X);
                return;
            }

            if (hit.Column != null && GetService(typeof(ISelectionService)) is ISelectionService sel && hit.Column.Site != null)
            {
                sel.SetSelectedComponents(new[] { hit.Column }, SelectionTypes.Primary);
            }

            Invalidate();
            return;
        }

        if (e.Button == MouseButtons.Right)
        {
            if (CardMode)
            {
                if (hit.Area == HitArea.Cell && !_selected.Contains(hit.RowIndex))
                {
                    SetFocus(hit.ViewRow, _focusCol, select: true);
                }

                ShowCardMenu(e.Location);
                return;
            }

            if (hit.Area is HitArea.Header or HitArea.HeaderResize && hit.Column != null)
            {
                ShowHeaderMenu(hit.Column, e.Location);
            }
            else if (hit.Area == HitArea.Cell && !_selected.Contains(hit.RowIndex))
            {
                SetFocus(hit.ViewRow, LayoutIndex(hit.Column), select: true);
            }

            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        bool ctrl = ModifierKeys.HasFlag(Keys.Control);
        bool shift = ModifierKeys.HasFlag(Keys.Shift);

        switch (hit.Area)
        {
            case HitArea.HeaderResize when hit.Column != null:
                if (e.Clicks >= 2)
                {
                    BestFit(hit.Column);
                }
                else
                {
                    StartResize(hit.Column, e.X);
                }

                break;
            case HitArea.HeaderFilterButton when hit.Column != null:
                ShowFilterPopup(hit.Column);
                break;
            case HitArea.Header when hit.Column != null:
                _pressedHeader = hit.Column;
                _drag = new DragState
                {
                    Column = hit.Column,
                    Start = e.Location,
                    Current = e.Location
                };
                break;
            case HitArea.GroupChipClose when hit.Column != null:
                Ungroup(hit.Column);
                break;
            case HitArea.GroupChip when hit.Column != null:
                hit.Column.SortOrder = hit.Column.SortOrder == GridSortOrder.Descending
                    ? GridSortOrder.Ascending
                    : GridSortOrder.Descending;
                break;
            case HitArea.FilterRow when hit.Column is { AllowFilter: true }:
                BeginFilterEdit(hit.Column);
                break;
            case HitArea.NewRow:
                AddNewRow();
                break;
            case HitArea.GroupExpander:
                SetFocus(hit.ViewRow, _focusCol, select: true);
                SetExpanded(_view[hit.ViewRow].Group!, !IsExpanded(_view[hit.ViewRow].Group!));
                break;
            case HitArea.GroupRow:
                if (e.Clicks >= 2)
                {
                    SetExpanded(_view[hit.ViewRow].Group!, !IsExpanded(_view[hit.ViewRow].Group!));
                }
                else
                {
                    SetFocus(hit.ViewRow, _focusCol, select: true);
                }

                break;
            case HitArea.RowIndicator:
                SetFocus(hit.ViewRow, _focusCol, select: true, extend: shift, toggle: ctrl);
                if (HasDetails && !shift && !ctrl)
                {
                    ToggleDetail(hit.RowIndex);
                }

                break;
            case HitArea.Cell when hit.Column != null:
                {
                    int col = LayoutIndex(hit.Column);
                    bool wasFocused = hit.ViewRow == _focusView && col == _focusCol && !ctrl && !shift;
                    // pressing on an already multi-selected row keeps the selection so all of it can be dragged
                    _deferredSelect = _allowRowDrag && !ctrl && !shift && _selected.Count > 1 && _selected.Contains(hit.RowIndex);
                    SetFocus(hit.ViewRow, col, select: !_deferredSelect, extend: shift, toggle: ctrl);
                    if (_allowRowDrag && _editor == null)
                    {
                        _rowDragArmed = true;
                        _rowDragStart = e.Location;
                    }

                    var cell = CellBounds(hit.ViewRow, _visibleColumns[col]);
                    CellClick?.Invoke(this, new GridCellEventArgs(hit.RowIndex, GetRow(hit.RowIndex), hit.Column));
                    switch (hit.Column.EffectiveKind)
                    {
                        case GridColumnKind.CheckBox when CanEdit(hit.Column) && !ctrl && !shift:
                            ToggleCheck(hit.RowIndex, hit.Column);
                            break;
                        case GridColumnKind.Button:
                            _pressedButton = (hit.RowIndex, hit.Column);
                            break;
                        case GridColumnKind.ComboBox or GridColumnKind.Date when CanEdit(hit.Column) && wasFocused:
                            BeginEdit();
                            break;
                        default:
                            if (wasFocused && e.Clicks == 1 && CanEdit(hit.Column) && cell.Contains(e.Location))
                            {
                                BeginEdit();
                            }

                            break;
                    }

                    break;
                }
        }

        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _rowDragArmed = false;
        if (_deferredSelect)
        {
            _deferredSelect = false;
            SetFocus(_focusView, _focusCol, select: true);
        }

        if (_resizing != null)
        {
            var col = _resizing;
            _resizing = null;
            if (DesignMode && col.Site != null)
            {
                TypeDescriptor.GetProperties(col)[nameof(XGridColumn.Width)]!.SetValue(col, col.Width);
            }

            return;
        }

        if (_pressedButton is { } pb)
        {
            _pressedButton = null;
            var hit = HitTest(e.Location);
            if (hit.RowIndex == pb.Item1 && hit.Column == pb.Item2)
            {
                CellButtonClick?.Invoke(this, new GridCellEventArgs(pb.Item1, GetRow(pb.Item1), pb.Item2));
            }

            Invalidate();
        }

        var drag = _drag;
        var pressed = _pressedHeader;
        _drag = null;
        _pressedHeader = null;
        if (drag is { Active: true })
        {
            if (drag.OverGroupPanel)
            {
                GroupBy(drag.Column);
            }
            else if (drag.DropIndex >= 0)
            {
                int from = _columns.IndexOf(drag.Column);
                var target = drag.DropIndex < _visibleColumns.Count ? _visibleColumns[drag.DropIndex].Column : null;
                int to = target != null ? _columns.IndexOf(target) : _columns.Count - 1;
                if (target != null && to > from)
                {
                    to--;
                }

                if (from >= 0 && to >= 0)
                {
                    _columns.Move(from, to);
                }
            }

            Invalidate();
            return;
        }

        if (pressed != null && HitTest(e.Location).Column == pressed && _allowSort && pressed.AllowSort && !_virtual)
        {
            var next = pressed.SortOrder == GridSortOrder.Ascending ? GridSortOrder.Descending : GridSortOrder.Ascending;
            if (ModifierKeys.HasFlag(Keys.Control) && pressed.SortOrder != GridSortOrder.None)
            {
                next = GridSortOrder.None;
            }

            SortBy(pressed, next, addToExisting: ModifierKeys.HasFlag(Keys.Shift));
        }

        Invalidate();
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (DesignMode || e.Button != MouseButtons.Left)
        {
            return;
        }

        var hit = HitTest(e.Location);
        if (hit.Area != HitArea.Cell || hit.Column == null)
        {
            return;
        }

        CellDoubleClick?.Invoke(this, new GridCellEventArgs(hit.RowIndex, GetRow(hit.RowIndex), hit.Column));
        if (CanEdit(hit.Column) && hit.Column.EffectiveKind is not (GridColumnKind.CheckBox or GridColumnKind.Button) && _editor == null)
        {
            BeginEdit();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (CardMode)
        {
            _cardScroll = Math.Clamp(
                _cardScroll - Math.Sign(e.Delta) * S(48) * Math.Max(1, SystemInformation.MouseWheelScrollLines) / 2,
                0,
                Math.Max(0, _vbar.MaxValue));
            UpdateScrollBars();
            Invalidate();
            return;
        }

        if (ModifierKeys.HasFlag(Keys.Shift) && _hbar.Visible)
        {
            _scrollX = Math.Clamp(_scrollX - Math.Sign(e.Delta) * S(60), 0, _hbar.MaxValue);
        }
        else
        {
            _topRow = Math.Clamp(_topRow - Math.Sign(e.Delta) * SystemInformation.MouseWheelScrollLines, 0, _vbar.MaxValue);
        }

        UpdateScrollBars();
        PositionEditor();
        Invalidate();
    }

    private void StartResize(XGridColumn c, int x)
    {
        _resizing = c;
        _resizeStartX = x;
        _resizeStartW = _visibleColumns.First(l => l.Column == c).Width;
    }

    private bool IsColumnSelectedInDesigner(XGridColumn c) =>
        GetService(typeof(ISelectionService)) is ISelectionService s && s.GetComponentSelected(c);

    #endregion

    /// <summary>
    /// Opens the Excel-style filter drop-down for a column.
    /// </summary>
    public void ShowFilterPopup(XGridColumn col)
    {
        var lay = _visibleColumns.FirstOrDefault(l => l.Column == col);
        if (lay == null)
        {
            return;
        }

        var popup = new GridFilterPopup(this, col);
        int x = Math.Max(0, Math.Min(ColLeft(lay) + lay.Width - popup.Width, Width - popup.Width));
        popup.Show(this, new Point(x, _headerRect.Bottom));
    }

    #region Header menu

    private void ShowHeaderMenu(XGridColumn col, Point at)
    {
        var m = new XContextMenuStrip();
        m.Closed += (_, _) => BeginInvoke(m.Dispose);
        void Add(string text, Action a, bool enabled = true, bool check = false) =>
            m.Items.Add(new ToolStripMenuItem(text, null, (_, _) => a())
            {
                Enabled = enabled,
                Checked = check
            });
        bool sortable = _allowSort && col.AllowSort && !_virtual;
        Add("Sort Ascending", () => SortBy(col, GridSortOrder.Ascending), sortable, col.SortOrder == GridSortOrder.Ascending);
        Add("Sort Descending", () => SortBy(col, GridSortOrder.Descending), sortable, col.SortOrder == GridSortOrder.Descending);
        Add("Clear Sorting", ClearSorting, _columns.Any(c => c.SortOrder != GridSortOrder.None));
        m.Items.Add(new ToolStripSeparator());
        if (col.GroupIndex >= 0)
        {
            Add("Ungroup", () => Ungroup(col));
        }
        else
        {
            Add("Group By This Column", () => GroupBy(col), _allowGroup && col.AllowGroup && !_virtual);
        }

        if (col.EffectiveKind == GridColumnKind.Date && col.GroupIndex >= 0)
        {
            var sub = new ToolStripMenuItem("Group Interval");
            foreach (var gi in Enum.GetValues<GridGroupInterval>())
            {
                sub.DropDownItems.Add(new ToolStripMenuItem(
                    gi.ToString(),
                    null,
                    (_, _) => col.GroupInterval = gi)
                { Checked = col.GroupInterval == gi });
            }

            m.Items.Add(sub);
        }

        Add("Show Group Panel", () => ShowGroupPanel = !ShowGroupPanel, true, _showGroupPanel);
        Add("Full Expand", ExpandAllGroups, _columns.Any(c => c.GroupIndex >= 0));
        Add("Full Collapse", CollapseAllGroups, _columns.Any(c => c.GroupIndex >= 0));
        m.Items.Add(new ToolStripSeparator());
        Add("Show Filter Row", () => ShowFilterRow = !ShowFilterRow, true, _showFilterRow);
        Add("Show Search Panel", () => ShowSearchPanel = !ShowSearchPanel, true, _showSearch);
        Add("Filter Values…", () => ShowFilterPopup(col), HasFilterButton(col));
        Add("Clear Filters", ClearFilters, _columns.Any(c => c.IsFiltered) || _search.Length > 0);
        Add("Merge Equal Cells", () => col.MergeCells = !col.MergeCells, true, col.MergeCells);
        var summary = new ToolStripMenuItem("Summary");
        foreach (var st in Enum.GetValues<GridSummaryType>())
        {
            summary.DropDownItems.Add(new ToolStripMenuItem(st.ToString(), null, (_, _) =>
            {
                col.Summary = st;
                if (st != GridSummaryType.None)
                {
                    ShowFooter = true;
                }
            })
            {
                Checked = col.Summary == st
            });
        }

        m.Items.Add(summary);
        m.Items.Add(ConditionalFormattingMenu(col));
        var view = new ToolStripMenuItem("View");
        foreach (var vs in Enum.GetValues<GridViewStyle>())
        {
            var v = vs;
            view.DropDownItems.Add(new ToolStripMenuItem(vs.ToString(), null, (_, _) => ViewStyle = v) { Checked = _viewStyle == vs });
        }

        m.Items.Add(view);
        Add("Show Footer", () => ShowFooter = !ShowFooter, true, _showFooter);
        m.Items.Add(new ToolStripSeparator());
        Add("Best Fit", () => BestFit(col));
        Add("Best Fit (all columns)", () => BestFitColumns());
        Add(col.Fixed ? "Unfreeze Column" : "Freeze Column", () => col.Fixed = !col.Fixed);
        Add("Hide Column", () => col.Visible = false, _columns.Count(c => c.Visible) > 1);
        var chooser = new ToolStripMenuItem("Columns");
        foreach (var c in _columns)
        {
            var cc = c;
            chooser.DropDownItems.Add(new ToolStripMenuItem(c.DisplayCaption, null, (_, _) => cc.Visible = !cc.Visible)
            {
                Checked = c.Visible,
                CheckOnClick = false
            });
        }

        m.Items.Add(chooser);
        m.Show(this, at);
    }

    #endregion

    #region Best fit

    public void BestFit(XGridColumn col) => BestFitCore(col, sampleOnly: false);

    public void BestFitColumns(bool sampleOnly = false)
    {
        BeginUpdateInternal();
        foreach (var c in _columns.Where(c => c.Visible))
        {
            BestFitCore(c, sampleOnly);
        }

        EndUpdateInternal();
        OnLayoutChanged();
    }

    private void BestFitCore(XGridColumn col, bool sampleOnly)
    {
        if (!IsHandleCreated && !sampleOnly)
        {
        }

        using var g = CreateGraphics();
        int w = TextRenderer.MeasureText(g, col.DisplayCaption, _headerFont ?? Font).Width + S(_cellPadding) * 2 + S(20);
        IEnumerable<int> rows = sampleOnly
            ? Enumerable.Range(0, Math.Min(RowCount, 200))
            : _view.Skip(_topRow).Take(VisibleCapacity + 200).Where(r => r.IsData).Select(r => r.DataIndex);
        switch (col.EffectiveKind)
        {
            case GridColumnKind.CheckBox or GridColumnKind.Image:
                w = Math.Max(w, S(60));
                break;
            case GridColumnKind.Progress:
                w = Math.Max(w, S(140));
                break;
            default:
                foreach (int r in rows)
                {
                    w = Math.Max(
                        w,
                        TextRenderer.MeasureText(
                            g,
                            col.FormatValue(GetCellValue(r, col)),
                            col.Font ?? Font,
                            Size.Empty,
                            TextFormatFlags.NoPadding).Width + S(_cellPadding) * 2 + S(4));
                }

                break;
        }

        col.Width = Math.Min((int)Math.Round(w * 96f / DeviceDpi), 480);
    }

    #endregion

    #region Keyboard

    protected override bool IsInputKey(Keys keyData)
    {
        var k = keyData & Keys.KeyCode;
        return k is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or Keys.Enter
            || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _view.Count == 0 && e.KeyCode != Keys.F2)
        {
            return;
        }

        bool shift = e.Shift;
        bool ctrl = e.Control;
        if (CardMode && CardKeyDown(e))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        int cap = VisibleCapacity;
        var cur = _focusView >= 0 && _focusView < _view.Count ? _view[_focusView] : default;
        bool handled = true;
        switch (e.KeyCode)
        {
            case Keys.Up:
                SetFocus(_focusView - 1, _focusCol, select: !ctrl, extend: shift);
                break;
            case Keys.Down:
                SetFocus(_focusView + 1, _focusCol, select: !ctrl, extend: shift);
                break;
            case Keys.PageUp:
                SetFocus(_focusView - cap, _focusCol, select: true, extend: shift);
                break;
            case Keys.PageDown:
                SetFocus(_focusView + cap, _focusCol, select: true, extend: shift);
                break;
            case Keys.Home when ctrl:
                SetFocus(0, _focusCol, select: true, extend: shift);
                break;
            case Keys.End when ctrl:
                SetFocus(_view.Count - 1, _focusCol, select: true, extend: shift);
                break;
            case Keys.Home:
                SetFocus(_focusView, 0, select: false);
                break;
            case Keys.End:
                SetFocus(_focusView, _visibleColumns.Count - 1, select: false);
                break;
            case Keys.Left when cur.IsGroup:
                SetExpanded(cur.Group!, false);
                break;
            case Keys.Right when cur.IsGroup:
                SetExpanded(cur.Group!, true);
                break;
            case Keys.Add when cur.IsGroup:
                SetExpanded(cur.Group!, true);
                break;
            case Keys.Subtract when cur.IsGroup:
                SetExpanded(cur.Group!, false);
                break;
            case Keys.Add when cur.IsData && HasDetails:
                ExpandDetail(cur.DataIndex);
                break;
            case Keys.Subtract when cur.IsData && HasDetails:
                CollapseDetail(cur.DataIndex);
                break;
            case Keys.Left:
                SetFocus(_focusView, _focusCol - 1, select: false);
                break;
            case Keys.Right:
                SetFocus(_focusView, _focusCol + 1, select: false);
                break;
            case Keys.Enter when cur.IsGroup:
                SetExpanded(cur.Group!, !IsExpanded(cur.Group!));
                break;
            case Keys.Enter:
            case Keys.F2:
                if (!BeginEdit())
                {
                    handled = e.KeyCode == Keys.F2;
                }

                break;
            case Keys.Space when FocusedColumn is { } fc
                && fc.EffectiveKind == GridColumnKind.CheckBox
                && CanEdit(fc)
                && FocusedRowIndex >= 0:
                ToggleCheck(FocusedRowIndex, fc);
                break;
            case Keys.Space when ctrl && FocusedRowIndex >= 0:
                SetFocus(_focusView, _focusCol, select: true, toggle: true);
                break;
            case Keys.A when ctrl:
                SelectAll();
                break;
            case Keys.C when ctrl:
                CopySelection(shift);
                break;
            case Keys.Delete when _allowDelete && !_readOnly:
                DeleteSelectedRows();
                break;
            case Keys.Escape when _search.Length > 0 || _columns.Any(c => c.IsFiltered):
                ClearFilters();
                break;
            default:
                handled = false;
                break;
        }

        if (handled)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (e.Handled || char.IsControl(e.KeyChar) || e.KeyChar == ' ')
        {
            return;
        }

        if (FocusedColumn is { } c && c.EffectiveKind is GridColumnKind.Text or GridColumnKind.Number && CanEdit(c) && FocusedRowIndex >= 0)
        {
            BeginEdit(e.KeyChar.ToString());
            e.Handled = true;
        }
    }

    /// <summary>
    /// Removes the selected rows from the list (raises RowsDeleting first).
    /// </summary>
    public void DeleteSelectedRows()
    {
        if (_list == null || _list.IsReadOnly || _list.IsFixedSize)
        {
            return;
        }

        var rows = SelectedRowIndexes.OrderByDescending(i => i).ToList();
        if (rows.Count == 0)
        {
            return;
        }

        var args = new GridRowsDeletingEventArgs(rows);
        RowsDeleting?.Invoke(this, args);
        if (args.Cancel)
        {
            return;
        }

        BeginUpdateInternal();
        foreach (int i in rows)
        {
            _list.RemoveAt(i);
        }

        _selected.Clear();
        EndUpdateInternal();
        RebuildView();
    }

    /// <summary>
    /// Adds a new item through IBindingList.AddNew and starts editing it.
    /// </summary>
    public void AddNewRow()
    {
        if (!CanAddRows || _list is not IBindingList bl)
        {
            return;
        }

        var item = bl.AddNew();
        (bl as ICancelAddNew)?.EndNew(bl.IndexOf(item));
        RebuildView();
        int idx = bl.IndexOf(item);
        FocusedRowIndex = idx;
        _focusCol = Math.Max(0, _visibleColumns.FindIndex(c => CanEdit(c.Column)));
        BeginEdit();
    }

    #endregion

    #region Editing

    private bool CanEdit(XGridColumn c) =>
        !_readOnly && !c.ReadOnly && c.EffectiveKind is not (GridColumnKind.Progress
            or GridColumnKind.Image
            or GridColumnKind.Button) && !DesignMode
        && (c.IsBound ? !c._prop!.IsReadOnly : CellValuePushed != null);

    private void ToggleCheck(int row, XGridColumn c)
    {
        var v = GetCellValue(row, c);
        bool on = v is bool b && b;
        TryCommitValue(row, c, !on, (!on).ToString());
    }

    /// <summary>
    /// Starts editing the focused cell. Returns false if it isn't editable.
    /// </summary>
    public bool BeginEdit(string? initialText = null)
    {
        CommitEdit();
        var col = FocusedColumn;
        int row = FocusedRowIndex;
        if (col == null || row < 0 || !CanEdit(col) || col.EffectiveKind == GridColumnKind.CheckBox)
        {
            return false;
        }

        EnsureVisible(_focusView, _focusCol);
        var value = GetCellValue(row, col);
        var t = Theme;
        Control editor;
        switch (col.EffectiveKind)
        {
            case GridColumnKind.ComboBox:
                {
                    var cb = new XComboBox { CornerRadius = 0 };
                    cb.Items.AddRange(col.EffectiveComboItems);
                    cb.SelectedItem = col.FormatValue(value);
                    cb.SelectionChangeCommitted += (_, _) => BeginInvoke(() => CommitEdit());
                    cb.KeyDown += EditorKeyDown;
                    editor = cb;
                    break;
                }

            case GridColumnKind.Date:
                {
                    var dp = new DateTimePicker
                    {
                        Format = DateTimePickerFormat.Short,
                        CalendarMonthBackground = t.Surface,
                        CalendarForeColor = t.Text
                    };
                    if (value is DateTime d && d >= dp.MinDate && d <= dp.MaxDate)
                    {
                        dp.Value = d;
                    }
                    else if (value is DateOnly dOnly)
                    {
                        dp.Value = dOnly.ToDateTime(TimeOnly.MinValue);
                    }

                    dp.KeyDown += EditorKeyDown;
                    editor = dp;
                    break;
                }

            default:
                {
                    var tb = new TextBox
                    {
                        BorderStyle = BorderStyle.None,
                        Text = initialText ?? (value is IFormattable f && col.EffectiveKind == GridColumnKind.Number
                            ? f.ToString(null, CultureInfo.CurrentCulture)
                            : col.FormatValue(value)),
                        TextAlign = col.Alignment,
                        Font = col.Font ?? Font,
                    };
                    tb.KeyDown += EditorKeyDown;
                    editor = tb;
                    break;
                }
        }

        _editor = editor;
        _editRow = row;
        _editCol = col;
        _editingFilter = false;
        ApplyEditorTheme();
        Controls.Add(editor);
        PositionEditor();
        editor.Focus();
        if (editor is TextBox box)
        {
            if (initialText != null)
            {
                box.SelectionStart = box.TextLength;
            }
            else
            {
                box.SelectAll();
            }
        }

        if (editor is XComboBox combo)
        {
            combo.DroppedDown = true;
        }

        editor.LostFocus += (_, _) =>
        {
            if (_editor == editor && !ContainsFocus)
            {
                BeginInvoke(() => CommitEdit());
            }
        };
        Invalidate();
        return true;
    }

    private void BeginFilterEdit(XGridColumn col)
    {
        CommitEdit();
        var tb = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Text = col.FilterText,
            Font = Font
        };
        tb.TextChanged += (_, _) => col.FilterText = tb.Text;
        tb.KeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Enter or Keys.Down)
            {
                CommitEdit();
                Focus();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                tb.Text = "";
                CommitEdit();
                Focus();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Tab)
            {
                int i = LayoutIndex(col) + (e.Shift ? -1 : 1);
                CommitEdit();
                if (i >= 0 && i < _visibleColumns.Count)
                {
                    BeginFilterEdit(_visibleColumns[i].Column);
                }

                e.Handled = e.SuppressKeyPress = true;
            }
        };
        tb.LostFocus += (_, _) =>
        {
            if (_editor == tb)
            {
                BeginInvoke(() =>
                {
                    if (_editor == tb)
                    {
                        CommitEdit();
                    }
                });
            }
        };
        _editor = tb;
        _editCol = col;
        _editRow = -1;
        _editingFilter = true;
        ApplyEditorTheme();
        Controls.Add(tb);
        PositionEditor();
        tb.Focus();
        tb.SelectionStart = tb.TextLength;
    }

    private void ApplyEditorTheme()
    {
        if (_editor == null)
        {
            return;
        }

        var t = Theme;
        _editor.BackColor = _editingFilter ? _filterBack.Or(ColorUtil.Blend(RowBack, t.Accent, 0.04f)) : t.InputBack;
        _editor.ForeColor = t.Text;
    }

    private void PositionEditor()
    {
        if (_editor == null || _editCol == null)
        {
            return;
        }

        int li = LayoutIndex(_editCol);
        if (li < 0)
        {
            CancelEdit();
            return;
        }

        var lay = _visibleColumns[li];
        Rectangle cell;
        if (_editingFilter)
        {
            cell = new Rectangle(ColLeft(lay), _filterRect.Top, lay.Width, _filterRect.Height);
        }
        else
        {
            int vi = _view.FindIndex(r => r.IsData && r.DataIndex == _editRow);
            if (vi < 0 || vi < _topRow || vi >= _topRow + VisibleCapacity)
            {
                _editor.Visible = false;
                return;
            }

            cell = CellBounds(vi, lay);
        }

        _editor.Visible = true;
        if (_editor is TextBox tb)
        {
            int h = tb.PreferredHeight;
            _editor.SetBounds(
                cell.Left + S(_cellPadding),
                cell.Top + (cell.Height - h) / 2,
                Math.Max(10, cell.Width - S(_cellPadding) * 2),
                h);
        }
        else
        {
            _editor.SetBounds(cell.Left + 1, cell.Top + 1, cell.Width - 2, cell.Height - 2);
        }
    }

    private void EditorKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Escape:
                CancelEdit();
                Focus();
                break;
            case Keys.Enter:
                if (CommitEdit())
                {
                    Focus();
                    SetFocus(_focusView + 1, _focusCol, select: true);
                }

                break;
            case Keys.Tab:
                if (CommitEdit())
                {
                    Focus();
                    int next = _focusCol + (e.Shift ? -1 : 1);
                    if (next >= 0 && next < _visibleColumns.Count)
                    {
                        SetFocus(_focusView, next, select: false);
                        BeginEdit();
                    }
                }

                break;
            case Keys.Up when sender is TextBox:
                if (CommitEdit())
                {
                    Focus();
                    SetFocus(_focusView - 1, _focusCol, select: true);
                }

                break;
            case Keys.Down when sender is TextBox:
                if (CommitEdit())
                {
                    Focus();
                    SetFocus(_focusView + 1, _focusCol, select: true);
                }

                break;
            default:
                return;
        }

        e.Handled = e.SuppressKeyPress = true;
    }

    /// <summary>
    /// Commits the active editor. Returns false if validation failed (editor stays open).
    /// </summary>
    public bool CommitEdit()
    {
        if (_editor == null || _editCol == null)
        {
            return true;
        }

        var editor = _editor;
        if (_editingFilter)
        {
            CloseEditor();
            return true;
        }

        string text = editor switch
        {
            XComboBox cb => cb.SelectedItem as string ?? cb.Text,
            DateTimePicker dp => dp.Value.ToString(CultureInfo.CurrentCulture),
            _ => editor.Text,
        };
        object? value;
        try
        {
            value = ConvertEditValue(_editCol, editor, text);
        }
        catch (Exception ex) when (ex is FormatException
            or InvalidCastException
            or ArgumentException
            or NotSupportedException
            or OverflowException)
        {
            ShowEditError($"'{text}' is not a valid {(Nullable.GetUnderlyingType(_editCol.DataType ?? typeof(string)) ?? _editCol.DataType)?.Name ?? "value"}.");
            return false;
        }

        if (!TryCommitValue(_editRow, _editCol, value, text))
        {
            return false;
        }

        CloseEditor();
        return true;
    }

    private bool TryCommitValue(int row, XGridColumn col, object? value, string text)
    {
        var args = new GridCellValidatingEventArgs(row, GetRow(row), col, value, text);
        CellValidating?.Invoke(this, args);
        if (args.Cancel)
        {
            ShowEditError(args.ErrorText ?? "Invalid value.");
            return false;
        }

        try
        {
            SetCellValue(row, col, args.NewValue);
        }
        catch (Exception ex) when (ex is ArgumentException
            or InvalidCastException
            or FormatException
            or System.Data.ConstraintException
            or System.Data.NoNullAllowedException)
        {
            ShowEditError(ex.Message);
            return false;
        }

        return true;
    }

    private static object? ConvertEditValue(XGridColumn col, Control editor, string text)
    {
        var type = col.DataType;
        if (editor is DateTimePicker dp)
        {
            var u = Nullable.GetUnderlyingType(type ?? typeof(DateTime)) ?? type;
            return u == typeof(DateOnly)
                ? DateOnly.FromDateTime(dp.Value)
                : u == typeof(DateTimeOffset) ? new DateTimeOffset(dp.Value) : dp.Value.Date;
        }

        if (type == null || type == typeof(object) || type == typeof(string))
        {
            return text;
        }

        var under = Nullable.GetUnderlyingType(type);
        if (text.Length == 0 && (under != null || !type.IsValueType))
        {
            return null;
        }

        var target = under ?? type;
        if (target.IsEnum)
        {
            return Enum.Parse(target, text, true);
        }

        return TypeDescriptor.GetConverter(target).ConvertFromString(null, CultureInfo.CurrentCulture, text);
    }

    private void ShowEditError(string message)
    {
        if (_editor == null)
        {
            XMessageBox.Show(FindForm(), message, "Invalid value", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _editor.BackColor = ColorUtil.Blend(Theme.InputBack, Theme.Danger, 0.25f);
        Tip.ShowAt(message, this, new Point(_editor.Left, _editor.Bottom + S(6)), 3000);
        _editor.Focus();
    }

    public void CancelEdit() => CloseEditor();

    private void CloseEditor()
    {
        if (_editor == null)
        {
            return;
        }

        var e = _editor;
        _editor = null;
        _editCol = null;
        _editRow = -1;
        _editingFilter = false;
        Controls.Remove(e);
        e.Dispose();
        _tip?.Hide(this);
        Invalidate();
    }

    #endregion
}
