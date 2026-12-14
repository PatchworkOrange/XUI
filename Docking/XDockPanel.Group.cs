namespace XUI.Docking;

public partial class XDockPanel
{
    internal sealed class Group
    {
        public DockState State;
        public int No;
        public readonly List<XDockPane> Panes = [];
        public XDockPane? Active;
        public Rectangle Bounds;
        public Rectangle Caption;
        public Rectangle Tabs;
        public Rectangle Content;
        public Rectangle CloseButton;
        public Rectangle PinButton;
        public Rectangle ListButton;
        public readonly List<(XDockPane Pane, Rectangle Tab, Rectangle Close)> TabRects = [];

        public bool IsDocument => State == DockState.Document;
    }
}
