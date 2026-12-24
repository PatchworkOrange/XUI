using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using XUI.Forms;

namespace XUI.Design;

public partial class XTitleBarItemDesigner : ComponentDesigner
{
    public override DesignerActionListCollection ActionLists => new DesignerActionListCollection
    {
        new List(Component)
    };

    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        if (GetService(typeof(IDesignerHost)) is IDesignerHost { RootComponent: XForm rootComponent })
        {
            DesignerHelpers.SetProp(Component, "Form", rootComponent);
            DesignerHelpers.SetProp(Component, "Text", Component.Site?.Name ?? "Item");
        }
    }
}
