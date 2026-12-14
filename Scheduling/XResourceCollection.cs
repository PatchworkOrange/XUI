using System.Collections.ObjectModel;

namespace XUI.Scheduling;

public sealed class XResourceCollection : Collection<XResource>
{
    private readonly XScheduler _owner;

    internal XResourceCollection(XScheduler owner) => _owner = owner;

    public XResource Add(object id, string name, int colorSlot = -1)
    {
        var r = new XResource(id, name, colorSlot);
        Add(r);
        return r;
    }

    public XResource? Find(object? id) => id == null ? null : this.FirstOrDefault(r => Equals(r.Id, id));

    protected override void InsertItem(int index, XResource item)
    {
        item.Owner = _owner;
        base.InsertItem(index, item);
        _owner.OnResourcesChanged();
    }

    protected override void SetItem(int index, XResource item)
    {
        this[index].Owner = null;
        item.Owner = _owner;
        base.SetItem(index, item);
        _owner.OnResourcesChanged();
    }

    protected override void RemoveItem(int index)
    {
        this[index].Owner = null;
        base.RemoveItem(index);
        _owner.OnResourcesChanged();
    }

    protected override void ClearItems()
    {
        foreach (var r in this)
        {
            r.Owner = null;
        }

        base.ClearItems();
        _owner.OnResourcesChanged();
    }
}
