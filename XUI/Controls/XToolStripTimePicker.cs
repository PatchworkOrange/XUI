using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;
using XUI.Editors;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed time picker for menus, tool bars and status bars.")]
public class XToolStripTimePicker : XToolStripHost<XTimePicker>
{
    protected override string[] SmartTagProperties => ["Width"];

    public XToolStripTimePicker()
    {
        HostedControl.ValueChanged += (_, _) => ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? ValueChanged;

    public XTimePicker TimePicker => HostedControl;
    protected override Size DefaultSize => new(110, 26);

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan Value
    {
        get => HostedControl.Value;
        set => HostedControl.Value = value;
    }
}
