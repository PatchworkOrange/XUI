using XUI.Controls;

namespace XUI.Editors;

public abstract partial class XEditBase
{
    /// <summary>
    /// Themed borderless drop-down that hosts any control.
    /// </summary>
    internal sealed class PopupHost : ToolStripDropDown
    {
        public PopupHost(Control content)
        {
            AutoSize = false;
            Padding = Padding.Empty;
            Margin = Padding.Empty;
            DropShadowEnabled = true;
            var host = new ToolStripControlHost(content)
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = false,
                Size = content.Size
            };
            Items.Add(host);
            Size = content.Size;
            Renderer = new XToolStripRenderer();
        }
    }
}
