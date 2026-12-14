using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XSmartTagDesigner : ControlDesigner
{
    public override DesignerActionListCollection ActionLists
    {
        get
        {
            DesignerActionListCollection designerActionListCollection = new DesignerActionListCollection();
            if (Component
                .GetType()
                .GetCustomAttributes(typeof(SmartTagAttribute), inherit: true)
                .FirstOrDefault() is SmartTagAttribute smartTagAttribute)
            {
                designerActionListCollection.Add(new AutoList(Component, smartTagAttribute.Properties));
            }

            designerActionListCollection.AddRange(base.ActionLists);
            return designerActionListCollection;
        }
    }
}
