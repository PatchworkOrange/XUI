using System.Drawing.Imaging;

namespace XUI.Controls;

/// <summary>
/// One image of an icon/cursor group: a 32bpp ARGB bitmap plus its cursor hotspot.
/// </summary>
public class XIconFrame
{
    public XIconFrame(int size)
        : this(new Bitmap(Math.Clamp(size, 1, 256), Math.Clamp(size, 1, 256), PixelFormat.Format32bppArgb))
    {
    }

    public XIconFrame(Bitmap bitmap)
    {
        Bitmap = bitmap ?? throw new ArgumentNullException(nameof(bitmap));
    }

    public int Width => Bitmap.Width;
    public int Height => Bitmap.Height;

    /// <summary>
    /// The frame pixels (32bpp ARGB). Replacing it marks the owning editor modified via its Edited event.
    /// </summary>
    public Bitmap Bitmap
 { get; set; }

    /// <summary>
    /// Cursor hotspot X (0-based pixel). Unused for icons.
    /// </summary>
    public ushort HotX
 { get; set; }

    /// <summary>
    /// Cursor hotspot Y (0-based pixel). Unused for icons.
    /// </summary>
    public ushort HotY
 { get; set; }

    public XIconFrame Clone() => new((Bitmap)Bitmap.Clone())
    {
        HotX = HotX,
        HotY = HotY
    };

    public override string ToString() => $"{Width}×{Height}";
}
