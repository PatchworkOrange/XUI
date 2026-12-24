namespace XUI.Scheduling;

public static partial class SchedulerTimeZones
{
    /// <summary>
    /// A parsed entry of <see cref="XScheduler.AdditionalTimeZones"/>: "Tokyo Standard Time" or "Tokyo Standard Time|Tokyo office".
    /// </summary>
    public readonly record struct Entry(string Id, string Caption, TimeZoneInfo Zone);
}
