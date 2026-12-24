using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Grid;

namespace XUI.Design;

public partial class XGridDesigner : ControlDesigner
{
    private XGrid GridControl => (XGrid)Control;

    public override AssociatedComponentCollection AssociatedComponents => GridControl.Columns.Where((XGridColumn c) => c.Site != null).Cast<IComponent>().Concat(GridControl.FormatRules.Where((GridFormatRule r) => r.Site != null))
        .ToList();

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component, this));

    protected override bool GetHitTest(Point point)
    {
        return GridControl.IsDesignerHit(GridControl.PointToClient(point));
    }

    internal XGridColumn AddColumn(string? field = null, string? caption = null)
    {
        IDesignerHost designerHost = DesignerHelpers.RequireHost(Component.Site);
        using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Add grid column");
        string? text = ((field != null && field.Length > 0) ? ("col" + new string(field.Where(char.IsLetterOrDigit).ToArray())) : null);
        if (text != null && designerHost.Container.Components[text] != null)
        {
            text = null;
        }

        XGridColumn col = (XGridColumn)((text != null)
            ? designerHost.CreateComponent(typeof(XGridColumn), text)
            : designerHost.CreateComponent(typeof(XGridColumn)));
        if (field != null)
        {
            col.FieldName = field;
        }

        if (caption != null)
        {
            col.Caption = caption;
        }

        DesignerHelpers.ChangeColumns(Component.Site, GridControl, () =>
        {
            GridControl.Columns.Add(col);
        });
        designerTransaction.Commit();
        return col;
    }

    internal void GenerateColumns()
    {
        PropertyDescriptorCollection listItemProperties = ListBindingHelper.GetListItemProperties(
            GridControl.DataSource,
            GridControl.DataMember,
            null);
        if (listItemProperties.Count == 0)
        {
            return;
        }

        IDesignerHost designerHost = DesignerHelpers.RequireHost(Component.Site);
        using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Generate grid columns");
        foreach (PropertyDescriptor p in listItemProperties)
        {
            if (p.IsBrowsable
                && !GridControl.Columns.Any((XGridColumn c) => string.Equals(c.FieldName, p.Name, StringComparison.OrdinalIgnoreCase)))
            {
                AddColumn(p.Name, (p.DisplayName != p.Name) ? p.DisplayName : null);
            }
        }

        designerTransaction.Commit();
    }

    internal void RemoveColumns()
    {
        IDesignerHost designerHost = DesignerHelpers.RequireHost(Component.Site);
        using DesignerTransaction designerTransaction = designerHost.CreateTransaction("Remove grid columns");
        foreach (XGridColumn c in GridControl.Columns.ToList())
        {
            DesignerHelpers.ChangeColumns(Component.Site, GridControl, () =>
            {
                GridControl.Columns.Remove(c);
            });
            if (c.Site != null)
            {
                designerHost.DestroyComponent(c);
            }
        }

        designerTransaction.Commit();
    }
}
