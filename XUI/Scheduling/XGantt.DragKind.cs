namespace XUI.Scheduling;

public partial class XGantt
{
    private enum DragKind
    {
        None,
        Splitter,
        Column,
        Move,
        ResizeStart,
        ResizeEnd,
        Progress,
        Link,
        Pan,
        Row,
        Segment
    }
}
