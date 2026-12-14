using System.ComponentModel;
using System.Drawing.Design;
using System.Windows.Forms.Design;

namespace XUI.Design;

public abstract class OutlineEditorBase : UITypeEditor
{
    private protected abstract IOutlineSpec Spec
 { get; }

    public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext? context)
    {
        return UITypeEditorEditStyle.Modal;
    }

    public override object? EditValue(ITypeDescriptorContext? context, IServiceProvider provider, object? value)
    {
        if (!(provider?.GetService(typeof(IWindowsFormsEditorService)) is IWindowsFormsEditorService windowsFormsEditorService))
        {
            return value;
        }

        using OutlineEditorDialog outlineEditorDialog = new OutlineEditorDialog((value as string) ?? "", Spec);
        return (windowsFormsEditorService.ShowDialog(outlineEditorDialog) == DialogResult.OK) ? outlineEditorDialog.OutlineResult : value;
    }
}
