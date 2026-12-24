namespace XUI.Navigation;

/// <summary>
/// How <see cref="XDropDownGallery"/> shows itself when closed.
/// </summary>
public enum DropDownGalleryStyle
{
    /// <summary>
    /// A row of tiles with up / down / more buttons, like a ribbon's in-place gallery.
    /// </summary>
    InPlace,
    /// <summary>
    /// A button showing the selected tile; clicking it drops the gallery down.
    /// </summary>
    Button,
}
