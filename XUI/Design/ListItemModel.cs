using System.ComponentModel;

namespace XUI.Design;

internal sealed class ListItemModel : OutlineModel
{
    [Category("Appearance")]
    [Description("Secondary line shown under the text in detail/tile views.")]
    public string Description { get; set; } = "";

    [Category("Behavior")]
    [Description("Group heading this item belongs to.")]
    public string Group { get; set; } = "";

    [Category("Behavior")]
    [Description("Extra column values, separated by ';'.")]
    public string SubItems { get; set; } = "";
}
