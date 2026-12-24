namespace XUI.Ribbon;

public partial class XRibbon
{
    internal readonly record struct GalleryPart(XRibbonGallery Gallery, GalleryPartKind Kind, RibbonGalleryItem? Item);
}
