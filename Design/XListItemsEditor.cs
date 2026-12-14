using System.ComponentModel.Design;

namespace XUI.Design;

public class XListItemsEditor : CollectionEditor
{
    public XListItemsEditor(Type type)
        : base(type)
    {
    }

    protected override Type CreateCollectionItemType()
    {
        return typeof(string);
    }

    protected override Type[] CreateNewItemTypes()
    {
        return new Type[1] { typeof(string) };
    }
}
