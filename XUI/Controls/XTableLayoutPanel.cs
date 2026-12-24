using System.ComponentModel;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed table layout panel (stock layout behaviour and designer, theme window background).
/// </summary>
[ToolboxItem(true)]
[Description("Themed table layout panel.")]
public class XTableLayoutPanel : TableLayoutPanel
{
    public XTableLayoutPanel()
    {
        DoubleBuffered = true;
        var w = ThemeManager.Current.Window;
        BackColor = w.IsEmpty ? Color.Transparent : w;
    }
}
