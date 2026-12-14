using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed slider for menus, tool bars and status bars (e.g. a zoom slider).")]
public class XToolStripTrackBar : XToolStripHost<XTrackBar>
{
    protected override string[] SmartTagProperties => ["Value", "Minimum", "Maximum", "Width"];

    public XToolStripTrackBar()
    {
        HostedControl.ValueChanged += (_, _) => ValueChanged?.Invoke(this, EventArgs.Empty);
        HostedControl.BackColor = Color.Transparent;
    }

    public event EventHandler? ValueChanged;

    public XTrackBar TrackBar => HostedControl;
    protected override Size DefaultSize => new(130, 24);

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
