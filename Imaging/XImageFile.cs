namespace XUI.Imaging;

/// <summary>
/// A decoded image: one or more frames (pages, icon sizes, animation frames).
/// </summary>
public sealed class XImageFile : IDisposable
{
    internal XImageFile(IReadOnlyList<Image> frames, string format, int[]? delays = null, int preferredFrame = 0)
    {
        Frames = frames;
        Format = format;
        FrameDelays = delays;
        PreferredFrame = preferredFrame;
    }

    /// <summary>
    /// Pages / sizes. For an animated GIF this is a single GDI+ image holding all time frames.
    /// </summary>
    public IReadOnlyList<Image> Frames
 { get; }

    /// <summary>
    /// Detected format, e.g. "PNG", "WebP", "TGA".
    /// </summary>
    public string Format
 { get; }

    /// <summary>
    /// Per-frame delays in ms for animations; null otherwise.
    /// </summary>
    public int[]? FrameDelays
 { get; }

    public bool IsAnimated => FrameDelays is { Length: > 1 };

    /// <summary>
    /// The frame to show by default (largest icon size, first page).
    /// </summary>
    public int PreferredFrame
 { get; }

    public void Dispose()
    {
        foreach (var f in Frames)
        {
            f.Dispose();
        }
    }
}
