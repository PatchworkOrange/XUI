using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Text;

namespace XUI.Design;

public partial class XSmartTagDesigner
{
    /// <summary>
    /// Exposes selected component properties in the smart-tag panel.
    /// Each entry is either a property name or a "Name|Display" pair.
    /// </summary>
    internal sealed partial class AutoList : DesignerActionList, ICustomTypeDescriptor
    {
        private readonly IComponent _target;
        private readonly (string Name, string Display)[] _items;

        public AutoList(IComponent component, string[] specs)
            : base(component)
        {
            _target = component;
            _items = new (string Name, string Display)[specs.Length];

            for (int i = 0; i < specs.Length; i++)
            {
                _items[i] = ParseItem(specs[i]);
            }
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            DesignerActionItemCollection items = new DesignerActionItemCollection();

            foreach (PropertyDescriptor property in Forwarded())
            {
                items.Add(new DesignerActionPropertyItem(
                    property.Name,
                    property.DisplayName,
                    property.Category,
                    property.Description));
            }

            return items;
        }

        #region Property Names

        private static (string Name, string Display) ParseItem(string spec)
        {
            string[] parts = spec.Split('|');

            if (parts.Length > 1)
            {
                return (parts[0], parts[1]);
            }

            return (spec, SplitWords(spec));
        }

        private static string SplitWords(string value)
        {
            if (value.Length < 2)
            {
                return value;
            }

            StringBuilder result = new StringBuilder(value.Length);
            result.Append(value[0]);

            for (int i = 1; i < value.Length; i++)
            {
                char current = value[i];

                if (char.IsUpper(current))
                {
                    char previous = value[i - 1];

                    // BackColor -> Back Color, ImageURLPath -> Image URL Path.
                    bool startsWord = char.IsLower(previous) || char.IsDigit(previous);
                    bool endsAcronym = char.IsUpper(previous) &&
                                       i + 1 < value.Length &&
                                       char.IsLower(value[i + 1]);

                    if (startsWord || endsAcronym)
                    {
                        result.Append(' ');
                    }
                }

                result.Append(current);
            }

            return result.ToString();
        }

        #endregion Property Names

        #region Property Forwarding

        private PropertyDescriptorCollection Forwarded(Attribute[]? attributes = null)
        {
            PropertyDescriptorCollection properties = attributes == null
                ? TypeDescriptor.GetProperties(_target)
                : TypeDescriptor.GetProperties(_target, attributes);

            List<PropertyDescriptor> list = new List<PropertyDescriptor>(_items.Length);

            foreach (var item in _items)
            {
                PropertyDescriptor? property = properties[item.Name];

                // Several controls can share a list even if they expose different properties.
                if (property == null)
                {
                    continue;
                }

                list.Add(new Forward(property, _target, item.Display));
            }

            return new PropertyDescriptorCollection(list.ToArray());
        }

        #endregion Property Forwarding

        #region ICustomTypeDescriptor

        PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties() =>
            Forwarded();

        PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties(Attribute[]? attributes) =>
            Forwarded(attributes);

        object ICustomTypeDescriptor.GetPropertyOwner(PropertyDescriptor? pd) => this;

        AttributeCollection ICustomTypeDescriptor.GetAttributes() =>
            TypeDescriptor.GetAttributes(this, noCustomTypeDesc: true);

        string? ICustomTypeDescriptor.GetClassName() =>
            TypeDescriptor.GetClassName(this, noCustomTypeDesc: true);

        string? ICustomTypeDescriptor.GetComponentName() =>
            TypeDescriptor.GetComponentName(this, noCustomTypeDesc: true);

        TypeConverter ICustomTypeDescriptor.GetConverter() =>
            TypeDescriptor.GetConverter(this, noCustomTypeDesc: true);

        object? ICustomTypeDescriptor.GetEditor(Type editorBaseType) => null;

        PropertyDescriptor? ICustomTypeDescriptor.GetDefaultProperty() => null;

        EventDescriptor? ICustomTypeDescriptor.GetDefaultEvent() => null;

        EventDescriptorCollection ICustomTypeDescriptor.GetEvents() =>
            EventDescriptorCollection.Empty;

        EventDescriptorCollection ICustomTypeDescriptor.GetEvents(Attribute[]? attributes) =>
            EventDescriptorCollection.Empty;

        #endregion ICustomTypeDescriptor
    }
}
