using System.ComponentModel;
using System.ComponentModel.Design;

namespace XUI.Design;

internal static class DesignerStringProp
{
    public static string Get(IComponent c, string name)
    {
        return (TypeDescriptor.GetProperties(c)[name]?.GetValue(c) as string) ?? "";
    }

    public static void Set(IServiceProvider? sp, IComponent c, string name, string value)
    {
        IComponentChangeService? componentChangeService = sp?.GetService(typeof(IComponentChangeService)) as IComponentChangeService;
        PropertyDescriptor? propertyDescriptor = TypeDescriptor.GetProperties(c)[name];
        componentChangeService?.OnComponentChanging(c, propertyDescriptor);
        propertyDescriptor?.SetValue(c, value);
        componentChangeService?.OnComponentChanged(c, propertyDescriptor, null, null);
        (c as Control)?.Invalidate();
    }
}
