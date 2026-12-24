using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Design;

namespace XUI.Controls;

[ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.ToolStrip | ToolStripItemDesignerAvailability.StatusStrip), Description("Themed drop-down gallery (selected tile; click for the full gallery) for tool bars and status bars.")]
public class XToolStripDropDownGallery : XToolStripHost<Navigation.XDropDownGallery>
{
    protected override string[] SmartTagProperties => ["ItemsText", "Width"];

    public XToolStripDropDownGallery()
    {
        HostedControl.Style = Navigation.DropDownGalleryStyle.Button;
        HostedControl.ItemClick += (_, e) => ItemClick?.Invoke(this, e);
    }

    public event EventHandler<Navigation.GalleryItemEventArgs>? ItemClick;

    public Navigation.XDropDownGallery Gallery => HostedControl;
    protected override Size DefaultSize => new(150, 26);

    [Category("Data"), DefaultValue(""), Localizable(true), Description("Items, one per line: Caption|glyph|description|group")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    public string ItemsText
    {
        get => HostedControl.ItemsText;
        set => HostedControl.ItemsText = value;
    }
}
