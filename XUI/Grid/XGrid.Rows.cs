using System.ComponentModel;

namespace XUI.Grid;

public partial class XGrid
{
    private bool _allowRowDrag;
    private bool _rowDragArmed;
    private bool _deferredSelect;
    private Point _rowDragStart;
    private int _dropView = -1;

    /// <summary>
    /// Raised when rows are dropped on this grid (from itself or another XGrid). Cancel or set Handled.
    /// </summary>
    public event EventHandler<GridRowDropEventArgs>? RowsDropping;

    [Category("Options"), DefaultValue(false), Description("Drag rows to reorder them (unsorted, ungrouped list) or onto another XGrid.")]
    public bool AllowRowDrag
    {
        get => _allowRowDrag;
        set
        {
            _allowRowDrag = value;
            AllowDrop = value;
        }
    }

    /// <summary>
    /// Reordering is only meaningful when the display order is the list order.
    /// </summary>
    private bool CanReorderRows =>
        _list is { IsReadOnly: false, IsFixedSize: false } && !_virtual &&
        !_columns.Any(c => c.SortOrder != GridSortOrder.None || c.GroupIndex >= 0) && _expandedDetails.Count == 0;

    private void StartRowDrag()
    {
        var rows = SelectedRowIndexes;
        if (rows.Count == 0)
        {
            return;
        }

        var data = new GridRowDragData(this, rows, rows.Select(GetRow).ToList());
        var obj = new DataObject();
        obj.SetData(typeof(GridRowDragData), data);
        obj.SetText(ToDelimited("\t", false, selectedOnly: true, csv: false));
        DoDragDrop(obj, DragDropEffects.Move | DragDropEffects.Copy);
        _dropView = -1;
        Invalidate();
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        if (e.Data?.GetData(typeof(GridRowDragData)) is not GridRowDragData data)
        {
            return;
        }

        bool self = data.Source == this;
        if (self && !CanReorderRows && RowsDropping == null)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        e.Effect = self ? DragDropEffects.Move : DragDropEffects.Copy;
        var p = PointToClient(new Point(e.X, e.Y));
        int vi = _topRow + (int)Math.Round((p.Y - _rowsRect.Top) / (double)RowH);
        int newDrop = Math.Clamp(vi, 0, _view.Count);
        // auto-scroll near edges
        if (p.Y < _rowsRect.Top + RowH && _topRow > 0)
        {
            _topRow--;
            UpdateScrollBars();
        }
        else if (p.Y > _rowsRect.Bottom - RowH && _topRow < _vbar.MaxValue)
        {
            _topRow++;
            UpdateScrollBars();
        }

        if (newDrop != _dropView)
        {
            _dropView = newDrop;
            Invalidate();
        }
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        _dropView = -1;
        Invalidate();
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        int dropView = _dropView;
        _dropView = -1;
        Invalidate();
        if (e.Data?.GetData(typeof(GridRowDragData)) is not GridRowDragData data)
        {
            return;
        }

        int target = dropView >= 0 && dropView < _view.Count
            ? _view.Skip(dropView).FirstOrDefault(v => v.IsData, new ViewRow(RowCount, null)).DataIndex
            : RowCount;
        var args = new GridRowDropEventArgs(data, target);
        RowsDropping?.Invoke(this, args);
        if (args.Cancel || args.Handled || data.Source != this || !CanReorderRows || _list == null)
        {
            return;
        }

        MoveRows(data.RowIndexes, target);
    }

    /// <summary>
    /// Moves list items (by data index) so they sit before <paramref name="target"/>.
    /// </summary>
    public void MoveRows(IReadOnlyList<int> rows, int target)
    {
        if (_list is not { IsReadOnly: false, IsFixedSize: false } list)
        {
            return;
        }

        var sorted = rows.Distinct().OrderBy(i => i).ToList();
        var items = sorted.Select(i => list[i]).ToList();
        BeginUpdateInternal();
        for (int k = sorted.Count - 1; k >= 0; k--)
        {
            list.RemoveAt(sorted[k]);
        }

        int insertAt = target - sorted.Count(i => i < target);
        insertAt = Math.Clamp(insertAt, 0, list.Count);
        for (int k = 0; k < items.Count; k++)
        {
            list.Insert(insertAt + k, items[k]);
        }

        _selected.Clear();
        for (int k = 0; k < items.Count; k++)
        {
            _selected.Add(insertAt + k);
        }

        EndUpdateInternal();
        RebuildView();
        FocusedRowIndex = insertAt;
        for (int k = 0; k < items.Count; k++)
        {
            _selected.Add(insertAt + k);
        }

        Invalidate();
    }

    private void PaintDropIndicator(Graphics g)
    {
        if (_dropView < 0)
        {
            return;
        }

        int y = _rowsRect.Top + (_dropView - _topRow) * RowH;
        if (y < _rowsRect.Top - 2 || y > _rowsRect.Bottom + 2)
        {
            return;
        }

        using var b = new SolidBrush(Theme.Accent);
        g.FillRectangle(b, _indicatorW, y - S(1), _rowsRect.Width - _indicatorW, S(3));
    }
}
