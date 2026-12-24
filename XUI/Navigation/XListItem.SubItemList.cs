using System.Collections.ObjectModel;

namespace XUI.Navigation;

public partial class XListItem
{
    public sealed class SubItemList(XListItem item) : Collection<string>
    {
        protected override void InsertItem(int index, string value)
        {
            base.InsertItem(index, value ?? "");
            item.Changed();
        }

        protected override void SetItem(int index, string value)
        {
            base.SetItem(index, value ?? "");
            item.Changed();
        }

        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            item.Changed();
        }

        protected override void ClearItems()
        {
            base.ClearItems();
            item.Changed();
        }

        public void AddRange(params string[] values)
        {
            foreach (var v in values)
            {
                Add(v);
            }
        }
    }
}
