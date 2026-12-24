using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// Drop-down of the computer's time zone ids for string properties (empty = this computer's zone).
/// </summary>
public sealed class TimeZoneIdConverter : StringConverter
{
    public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;
    public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => false;

    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context) =>
        new(new[] { "" }.Concat(SchedulerTimeZones.All.Select(z => z.Id)).ToArray());
}
