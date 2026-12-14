using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Layout;

namespace XUI.Design;

public partial class XLayoutDesigner : ParentControlDesigner
{
    private XLayoutControl Layout => (XLayoutControl)Control;

    public override DesignerActionListCollection ActionLists => DesignerHelpers.Merge(base.ActionLists, new List(Component, this));

    protected override bool GetHitTest(Point point)
    {
        return Layout.CustomizationMode || base.GetHitTest(point);
    }

    public override void Initialize(IComponent component)
    {
        base.Initialize(component);
        Layout.LayoutChanged += (object? _, EventArgs _) =>
        {
            Layout.NotifyDesigner();
        };
    }
}
