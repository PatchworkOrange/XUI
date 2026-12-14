using System.ComponentModel;

namespace XUI.Navigation;

/// <summary>
/// An item is about to be moved by dragging: before <see cref="Before"/> (null = the end of <see cref="Group"/>), into <see cref="Group"/>.
/// </summary>
public class GalleryReorderEventArgs(XGalleryItem item, XGalleryItem? before, string group) : CancelEventArgs
{
    public XGalleryItem Item { get; } = item;
    public XGalleryItem? Before { get; } = before;

    /// <summary>
    /// The group the item lands in (it changes group when dropped among another group's tiles).
    /// </summary>
    public string Group { get; } = group;
}
