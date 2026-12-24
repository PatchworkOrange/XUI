using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public class XComponentSmartTagDesigner : ComponentDesigner
{
    private XSmartTagDesigner.AutoList? _properties;

    public override DesignerActionListCollection ActionLists
    {
        get
        {
            if (Component is not IComponent target ||
                TypeDescriptor.GetAttributes(target)[typeof(SmartTagAttribute)] is not SmartTagAttribute tag)
            {
                return base.ActionLists;
            }

            if (_properties == null || !ReferenceEquals(_properties.Component, target))
            {
                _properties = new XSmartTagDesigner.AutoList(target, tag.Properties);
            }

            return DesignerHelpers.Merge(base.ActionLists, _properties);
        }
    }
}
