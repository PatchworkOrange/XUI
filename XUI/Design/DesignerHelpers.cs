using System.ComponentModel;
using System.ComponentModel.Design;

namespace XUI.Design;

internal static class DesignerHelpers
{
    public static DesignerActionListCollection Merge(DesignerActionListCollection baseLists, DesignerActionList mine)
    {
        DesignerActionListCollection designerActionListCollection = new DesignerActionListCollection { mine };
        designerActionListCollection.AddRange(baseLists);
        return designerActionListCollection;
    }

    public static IDesignerHost RequireHost(IServiceProvider? services) =>
        services?.GetService(typeof(IDesignerHost)) as IDesignerHost
        ?? throw new InvalidOperationException("This action requires an active WinForms designer.");

    public static T CreateComponent<T>(IServiceProvider? sp, string transaction, Func<IDesignerHost, T> create) where T : class
    {
        IDesignerHost designerHost = RequireHost(sp);

        using DesignerTransaction designerTransaction = designerHost.CreateTransaction(transaction);
        T result = create(designerHost);
        designerTransaction.Commit();
        return result;
    }

    public static void SetProp(object component, string name, object? value)
    {
        TypeDescriptor.GetProperties(component)[name]?.SetValue(component, value);
    }

    public static void ChangeColumns(IServiceProvider? sp, Control grid, Action action)
    {
        IComponentChangeService? componentChangeService = sp?.GetService(typeof(IComponentChangeService)) as IComponentChangeService;
        PropertyDescriptor? member = TypeDescriptor.GetProperties(grid)["Columns"];
        componentChangeService?.OnComponentChanging(grid, member);
        action();
        componentChangeService?.OnComponentChanged(grid, member, null, null);
    }

    public static void ChangeControls(IServiceProvider? sp, Control parent, Action action)
    {
        IComponentChangeService? componentChangeService = sp?.GetService(typeof(IComponentChangeService)) as IComponentChangeService;
        PropertyDescriptor? member = TypeDescriptor.GetProperties(parent)["Controls"];
        componentChangeService?.OnComponentChanging(parent, member);
        action();
        componentChangeService?.OnComponentChanged(parent, member, null, null);
    }
}
