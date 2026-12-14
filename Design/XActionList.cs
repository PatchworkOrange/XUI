using System.ComponentModel;
using System.ComponentModel.Design;

namespace XUI.Design;

public abstract class XActionList : DesignerActionList
{
    protected XActionList(IComponent component)
        : base(component)
    {
    }

    protected T Get<T>(string name)
    {
        return (T)TypeDescriptor.GetProperties(Component)[name].GetValue(Component);
    }

    protected void Set(string name, object? value)
    {
        TypeDescriptor.GetProperties(Component)[name].SetValue(Component, value);
    }

    protected void RefreshPanel()
    {
        (GetService(typeof(DesignerActionUIService)) as DesignerActionUIService)?.Refresh(Component);
    }

    protected void Change(string property, Action action)
    {
        IComponentChangeService componentChangeService = GetService(typeof(IComponentChangeService)) as IComponentChangeService;
        PropertyDescriptor member = TypeDescriptor.GetProperties(Component)[property];
        componentChangeService?.OnComponentChanging(Component, member);
        action();
        componentChangeService?.OnComponentChanged(Component, member, null, null);
        (Component as Control)?.Invalidate();
    }

    protected static DesignerActionPropertyItem P(string name, string display, string category = "Appearance", string? description = null)
    {
        return new DesignerActionPropertyItem(name, display, category, description ?? "");
    }

    protected DesignerActionMethodItem M(string method, string display, string category = "Actions", bool verb = true)
    {
        return new DesignerActionMethodItem(this, method, display, category, "", verb);
    }
}
