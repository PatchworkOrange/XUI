using System.ComponentModel;

namespace XUI.Navigation;

public class ListItemsDragEventArgs(IReadOnlyList<XListItem> items) : CancelEventArgs
{
    public IReadOnlyList<XListItem> Items { get; } = items;

    /// <summary>
    /// Text offered to other applications (default: the items' text, one per line).
    /// </summary>
    public string Text { get; set; } = string.Join(Environment.NewLine, items.Select(i => i.Text));
}
