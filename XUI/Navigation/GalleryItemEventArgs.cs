namespace XUI.Navigation;

public class GalleryItemEventArgs(XGalleryItem item) : EventArgs
{
    public XGalleryItem Item { get; } = item;
}
