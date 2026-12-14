using System.ComponentModel;

namespace XUI.Docking;

public class DockPaneCancelEventArgs(XDockPane pane) : CancelEventArgs
{
    public XDockPane Pane { get; } = pane;
}
