using System.ComponentModel;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed flow layout panel (stock layout behaviour and designer, theme window background).
/// </summary>
[ToolboxItem(true)]
[Description("Themed flow layout panel.")]
public class XFlowLayoutPanel : FlowLayoutPanel
{
    public XFlowLayoutPanel()
    {
        DoubleBuffered = true;
        var w = ThemeManager.Current.Window;
        BackColor = w.IsEmpty ? Color.Transparent : w;
    }
}
