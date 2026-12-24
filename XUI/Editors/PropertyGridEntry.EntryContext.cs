using System.ComponentModel;
using System.Windows.Forms.Design;

namespace XUI.Editors;

public sealed partial class PropertyGridEntry
{
    /// <summary>
    /// ITypeDescriptorContext + editor service for converters and UITypeEditors.
    /// </summary>
    internal sealed class EntryContext(PropertyGridEntry entry) : ITypeDescriptorContext, IWindowsFormsEditorService
    {
        public IContainer? Container => (entry.Owners.FirstOrDefault() as IComponent)?.Site?.Container;
        public object? Instance => entry.Owners.Length == 1 ? entry.Owners[0] : entry.Owners;
        public PropertyDescriptor? PropertyDescriptor => entry.Descriptor;

        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(IWindowsFormsEditorService) || serviceType == typeof(ITypeDescriptorContext))
            {
                return this;
            }

            return (entry.Owners.FirstOrDefault() as IComponent)?.Site?.GetService(serviceType) ?? entry.Grid.GetServiceForEditors(serviceType);
        }

        public bool OnComponentChanging() => true;

        public void OnComponentChanged()
        {
        }

        public void CloseDropDown() => entry.Grid.CloseEditorDropDown();
        public void DropDownControl(Control control) => entry.Grid.ShowEditorDropDown(entry, control);
        public DialogResult ShowDialog(Form dialog) => dialog.ShowDialog(entry.Grid.FindForm());
    }
}
