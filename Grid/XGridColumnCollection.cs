using System.Collections.ObjectModel;

namespace XUI.Grid;

/// <summary>
/// The grid's columns, in display order.
/// </summary>
public sealed class XGridColumnCollection : Collection<XGridColumn>
{
    private readonly XGrid _grid;

    internal XGridColumnCollection(XGrid grid) => _grid = grid;

    public XGridColumn? this[string name] =>
        this.FirstOrDefault(c => string.Equals(c.FieldName, name, StringComparison.OrdinalIgnoreCase))
        ?? this.FirstOrDefault(c => string.Equals(c.Site?.Name ?? c.Caption, name, StringComparison.OrdinalIgnoreCase));

    public XGridColumn Add(string fieldName, string? caption = null, int width = 120)
    {
        var c = new XGridColumn(fieldName, caption) { Width = width };
        Add(c);
        return c;
    }

    public void AddRange(params XGridColumn[] columns)
    {
        _grid.BeginUpdateInternal();
        foreach (var c in columns)
        {
            Add(c);
        }

        _grid.EndUpdateInternal();
    }

    public void Move(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= Count || to >= Count)
        {
            return;
        }

        var c = this[from];
        base.RemoveItem(from);
        base.InsertItem(to, c);
        _grid.OnColumnsChanged(false);
    }

    protected override void InsertItem(int index, XGridColumn item)
    {
        base.InsertItem(index, item);
        item._grid = _grid;
        _grid.OnColumnsChanged(true);
    }

    protected override void RemoveItem(int index)
    {
        this[index]._grid = null;
        base.RemoveItem(index);
        _grid.OnColumnsChanged(true);
    }

    protected override void SetItem(int index, XGridColumn item)
    {
        this[index]._grid = null;
        base.SetItem(index, item);
        item._grid = _grid;
        _grid.OnColumnsChanged(true);
    }

    protected override void ClearItems()
    {
        foreach (var c in this)
        {
            c._grid = null;
        }

        base.ClearItems();
        _grid.OnColumnsChanged(true);
    }
}
