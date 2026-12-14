using System.ComponentModel;

namespace XUI.Theming;

/// <summary>
/// Drop-down of the registered theme names for string properties that name a theme.
/// </summary>
public class ThemeNameConverter : StringConverter
{
    public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;
    public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => false;

    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
    {
        return new(new[] { "" }.Concat(ThemeManager.Themes.Select(t => t.Name)).ToArray());
    }
}
