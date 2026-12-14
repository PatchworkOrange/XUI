using System.Collections;

namespace XUI.Controls;

/// <summary>
/// The item collection behind <see cref="XListBox.Items"/>; notifies the owner on every change.
/// </summary>
public sealed class XListBoxItemCollection(XListBox owner) : IList
{
    private readonly List<object?> _list = [];

    public int Count => _list.Count;
    public bool IsFixedSize => false;
    public bool IsReadOnly => false;
    public bool IsSynchronized => false;
    public object SyncRoot => ((ICollection)_list).SyncRoot;

    public object? this[int index]
    {
        get => _list[index];
        set
        {
            _list[index] = value;
            owner.ItemsChanged();
        }
    }

    public int Add(object? value)
    {
        _list.Add(value);
        owner.ItemsChanged();
        return _list.Count - 1;
    }

    public void AddRange(IEnumerable<object?> values)
    {
        _list.AddRange(values);
        owner.ItemsChanged();
    }

    public void Clear()
    {
        _list.Clear();
        owner.ItemsChanged();
    }

    public bool Contains(object? value) => _list.Contains(value);
    public int IndexOf(object? value) => _list.IndexOf(value);

    public void Insert(int index, object? value)
    {
        _list.Insert(index, value);
        owner.ItemsChanged();
    }

    public void Remove(object? value)
    {
        _list.Remove(value);
        owner.ItemsChanged();
    }

    public void RemoveAt(int index)
    {
        _list.RemoveAt(index);
        owner.ItemsChanged();
    }

    public void CopyTo(Array array, int index) => ((ICollection)_list).CopyTo(array, index);
    public IEnumerator GetEnumerator() => _list.GetEnumerator();
}
