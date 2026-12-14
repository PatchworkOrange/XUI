using System.Diagnostics.CodeAnalysis;

namespace XUI.Controls;

internal interface IXTabHost
{
    void OnPageChanged(XTabPage page);
    void SelectPage(XTabPage page);
}
