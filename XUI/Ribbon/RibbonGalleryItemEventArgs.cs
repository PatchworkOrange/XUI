namespace XUI.Ribbon;

public class RibbonGalleryItemEventArgs(XRibbonGallery gallery, RibbonGalleryItem? item) : EventArgs
{
    public XRibbonGallery Gallery { get; } = gallery;

    public RibbonGalleryItem? Item { get; } = item;
}
