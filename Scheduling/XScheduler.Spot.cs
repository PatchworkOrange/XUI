namespace XUI.Scheduling;

public partial class XScheduler
{
    /// <summary>
    /// What lies under a point: a time (snapped), the resource, and whether it's the all-day / month area.
    /// </summary>
    private readonly record struct Spot(DateTime Time, object? Resource, bool AllDay, bool Valid);
}
