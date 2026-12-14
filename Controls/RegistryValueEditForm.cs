using System.ComponentModel;
using Microsoft.Win32;
using XUI.Forms;

namespace XUI.Controls;

/// <summary>
/// Edits one registry value: its kind and its data as text.
/// </summary>
[ToolboxItem(false)]
internal sealed partial class RegistryValueEditForm : XForm
{
    public RegistryValueEditForm()
    {
        InitializeComponent();
        foreach (var k in new[] {
            RegistryValueKind.String,
            RegistryValueKind.MultiString,
            RegistryValueKind.DWord,
            RegistryValueKind.QWord,
            RegistryValueKind.Binary,
            RegistryValueKind.ExpandString,
            RegistryValueKind.Unknown })
        {
            _kindBox.Items.Add(k.ToString());
        }
    }

    public RegistryValueEditForm(string title, RegistryValueKind kind, string dataText)
        : this()
    {
        Text = $"Edit — {title}";
        _kindBox.SelectedIndex = Math.Max(0, _kindBox.Items.IndexOf(kind.ToString()));
        _dataBox.Text = dataText;
    }

    public RegistryValueKind NewKind => Enum.Parse<RegistryValueKind>(_kindBox.SelectedItem?.ToString() ?? "String");

    public string DataText => _dataBox.Text;
}
