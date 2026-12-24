using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed check box for menus, tool bars and status bars.")]
public class XToolStripCheckBox : XToolStripHost<XCheckBox>
{
    protected override string[] SmartTagProperties => ["Text", "Checked"];

    public XToolStripCheckBox()
    {
        HostedControl.CheckedChanged += (_, _) => CheckedChanged?.Invoke(this, EventArgs.Empty);
        HostedControl.BackColor = Color.Transparent;
    }

    public event EventHandler? CheckedChanged;

    public XCheckBox CheckBox => HostedControl;
    protected override Size DefaultSize => new(120, 26);

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    [AllowNull]
    public override string Text
    {
        get => HostedControl.Text;
        set => HostedControl.Text = value ?? "";
    }

    [Category("Appearance"), DefaultValue(false)]
    public bool Checked
    {
        get => HostedControl.Checked;
        set => HostedControl.Checked = value;
    }
}
