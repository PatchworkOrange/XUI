namespace XUI.Navigation;

public partial class XListView
{
    private readonly record struct Cell(Kind Kind, XListItem? Item, string Group, Rectangle Bounds);
}
