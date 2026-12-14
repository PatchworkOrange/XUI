using System.Collections.ObjectModel;
using System.ComponentModel;

namespace XUI.Navigation;

public sealed class XGalleryItemCollection : Collection<XGalleryItem>
{
    private readonly XGallery _owner;
    private bool _bulk;

    internal XGalleryItemCollection(XGallery owner) => _owner = owner;

    public XGalleryItem Add(string caption, string glyph = "", string description = "", string group = "", Image? image = null)
    {
        var it = new XGalleryItem(caption, glyph)
        {
            Description = description,
            Group = group,
            Image = image
        };
        Add(it);
        return it;
    }

    public void AddRange(IEnumerable<XGalleryItem> items)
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

    protected override void InsertItem(int index, XGalleryItem item)
    {
        item.Owner = _owner;
        base.InsertItem(index, item);
        if (!_bulk)
        {
            _owner.OnItemsChanged();
        }
    }

    protected override void SetItem(int index, XGalleryItem item)
    {
        this[index].Owner = null;
        item.Owner = _owner;
        base.SetItem(index, item);
        _owner.OnItemRemoved(null, keepSelection: true);
    }

    protected override void RemoveItem(int index)
    {
        var it = this[index];
        it.Owner = null;
        base.RemoveItem(index);
        _owner.OnItemRemoved(it);
    }

    /// <summary>
    /// Moves an item to a new index, keeping selection and focus (for reordering).
    /// </summary>
    internal void MoveRaw(XGalleryItem item, int newIndex)
    {
        int old = IndexOf(item);
        if (old < 0)
        {
            return;
        }

        Items.RemoveAt(old);
        Items.Insert(Math.Clamp(newIndex, 0, Items.Count), item);
        _owner.OnItemsChanged();
    }

    protected override void ClearItems()
    {
        foreach (var i in this)
        {
            i.Owner = null;
        }

        base.ClearItems();
        _owner.OnItemRemoved(null);
    }
}
