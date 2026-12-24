using System.ComponentModel;
using XUI.Forms;

namespace XUI.Controls;

/// <summary>
/// A one-line text prompt (rename, new folder, new key…), shared by the file explorer and the registry editor.
/// </summary>
[ToolboxItem(false)]
internal sealed partial class TextPromptForm : XForm
{
    public TextPromptForm()
    {
        InitializeComponent();
    }

    public TextPromptForm(string title, string prompt, string initial)
        : this()
    {
        Text = title;
        _prompt.Text = prompt;
        _box.Text = initial;
    }

    public string Answer => _box.Text;
}
