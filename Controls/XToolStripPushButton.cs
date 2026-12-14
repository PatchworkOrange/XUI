using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed push button (with a border, like on a form) for menus, tool bars and status bars.")]
public class XToolStripPushButton : XToolStripHost<XButton>
{
    protected override string[] SmartTagProperties => ["Text", "Style", "Width"];

    public XToolStripPushButton()
    {
        HostedControl.Click += (_, _) => OnClick(EventArgs.Empty);
    }

    public XButton Button => HostedControl;
    protected override Size DefaultSize => new(90, 26);

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    [AllowNull]
    public override string Text
    {
        get => HostedControl.Text;
        set => HostedControl.Text = value ?? "";
    }

    [Category("Appearance"), DefaultValue(ButtonStyle.Standard)]
    public ButtonStyle Style
    {
        get => HostedControl.Style;
        set => HostedControl.Style = value;
    }
}
