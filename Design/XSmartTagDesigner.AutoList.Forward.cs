using System.ComponentModel;
using System.Windows.Forms.Design;

namespace XUI.Design;

public partial class XSmartTagDesigner
{
    internal sealed partial class AutoList
    {
        private sealed class Forward(PropertyDescriptor inner, IComponent target) : PropertyDescriptor(
            inner,
            inner.Attributes.Cast<Attribute>().ToArray())
        {
            public override Type ComponentType => typeof(AutoList);

            public override bool IsReadOnly => inner.IsReadOnly;

            public override Type PropertyType => inner.PropertyType;

            public override TypeConverter Converter => inner.Converter;

            public override bool CanResetValue(object component)
            {
                return inner.CanResetValue(target);
            }

            public override object? GetValue(object? component)
            {
                return inner.GetValue(target);
            }

            public override void ResetValue(object component)
            {
                inner.ResetValue(target);
            }

            public override void SetValue(object? component, object? value)
            {
                inner.SetValue(target, value);
            }

            public override bool ShouldSerializeValue(object component)
            {
                return inner.ShouldSerializeValue(target);
            }
        }
    }
}
