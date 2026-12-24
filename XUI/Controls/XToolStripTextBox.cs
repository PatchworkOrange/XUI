using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed text box for menus, tool bars and status bars.")]
public class XToolStripTextBox : XToolStripHost<XTextBox>
{
    protected override string[] SmartTagProperties => ["Text", "PlaceholderText", "Width"];

    public XToolStripTextBox()
    {
        HostedControl.TextChanged += (_, _) => OnTextChanged(EventArgs.Empty);
    }

    public XTextBox TextBox => HostedControl;

    [Category("Appearance"), DefaultValue("")]
    public string PlaceholderText
    {
        get => HostedControl.PlaceholderText;
        set => HostedControl.PlaceholderText = value;
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    [AllowNull]
    public override string Text
    {
        get => HostedControl.Text;
        set => HostedControl.Text = value ?? "";
    }
}
