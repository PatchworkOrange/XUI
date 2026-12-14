using System.ComponentModel;
using XUI.Syntax;

namespace XUI.Controls;

internal sealed class LanguageNameConverter : StringConverter
{
    public override bool GetStandardValuesSupported(ITypeDescriptorContext? context)
    {
        return true;
    }

    public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context)
    {
        return false;
    }

    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
    {
        return new StandardValuesCollection(LanguageRegistry.Names.ToList());
    }
}
