using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;
using XUI.Editors;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.All), Description("Themed color picker for menus, tool bars and status bars.")]
public class XToolStripColorPicker : XToolStripHost<XColorPicker>
{
    protected override string[] SmartTagProperties => ["Color", "Width"];

    public XToolStripColorPicker()
    {
        HostedControl.ColorChanged += (_, _) => ColorChanged?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? ColorChanged;

    public XColorPicker ColorPicker => HostedControl;
    protected override Size DefaultSize => new(130, 26);

    [Category("Appearance")]
    public Color Color
    {
        get => HostedControl.Color;
        set => HostedControl.Color = value;
    }

    private bool ShouldSerializeColor() => true;
}
