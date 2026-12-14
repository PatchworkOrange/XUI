using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed radio button for menus, tool bars and status bars (radios in the same strip form one group).")]
public class XToolStripRadioButton : XToolStripHost<XRadioButton>
{
    protected override string[] SmartTagProperties => ["Text", "Checked"];

    public XToolStripRadioButton()
    {
        HostedControl.CheckedChanged += (_, _) => CheckedChanged?.Invoke(this, EventArgs.Empty);
        HostedControl.BackColor = Color.Transparent;
    }

    public event EventHandler? CheckedChanged;

    public XRadioButton RadioButton => HostedControl;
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
