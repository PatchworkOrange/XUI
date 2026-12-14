using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace XUI.Navigation;

public class NavPageChangingEventArgs(XNavPage? oldPage, XNavPage newPage) : CancelEventArgs
{
    public XNavPage? OldPage { get; } = oldPage;
    public XNavPage NewPage { get; } = newPage;
}
