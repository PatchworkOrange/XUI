using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XAccordionDesigner : ControlDesigner
{
    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component, this));

    internal void EditItems()
    {
        using OutlineEditorDialog outlineEditorDialog = new OutlineEditorDialog(
            DesignerStringProp.Get(Component, "Items"),
            new AccordionOutlineSpec());
        if (outlineEditorDialog.ShowDialog() == DialogResult.OK)
        {
            DesignerStringProp.Set(Component.Site, Component, "Items", outlineEditorDialog.OutlineResult);
        }
    }
}
