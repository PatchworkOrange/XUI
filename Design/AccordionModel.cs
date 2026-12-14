using System.ComponentModel;

namespace XUI.Design;

internal sealed class AccordionModel : OutlineModel
{
    [Category("Appearance")]
    [Description("Optional badge text (items only), e.g. an unread count.")]
    public string Badge { get; set; } = "";
}
