using System.ComponentModel;

namespace XUI.Navigation;

public class ListLabelEditEventArgs(XListItem item, string label) : CancelEventArgs
{
    public XListItem Item { get; } = item;

    /// <summary>
    /// The new text (AfterLabelEdit: change it to adjust what gets stored).
    /// </summary>
    public string Label { get; set; } = label;
}
