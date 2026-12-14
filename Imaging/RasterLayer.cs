namespace XUI.Imaging;

/// <summary>
/// One raster layer: a mutable ARGB bitmap with visibility/opacity/blend/offset.
/// </summary>
public sealed class RasterLayer
{
    public required string Name
 { get; init; }

    public required Bitmap Image
 { get; set; }

    public bool Visible { get; set; } = true;
    public double Opacity { get; set; } = 1;
    public BlendMode BlendMode { get; set; } = BlendMode.Normal;

    public int OffsetX
 { get; set; }

    public int OffsetY
 { get; set; }
}
