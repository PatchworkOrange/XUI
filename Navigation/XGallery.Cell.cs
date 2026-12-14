namespace XUI.Navigation;

public partial class XGallery
{
    private readonly record struct Cell(XGalleryItem? Item, string Group, Rectangle Bounds);
}
