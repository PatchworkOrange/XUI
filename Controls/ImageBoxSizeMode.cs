using System.Diagnostics;

namespace XUI.Controls;

public enum ImageBoxSizeMode
{
    /// <summary>
    /// 1:1 at top-left.
    /// </summary>
    Normal,
    /// <summary>
    /// 1:1 centered.
    /// </summary>
    Center,
    /// <summary>
    /// Stretch to fill, ignoring aspect ratio.
    /// </summary>
    Stretch,
    /// <summary>
    /// Fit inside, keep aspect ratio (never upscale beyond 100% when FitUpscale = false).
    /// </summary>
    Zoom,
    /// <summary>
    /// Cover the whole area, keep aspect ratio (crops).
    /// </summary>
    Fill,
    /// <summary>
    /// Repeat the image.
    /// </summary>
    Tile,
    /// <summary>
    /// Explicit ZoomFactor with panning (entered automatically when the user wheel-zooms).
    /// </summary>
    Custom,
}
