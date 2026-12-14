using System.ComponentModel;

namespace XUI.Icons;

public partial class XIconProvider
{
    /// <summary>
    /// Design time only: hides the generated bitmap from serialization so InitializeComponent / resx keep just the
    /// glyph code (the Image property still serializes normally once you assign a real image).
    /// </summary>
    private sealed partial class GeneratedImageFilter(
        XIconProvider owner,
        Component component) : TypeDescriptionProvider(TypeDescriptor.GetProvider(component))
    {
        private readonly TypeDescriptionProvider _parent = TypeDescriptor.GetProvider(component);

        public override ICustomTypeDescriptor? GetTypeDescriptor(Type objectType, object? instance)
        {
            var inner = _parent.GetTypeDescriptor(objectType, instance);
            return instance == component && inner != null ? new Descriptor(inner, owner, component) : inner;
        }
    }
}
