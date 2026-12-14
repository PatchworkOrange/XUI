using System.ComponentModel;
using XUI.Forms;

namespace XUI.Controls;

/// <summary>
/// Shows read-only information text (file properties and the like) in a monospaced box.
/// </summary>
[ToolboxItem(false)]
internal sealed partial class TextInfoForm : XForm
{
    public TextInfoForm()
    {
        InitializeComponent();
    }

    public TextInfoForm(string title, string text)
        : this()
    {
        Text = title;
        _box.Text = text;
    }
}
