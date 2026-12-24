using System.ComponentModel;
using System.Reflection;

namespace XUI.Icons;

public partial class XIconProvider
{
    private sealed partial class GeneratedImageFilter
    {
        private sealed class Descriptor(ICustomTypeDescriptor inner, XIconProvider owner, Component component) : CustomTypeDescriptor(inner)
        {
            public override PropertyDescriptorCollection GetProperties() => Wrap(base.GetProperties());
            public override PropertyDescriptorCollection GetProperties(Attribute[]? attributes) => Wrap(base.GetProperties(attributes));

            private PropertyDescriptorCollection Wrap(PropertyDescriptorCollection props)
            {
                var image = props["Image"];
                if (image == null)
                {
                    return props;
                }

                var list = props
                    .Cast<PropertyDescriptor>()
                    .Select(p => p == image ? new ImageDescriptor(image, owner, component) : p)
                    .ToArray();
                return new PropertyDescriptorCollection(list, true);
            }
        }
    }
}
