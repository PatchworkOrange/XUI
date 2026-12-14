using System.ComponentModel;

namespace XUI.Scheduling;

public sealed partial class GanttCalendar
{
    private string _name = "";

    /// <summary>
    /// Name shown in the Calendar column and the task editor ("Standard", "Weekend crew", "24/7").
    /// </summary>
    [DefaultValue("")]
    public string Name
    {
        get => _name;
        set
        {
            _name = value ?? "";
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// A calendar with every day a working day (machines, 24/7 operations).
    /// </summary>
    public static GanttCalendar Continuous(string name = "24/7") => new()
    {
        Name = name,
        WorkDays = WeekDays.EveryDay
    };

    /// <summary>
    /// A copy (working days, holidays and name).
    /// </summary>
    public GanttCalendar Clone(string? name = null)
    {
        var c = new GanttCalendar
        {
            WorkDays = WorkDays,
            Name = name ?? Name
        };
        c.Holidays.UnionWith(Holidays);
        return c;
    }

    public override string ToString() => _name.Length > 0 ? _name : "Calendar";
}
