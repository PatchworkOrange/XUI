using System.ComponentModel;
using System.Drawing.Design;
using System.Windows.Forms.Design;

namespace XUI.Scheduling;

/// <summary>
/// Property-grid editor: "…" opens <see cref="TimeZonePickerDialog"/> with check boxes (several zones).
/// </summary>
public sealed class TimeZoneListEditor : UITypeEditor
{
    public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext? context) => UITypeEditorEditStyle.Modal;

    public override object? EditValue(ITypeDescriptorContext? context, IServiceProvider provider, object? value)
    {
        using var dlg = new TimeZonePickerDialog(true, value as string);
        var svc = provider?.GetService(typeof(IWindowsFormsEditorService)) as IWindowsFormsEditorService;
        return (svc != null ? svc.ShowDialog(dlg) : dlg.ShowDialog()) == DialogResult.OK ? dlg.Value : value;
    }
}
