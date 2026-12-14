using System.Windows.Forms.Design;
using XUI.Forms;

namespace XUI.Design;

internal sealed partial class DesignDataForm : XForm
{
    public DesignDataForm()
    {
        InitializeComponent();
    }

    public DesignDataForm(string title, Control editor, string hint)
        : this()
    {
        Text = title;
        _tip.Text = hint;
        editor.Dock = DockStyle.Fill;
        _editorHost.Controls.Add(editor);
    }

    public static bool Run(IServiceProvider? sp, Form form)
    {
        if (sp?.GetService(typeof(IUIService)) is IUIService iUIService)
        {
            return iUIService.ShowDialog(form) == DialogResult.OK;
        }

        return form.ShowDialog() == DialogResult.OK;
    }
}
