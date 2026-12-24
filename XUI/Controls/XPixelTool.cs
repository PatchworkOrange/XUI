namespace XUI.Controls;

/// <summary>
/// Drawing tool of <see cref="XPixelCanvas"/>.
/// </summary>
public enum XPixelTool
{
    Pencil,
    Eraser,
    Fill,
    Eyedropper,
    Line,
    Rectangle,
    Ellipse,
    Hotspot,
    /// <summary>
    /// No drawing (host handles mouse input itself, e.g. a text tool).
    /// </summary>
    None,
}
