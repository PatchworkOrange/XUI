namespace XUI.Docking;

public class DockPaneEventArgs(XDockPane pane) : EventArgs
{
    public XDockPane Pane { get; } = pane;
}
