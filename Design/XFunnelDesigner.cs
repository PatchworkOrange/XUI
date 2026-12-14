using System.Collections;
using XUI.Charts;

namespace XUI.Design;

public class XFunnelDesigner : XSmartTagDesigner
{
    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        if (Component is XFunnel xFunnel && xFunnel.Stages.Count <= 0)
        {
            DesignerHelpers.SetProp(xFunnel, "StagesText", "Visited=12000; Signed up=4200; Trial=1500; Paid=600");
        }
    }
}
