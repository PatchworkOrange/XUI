using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;
using XUI.Grid;

namespace XUI.Design;

public partial class XSmartTagDesigner
{
    internal sealed partial class AutoList(IComponent component, string[] specs) : DesignerActionList(component), ICustomTypeDescriptor
    {
        private readonly (string Name, string Display)[] _items = specs.Select((string s) =>
        {
            string[] array = s.Split('|');
            return (array.Length > 1) ? (array[0], array[1]) : (s, XGridColumn.SplitWords(s));
        }).ToArray();

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            DesignerActionItemCollection designerActionItemCollection = new DesignerActionItemCollection();
            PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(Component);
            (string, string)[] items = _items;
            for (int i = 0; i < items.Length; i++)
            {
                (string, string) tuple = items[i];
                string item = tuple.Item1;
                string item2 = tuple.Item2;
                PropertyDescriptor propertyDescriptor = properties[item];
                if (propertyDescriptor != null)
                {
                    designerActionItemCollection.Add(new DesignerActionPropertyItem(
                        item,
                        item2,
                        propertyDescriptor.Category,
                        propertyDescriptor.Description));
                }
            }

            return designerActionItemCollection;
        }

        private PropertyDescriptorCollection Forwarded()
        {
            PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(Component);
            List<PropertyDescriptor> list = new List<PropertyDescriptor>();
            (string, string)[] items = _items;
            for (int i = 0; i < items.Length; i++)
            {
                string item = items[i].Item1;
                PropertyDescriptor propertyDescriptor = properties[item];
                if (propertyDescriptor != null)
                {
                    list.Add(new Forward(propertyDescriptor, Component));
                }
            }

            return new PropertyDescriptorCollection(list.ToArray());
        }

        AttributeCollection ICustomTypeDescriptor.GetAttributes()
        {
            return TypeDescriptor.GetAttributes(this, noCustomTypeDesc: true);
        }

        string? ICustomTypeDescriptor.GetClassName()
        {
            return TypeDescriptor.GetClassName(this, noCustomTypeDesc: true);
        }

        string? ICustomTypeDescriptor.GetComponentName()
        {
            return TypeDescriptor.GetComponentName(this, noCustomTypeDesc: true);
        }

        TypeConverter ICustomTypeDescriptor.GetConverter()
        {
            return TypeDescriptor.GetConverter(this, noCustomTypeDesc: true);
        }

        EventDescriptor? ICustomTypeDescriptor.GetDefaultEvent()
        {
            return null;
        }

        PropertyDescriptor? ICustomTypeDescriptor.GetDefaultProperty()
        {
            return null;
        }

        object? ICustomTypeDescriptor.GetEditor(Type editorBaseType)
        {
            return null;
        }

        EventDescriptorCollection ICustomTypeDescriptor.GetEvents()
        {
            return EventDescriptorCollection.Empty;
        }

        EventDescriptorCollection ICustomTypeDescriptor.GetEvents(Attribute[]? attributes)
        {
            return EventDescriptorCollection.Empty;
        }

        PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties()
        {
            return Forwarded();
        }

        PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties(Attribute[]? attributes)
        {
            return Forwarded();
        }

        object? ICustomTypeDescriptor.GetPropertyOwner(PropertyDescriptor? pd)
        {
            return this;
        }
    }
}
