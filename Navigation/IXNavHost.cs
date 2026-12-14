using System.Diagnostics.CodeAnalysis;

namespace XUI.Navigation;

internal interface IXNavHost
{
    void OnPageChanged(XNavPage page);
    void SelectPage(XNavPage page);
}
