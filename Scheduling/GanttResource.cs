namespace XUI.Scheduling;

/// <summary>
/// Someone (or something) assigned to tasks; shown after the bars and in the Resources column.
/// </summary>
public sealed class GanttResource(string name, int colorSlot = -1)
{
    public string Name { get; set; } = name ?? "";

    /// <summary>
    /// Palette slot (0-7) for this resource's dot; -1 uses its position.
    /// </summary>
    public int ColorSlot { get; set; } = colorSlot;

    /// <summary>
    /// Capacity in percent: 100 = one task at a time, 200 = two (a team of two, say).
    /// </summary>
    public int MaxUnits { get; set; } = 100;

    public object? Tag
 { get; set; }

    public override string ToString() => Name;
}
