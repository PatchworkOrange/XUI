namespace XUI.Diagrams;

public partial class XDiagram
{
    private enum DragMode
    {
        None,
        Marquee,
        Move,
        Resize,
        Connect,
        MoveEnd,
        Pan
    }
}
