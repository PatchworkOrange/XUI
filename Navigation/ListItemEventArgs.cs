namespace XUI.Navigation;

public class ListItemEventArgs(XListItem item) : EventArgs
{
    public XListItem Item { get; } = item;
}
