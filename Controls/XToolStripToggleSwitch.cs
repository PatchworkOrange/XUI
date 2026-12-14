using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed on/off switch for menus, tool bars and status bars.")]
public class XToolStripToggleSwitch : XToolStripHost<XToggleSwitch>
{
    protected override string[] SmartTagProperties => ["Text", "Checked"];

    public XToolStripToggleSwitch()
    {
        HostedControl.CheckedChanged += (_, _) => CheckedChanged?.Invoke(this, EventArgs.Empty);
        HostedControl.BackColor = Color.Transparent;
    }

    public event EventHandler? CheckedChanged;

    public XToggleSwitch ToggleSwitch => HostedControl;
    protected override Size DefaultSize => new(130, 26);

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
