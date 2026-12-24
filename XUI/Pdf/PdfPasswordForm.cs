using System.ComponentModel;
using XUI.Forms;

namespace XUI.Pdf;

/// <summary>
/// Asks for the password of an encrypted PDF.
/// </summary>
[ToolboxItem(false)]
internal sealed partial class PdfPasswordForm : XForm
{
    public PdfPasswordForm()
    {
        InitializeComponent();
    }

    public PdfPasswordForm(string name, bool wrong)
        : this()
    {
        _message.Text = (wrong
            ? "That password is incorrect. "
            : "") + "Enter the password for " + (name.Length > 0 ? name : "this document") + ".";
    }

    public string Password => _box.Text;

    private void PdfPasswordForm_Shown(object? sender, EventArgs e)
    {
        _box.Focus();
    }
}
