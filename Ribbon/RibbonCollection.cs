using System.Collections.ObjectModel;

namespace XUI.Ribbon;

public sealed class RibbonCollection<T> : Collection<T> where T : class
{
    private readonly Action<T> _attach;

    private readonly Action<T> _detach;

    private readonly Action _changed;

    internal RibbonCollection(Action<T> attach, Action<T> detach, Action changed)
    {
        _attach = attach;
        _detach = detach;
        _changed = changed;
    }

    protected override void InsertItem(int index, T item)
    {
        if (!Contains(item))
        {
            base.InsertItem(index, item);
            _attach(item);
            _changed();
        }
    }

    protected override void RemoveItem(int index)
    {
        T obj = base[index];
        base.RemoveItem(index);
        _detach(obj);
        _changed();
    }

    protected override void SetItem(int index, T item)
    {
        _detach(base[index]);
        base.SetItem(index, item);
        _attach(item);
        _changed();
    }

    protected override void ClearItems()
    {
        List<T> list = this.ToList();
        base.ClearItems();
        foreach (T item in list)
        {
            _detach(item);
        }

        _changed();
    }

    public void AddRange(params T[] items)
    {
        foreach (T item in items)
        {
            Add(item);
        }
    }

    public void Reorder(IList<T> order)
    {
        if (order.Count != Count || order.Any((T i) => !Contains(i)))
        {
            throw new ArgumentException("The new order must hold exactly the current items.");
        }

        List<T> list = order.ToList();
        base.ClearItems();
        foreach (T item in list)
        {
            base.InsertItem(Count, item);
        }

        _changed();
    }

    public void Move(T item, int index)
    {
        List<T> list = this.ToList();
        if (list.Remove(item))
        {
            list.Insert(Math.Clamp(index, 0, list.Count), item);
            Reorder(list);
        }
    }
}
