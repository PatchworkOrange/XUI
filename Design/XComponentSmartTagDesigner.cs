using System.ComponentModel.Design;

namespace XUI.Design;

public class XComponentSmartTagDesigner : ComponentDesigner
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
                designerActionListCollection.Add(new XSmartTagDesigner.AutoList(Component, smartTagAttribute.Properties));
            }

            designerActionListCollection.AddRange(base.ActionLists);
            return designerActionListCollection;
        }
    }
}
