using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XTreeViewDesigner : ControlDesigner
{
    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component, this));

    internal void EditNodes()
    {
        using OutlineEditorDialog outlineEditorDialog = new OutlineEditorDialog(
            DesignerStringProp.Get(Component, "Items"),
            new TreeOutlineSpec());
        if (outlineEditorDialog.ShowDialog() == DialogResult.OK)
        {
            DesignerStringProp.Set(Component.Site, Component, "Items", outlineEditorDialog.OutlineResult);
        }
    }
}
