namespace XUI.Grid;

public partial class XGrid
{
    internal sealed record ColLayout(XGridColumn Column, int X, int Width, bool Fixed);
}
