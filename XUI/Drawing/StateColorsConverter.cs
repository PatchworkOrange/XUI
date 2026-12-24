using System.ComponentModel;
using System.Globalization;

namespace XUI.Drawing;

internal sealed class StateColorsConverter : ExpandableObjectConverter
{
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        => destinationType == typeof(string) && value is StateColors s
            ? s.ToString()
            : base.ConvertTo(context, culture, value, destinationType);
}
