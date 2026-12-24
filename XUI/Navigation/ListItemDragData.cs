namespace XUI.Navigation;

/// <summary>
/// What a list-view item drag carries (the DataObject format is <see cref="XListView.DragFormat"/>).
/// </summary>
public sealed class ListItemDragData(XListView source, IReadOnlyList<XListItem> items)
{
    public XListView Source { get; } = source;
    public IReadOnlyList<XListItem> Items { get; } = items;
}
