namespace XUI.Scheduling;

/// <summary>
/// What and how <see cref="XScheduler"/> prints: one page per day, week, month or year in the range.
/// </summary>
public sealed class SchedulerPrintOptions
{
    /// <summary>
    /// The layout of each page (Day, Work week, Week, Month, Year, Timeline or Agenda).
    /// </summary>
    public SchedulerView View { get; set; } = SchedulerView.Week;

    /// <summary>
    /// First date to print (default: the scheduler's selected date).
    /// </summary>
    public DateTime? From
 { get; set; }

    /// <summary>
    /// Last date to print, inclusive (default: one period from <see cref="From"/>).
    /// </summary>
    public DateTime? To
 { get; set; }

    public string Title { get; set; } = "";
    public bool Landscape { get; set; } = true;

    /// <summary>
    /// Print in a light theme whatever the screen uses (default on: paper is white).
    /// </summary>
    public bool LightTheme { get; set; } = true;

    /// <summary>
    /// Day and week pages show only the working hours.
    /// </summary>
    public bool WorkHoursOnly { get; set; } = true;

    /// <summary>
    /// Page size in points (default A4).
    /// </summary>
    public SizeF PageSize { get; set; } = new(595, 842);
}
