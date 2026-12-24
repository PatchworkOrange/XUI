using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using XUI.Pivot;

namespace XUI.Design;

public class XPivotGridDesigner : XSmartTagDesigner
{
    private XPivotGrid Pivot => (XPivotGrid)Control;

    public override AssociatedComponentCollection AssociatedComponents => Pivot.Fields.Where((PivotField f) => f.Site != null).Cast<IComponent>().ToList();

    public override DesignerVerbCollection Verbs => new DesignerVerbCollection(new DesignerVerb[2]
    {
        new DesignerVerb("Retrieve fields", (object? _, EventArgs _) =>
        {
            RetrieveFields();
        }),
        new DesignerVerb("Clear fields", (object? _, EventArgs _) =>
        {
            ClearFields();
        })
    });

    internal void RetrieveFields()
    {
        PropertyDescriptorCollection listItemProperties = ListBindingHelper.GetListItemProperties(Pivot.DataSource, Pivot.DataMember, null);
        if (listItemProperties.Count == 0)
        {
            return;
        }

        IDesignerHost designerHost = DesignerHelpers.RequireHost(Component.Site);
        using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Retrieve pivot fields");
        IComponentChangeService? componentChangeService = GetService(typeof(IComponentChangeService)) as IComponentChangeService;
        PropertyDescriptor? member = TypeDescriptor.GetProperties(Pivot)["Fields"];
        foreach (PropertyDescriptor item in listItemProperties)
        {
            if (item.IsBrowsable && Pivot.Fields[item.Name] == null)
            {
                string name = "field" + new string(item.Name.Where(char.IsLetterOrDigit).ToArray());
                PivotField pivotField = (PivotField)((designerHost.Container.Components[name] == null)
                    ? designerHost.CreateComponent(typeof(PivotField), name)
                    : designerHost.CreateComponent(typeof(PivotField)));
                pivotField.FieldName = item.Name;
                componentChangeService?.OnComponentChanging(Pivot, member);
                Pivot.Fields.Add(pivotField);
                componentChangeService?.OnComponentChanged(Pivot, member, null, null);
            }
        }

        designerTransaction.Commit();
    }

    internal void ClearFields()
    {
        IDesignerHost designerHost = DesignerHelpers.RequireHost(Component.Site);
        using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Clear pivot fields");
        IComponentChangeService? componentChangeService = GetService(typeof(IComponentChangeService)) as IComponentChangeService;
        PropertyDescriptor? member = TypeDescriptor.GetProperties(Pivot)["Fields"];
        foreach (PivotField item in Pivot.Fields.ToList())
        {
            componentChangeService?.OnComponentChanging(Pivot, member);
            Pivot.Fields.Remove(item);
            componentChangeService?.OnComponentChanged(Pivot, member, null, null);
            if (item.Site != null)
            {
                designerHost.DestroyComponent(item);
            }
        }

        designerTransaction.Commit();
    }
}
