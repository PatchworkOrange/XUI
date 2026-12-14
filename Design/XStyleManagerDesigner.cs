using System.ComponentModel;
using System.ComponentModel.Design;

namespace XUI.Design;

public partial class XStyleManagerDesigner : ComponentDesigner
{
    public override DesignerActionListCollection ActionLists => new DesignerActionListCollection
    {
        new List(Component)
    };
}
