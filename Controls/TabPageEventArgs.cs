using System.Diagnostics.CodeAnalysis;

namespace XUI.Controls;

public class TabPageEventArgs(XTabPage page) : EventArgs
{
    public XTabPage Page { get; } = page;
}
