using System.ComponentModel;
using XUI.Forms;

namespace XUI.Docking;

/// <summary>
/// Asks for the name of a window layout preset.
/// </summary>
[ToolboxItem(false)]
internal sealed partial class LayoutPresetNameForm : XForm
{
    public LayoutPresetNameForm()
    {
        InitializeComponent();
    }

    public LayoutPresetNameForm(string suggestion)
        : this()
    {
        _box.Text = suggestion;
    }

    /// <summary>
    /// The trimmed name typed by the user.
    /// </summary>
    public string LayoutName => _box.Text.Trim();

    private void LayoutPresetNameForm_Shown(object? sender, EventArgs e)
    {
        _box.Focus();
        _box.SelectAll();
    }
}
