using System.ComponentModel;

namespace XUI.Icons;

/// <summary>
/// Drop-down of icon names for Glyph string properties (so you pick "play", "back", "home"… from a list instead of
/// typing). It's a <see cref="TypeConverter"/>, not a UITypeEditor, so it works in the out-of-process WinForms
/// designer. The list is not exclusive — you can still type a raw hex code (e.g. E8B7) or a character.
/// </summary>
public sealed class GlyphNameConverter : StringConverter
{
    public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;

    public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => false;

    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context) =>
        new(new[] { "" }
            .Concat(XIcons.All.Select(i => i.Name).Where(n => !string.IsNullOrEmpty(n)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToArray());
}
