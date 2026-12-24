using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XTabPageDesigner : ParentControlDesigner
{
    public override SelectionRules SelectionRules => SelectionRules.Visible;

    public override DesignerActionListCollection ActionLists => new DesignerActionListCollection
    {
        new List(Component, this)
    };
}
