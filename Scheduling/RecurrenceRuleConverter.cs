using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace XUI.Scheduling;

/// <summary>
/// Shows and edits a rule as RRULE text in the property grid.
/// </summary>
public sealed class RecurrenceRuleConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string)
        || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string s ? (s.Trim().Length == 0 ? null : RecurrenceRule.Parse(s)) : base.ConvertFrom(context, culture, value);

    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
        destinationType == typeof(string) ? value?.ToString() ?? "" : base.ConvertTo(context, culture, value, destinationType);
}
