using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;
using XUI.Editors;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed date picker for menus, tool bars and status bars.")]
public class XToolStripDatePicker : XToolStripHost<XDatePicker>
{
    protected override string[] SmartTagProperties => ["Width"];

    public XToolStripDatePicker()
    {
        HostedControl.ValueChanged += (_, _) => ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? ValueChanged;

    public XDatePicker DatePicker => HostedControl;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? Value
    {
        get => HostedControl.Value;
        set => HostedControl.Value = value;
    }
}
