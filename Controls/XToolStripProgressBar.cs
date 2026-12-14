using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.ToolStrip | ToolStripItemDesignerAvailability.StatusStrip), Description("Themed progress bar for tool bars and status bars.")]
public class XToolStripProgressBar : XToolStripHost<XProgressBar>
{
    protected override string[] SmartTagProperties => ["Value", "Minimum", "Maximum", "Width"];
    public XProgressBar ProgressBar => HostedControl;
    protected override Size DefaultSize => new(120, 16);
    protected override Padding DefaultMargin => new(4, 5, 4, 5);

    [Category("Behavior"), DefaultValue(0)]
    public int Value
    {
        get => HostedControl.Value;
        set => HostedControl.Value = value;
    }

    [Category("Behavior"), DefaultValue(0)]
    public int Minimum
    {
        get => HostedControl.Minimum;
        set => HostedControl.Minimum = value;
    }

    [Category("Behavior"), DefaultValue(100)]
    public int Maximum
    {
        get => HostedControl.Maximum;
        set => HostedControl.Maximum = value;
    }
}
