using System.Collections.ObjectModel;
using System.Xml.Linq;

namespace XUI.Diagrams;

/// <summary>
/// Keeps Owner and ids set and tells the diagram.
/// </summary>
public sealed class DiagramItemCollection<T> : Collection<T> where T : DiagramItem
{
    private readonly XDiagram _owner;

    internal DiagramItemCollection(XDiagram owner) => _owner = owner;

    public void AddRange(IEnumerable<T> items)
    {
        _owner.BeginUpdate();
        foreach (var i in items)
        {
            Add(i);
        }

        _owner.EndUpdate();
    }

    protected override void InsertItem(int index, T item)
    {
        _owner.Attach(item);
        base.InsertItem(index, item);
        _owner.OnStructureChanged();
    }

    protected override void RemoveItem(int index)
    {
        var item = this[index];
        base.RemoveItem(index);
        _owner.Detach(item);
        _owner.OnStructureChanged();
    }

    protected override void SetItem(int index, T item)
    {
        _owner.Detach(this[index]);
        _owner.Attach(item);
        base.SetItem(index, item);
        _owner.OnStructureChanged();
    }

    protected override void ClearItems()
    {
        foreach (var i in this)
        {
            i.Owner = null;
        }

        base.ClearItems();
        _owner.OnStructureChanged();
    }

    /// <summary>
    /// Removes without touching connectors (undo restore).
    /// </summary>
    internal void RemoveQuiet(T item)
    {
        int i = IndexOf(item);
        if (i >= 0)
        {
            base.RemoveItem(i);
        }
    }

    /// <summary>
    /// Sets the items in this order, attaching new ones, without detaching the survivors.
    /// </summary>
    internal void ReplaceAll(IList<T> items)
    {
        var current = new HashSet<T>(this);
        base.ClearItems();
        foreach (var i in items)
        {
            if (!current.Contains(i))
            {
                _owner.Attach(i);
            }
            else
            {
                i.Owner = _owner;
            }

            base.InsertItem(Count, i);
        }

        _owner.OnStructureChanged();
    }

    /// <summary>
    /// Moves an item to the end (drawn on top) or the start (drawn below).
    /// </summary>
    public void MoveTo(T item, bool front)
    {
        if (!Remove(item))
        {
            return;
        }

        if (front)
        {
            Add(item);
        }
        else
        {
            Insert(0, item);
        }
    }
}
