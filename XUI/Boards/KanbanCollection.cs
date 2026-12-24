using System.Collections.ObjectModel;

namespace XUI.Boards;

/// <summary>
/// Collection that keeps Owner set and tells the board.
/// </summary>
public sealed class KanbanCollection<T> : Collection<T> where T : class
{
    private readonly XKanban _owner;
    private readonly Action<T, XKanban?> _setOwner;
    private bool _bulk;

    internal KanbanCollection(XKanban owner, Action<T, XKanban?> setOwner)
    {
        _owner = owner;
        _setOwner = setOwner;
    }

    public void AddRange(IEnumerable<T> items)
    {
        _bulk = true;

        try
        {
            foreach (var i in items)
            {
                Add(i);
            }
        }
        finally
        {
            _bulk = false;
            _owner.OnItemsChanged();
        }
    }

    /// <summary>
    /// Moves an item to a new index without removing it from the board.
    /// </summary>
    public void Move(int from, int to)
    {
        if (from == to)
        {
            return;
        }

        var item = this[from];
        base.RemoveItem(from);
        base.InsertItem(Math.Clamp(to, 0, Count), item);

        _owner.OnItemsChanged();
    }

    protected override void InsertItem(int index, T item)
    {
        _setOwner(item, _owner);
        base.InsertItem(index, item);

        if (!_bulk)
        {
            _owner.OnItemsChanged();
        }
    }

    protected override void SetItem(int index, T item)
    {
        _setOwner(this[index], null);
        _setOwner(item, _owner);
        base.SetItem(index, item);

        _owner.OnItemsChanged();
    }

    protected override void RemoveItem(int index)
    {
        var i = this[index];
        _setOwner(i, null);
        base.RemoveItem(index);

        _owner.OnItemRemoved(i);
    }

    protected override void ClearItems()
    {
        foreach (var i in this)
        {
            _setOwner(i, null);
        }

        base.ClearItems();
        _owner.OnItemRemoved(null);
    }

    internal void ReplaceAll(IEnumerable<T> items)
    {
        foreach (var i in this)
        {
            _setOwner(i, null);
        }

        base.ClearItems();
        foreach (var i in items)
        {
            _setOwner(i, _owner);
            base.InsertItem(Count, i);
        }
    }
}
