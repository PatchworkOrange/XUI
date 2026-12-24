using System.ComponentModel;
using XUI.Forms;

namespace XUI.Pdf;

/// <summary>
/// A one-line text prompt used by the PDF viewer (bookmark names, comments and the like).
/// </summary>
[ToolboxItem(false)]
internal sealed partial class PdfTextPromptForm : XForm
{
    public PdfTextPromptForm()
    {
        InitializeComponent();
    }

    public PdfTextPromptForm(string title, string label, string initial, Font font)
        : this()
    {
        Text = title;
        Font = font;
        _label.Text = label;
        _box.Text = initial;
    }

    public string Answer => _box.Text;
}
