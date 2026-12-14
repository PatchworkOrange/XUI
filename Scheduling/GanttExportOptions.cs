namespace XUI.Scheduling;

/// <summary>
/// How <see cref="XGantt"/> renders the project for an image, PDF or printout.
/// </summary>
public sealed class GanttExportOptions
{
    /// <summary>
    /// Paints in a light theme (on paper this is almost always wanted). False keeps the current theme.
    /// </summary>
    public bool LightTheme { get; set; } = true;

    /// <summary>
    /// Resolution relative to 96 DPI: 1 = screen size, 2 = sharp print.
    /// </summary>
    public float Scale { get; set; } = 2f;

    public bool IncludeTaskList { get; set; } = true;

    /// <summary>
    /// First day shown (default: the week of the project start).
    /// </summary>
    public DateTime? From
 { get; set; }

    /// <summary>
    /// Last day shown (default: a week after the project end).
    /// </summary>
    public DateTime? To
 { get; set; }

    /// <summary>
    /// Printed above the chart on the first page (PDF / print).
    /// </summary>
    public string Title { get; set; } = "";

    public bool Landscape { get; set; } = true;

    /// <summary>
    /// Shrinks the chart to the page width (down to 30 %); otherwise wide charts continue on pages to the right.
    /// </summary>
    public bool FitToPageWidth { get; set; } = true;

    /// <summary>
    /// Page size in points (default A4: 595 × 842).
    /// </summary>
    public SizeF PageSize { get; set; } = new(595, 842);
}
