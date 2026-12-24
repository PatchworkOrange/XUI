namespace XUI.Navigation;

public class GalleryHotItemEventArgs(XGalleryItem? item) : EventArgs
{
    public XGalleryItem? Item { get; } = item;
}
