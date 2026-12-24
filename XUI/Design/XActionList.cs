using System.ComponentModel;
using System.ComponentModel.Design;

namespace XUI.Design;

public abstract class XActionList : DesignerActionList
{
    protected XActionList(IComponent component) : base(component)
    {
    }

    protected T Target<T>() where T : class, IComponent =>
        Component as T ?? throw new InvalidOperationException($"Expected a {typeof(T).Name} component.");

    protected T Get<T>(string name)
    {
        var target = Target<IComponent>();
        return TypeDescriptor.GetProperties(target)[name]?.GetValue(target) is T value
            ? value
            : default!;
    }

    protected void Set(string name, object? value)
    {
        var target = Target<IComponent>();
        var property = TypeDescriptor.GetProperties(target)[name];

        // PropertyDescriptor integrates with the designer's undo and serialization services.
        if (property is { IsReadOnly: false })
        {
            property.SetValue(target, value);
        }
    }

    protected void RefreshPanel()
    {
        if (Component is IComponent target &&
            GetService(typeof(DesignerActionUIService)) is DesignerActionUIService service)
        {
            service.Refresh(target);
        }
    }

    protected void Change(string property, Action action)
    {
        var target = Target<IComponent>();
        var changes = GetService(typeof(IComponentChangeService)) as IComponentChangeService;
        var member = TypeDescriptor.GetProperties(target)[property];
        var host = GetService(typeof(IDesignerHost)) as IDesignerHost;
        using var transaction = host?.CreateTransaction($"Change {property}");

        try
        {
            changes?.OnComponentChanging(target, member);
            action();
            changes?.OnComponentChanged(target, member, null, null);
            transaction?.Commit();
            (target as Control)?.Invalidate();
        }
        catch (CheckoutException ex) when (ex == CheckoutException.Canceled)
        {
            transaction?.Cancel();
        }
    }

    protected static DesignerActionPropertyItem P(
        string name, string display, string category = "Appearance", string? description = null) =>
        new(name, display, category, description ?? string.Empty);

    protected DesignerActionMethodItem M(
        string method, string display, string category = "Actions", bool verb = true) =>
        new(this, method, display, category, string.Empty, verb);
}
