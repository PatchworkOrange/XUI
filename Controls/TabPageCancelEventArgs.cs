using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace XUI.Controls;

public class TabPageCancelEventArgs(XTabPage page) : CancelEventArgs
{
    public XTabPage Page { get; } = page;
}
