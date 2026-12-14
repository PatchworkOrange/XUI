using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace XUI.Design;

public class NewObjectConverter<T> : ExpandableObjectConverter where T : new()
{
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
    {
        return destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);
    }

    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor) && value is T)
        {
            return new InstanceDescriptor(typeof(T).GetConstructor(Type.EmptyTypes), null, isComplete: false);
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}
