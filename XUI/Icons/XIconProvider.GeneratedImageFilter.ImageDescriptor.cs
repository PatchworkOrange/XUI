using System.ComponentModel;

namespace XUI.Icons;

public partial class XIconProvider
{
    private sealed partial class GeneratedImageFilter
    {
        private sealed class ImageDescriptor(PropertyDescriptor inner, XIconProvider owner, Component component) : PropertyDescriptor(inner)
        {
            public override Type ComponentType => inner.ComponentType;
            public override bool IsReadOnly => inner.IsReadOnly;
            public override Type PropertyType => inner.PropertyType;

            public override bool CanResetValue(object c) => !owner.IsGenerated(component, inner.GetValue(c)) && inner.CanResetValue(c);
            public override object? GetValue(object? c) => inner.GetValue(c);
            public override void ResetValue(object c) => inner.ResetValue(c);
            public override void SetValue(object? c, object? value) => inner.SetValue(c, value);
            public override bool ShouldSerializeValue(object c) => !owner.IsGenerated(component, inner.GetValue(c))
                && inner.ShouldSerializeValue(c);
        }
    }
}
