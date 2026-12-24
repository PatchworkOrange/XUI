using System.Collections.ObjectModel;

namespace XUI.Ribbon;

public sealed class RibbonGalleryItemCollection : Collection<RibbonGalleryItem>
{
    private readonly XRibbonGallery _owner;

    internal RibbonGalleryItemCollection(XRibbonGallery owner)
    {
        _owner = owner;
    }

    public RibbonGalleryItem Add(string caption, Image? image = null, string group = "")
    {
        RibbonGalleryItem ribbonGalleryItem = new RibbonGalleryItem(caption, image, group);
        Add(ribbonGalleryItem);
        return ribbonGalleryItem;
    }

    public void AddRange(IEnumerable<RibbonGalleryItem> items)
    {
        foreach (RibbonGalleryItem item in items)
        {
            item.Owner = _owner;
            base.InsertItem(Count, item);
        }

        _owner.OnItemsChanged();
    }

    protected override void InsertItem(int index, RibbonGalleryItem item)
    {
        item.Owner = _owner;
        base.InsertItem(index, item);
        _owner.OnItemsChanged();
    }

    protected override void SetItem(int index, RibbonGalleryItem item)
    {
        base[index].Owner = null;
        item.Owner = _owner;
        base.SetItem(index, item);
        _owner.OnItemsChanged();
    }

    protected override void RemoveItem(int index)
    {
        RibbonGalleryItem ribbonGalleryItem = base[index];
        ribbonGalleryItem.Owner = null;
        base.RemoveItem(index);
        if (_owner.SelectedItem == ribbonGalleryItem)
        {
            _owner.SelectedItem = null;
        }

        _owner.OnItemsChanged();
    }

    protected override void ClearItems()
    {
        using (IEnumerator<RibbonGalleryItem> enumerator = GetEnumerator())
        {
            while (enumerator.MoveNext())
            {
                RibbonGalleryItem current = enumerator.Current;
                current.Owner = null;
            }
        }

        base.ClearItems();
        _owner.SelectedItem = null;
        _owner.OnItemsChanged();
    }
}
