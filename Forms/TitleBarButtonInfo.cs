namespace XUI.Forms;

/// <summary>
/// Runtime description of one clickable thing in the title bar.
/// </summary>
public sealed class TitleBarButtonInfo
{
    public string? Text
 { get; set; }

    public Image? Image
 { get; set; }

    public string? ToolTip
 { get; set; }

    public bool Enabled { get; set; } = true;

    public bool Checked
 { get; set; }

    public TitleBarItemStyle Style
 { get; set; }

    public TitleBarItemDisplay Display { get; set; } = TitleBarItemDisplay.ImageAndText;

    public TitleBarItemAlignment Alignment
 { get; set; }

    public int FixedWidth
 { get; set; }

    public Color ForeColor
 { get; set; }

    /// <summary>
    /// Invoked with the item bounds in client coordinates.
    /// </summary>
    public Action<Rectangle>? Click
 { get; set; }

    public object? Source
 { get; set; }

    public Rectangle Bounds
 { get; internal set; }
}
