using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;
using XUI.Editors;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed number box for menus, tool bars and status bars.")]
public class XToolStripNumericUpDown : XToolStripHost<XNumericUpDown>
{
    protected override string[] SmartTagProperties => ["Value", "Minimum", "Maximum", "Width"];

    public XToolStripNumericUpDown()
    {
        HostedControl.ValueChanged += (_, _) => ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? ValueChanged;

    public XNumericUpDown NumericUpDown => HostedControl;
    protected override Size DefaultSize => new(90, 26);

    [Category("Behavior"), DefaultValue(typeof(decimal), "0")]
    public decimal Value
    {
        get => HostedControl.Value;
        set => HostedControl.Value = value;
    }

    [Category("Behavior"), DefaultValue(typeof(decimal), "0")]
    public decimal Minimum
    {
        get => HostedControl.Minimum;
        set => HostedControl.Minimum = value;
    }

    [Category("Behavior"), DefaultValue(typeof(decimal), "100")]
    public decimal Maximum
    {
        get => HostedControl.Maximum;
        set => HostedControl.Maximum = value;
    }
}
