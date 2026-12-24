namespace XUI.Scheduling;

public partial class XGantt
{
    private enum HitKind
    {
        None,
        Splitter,
        ColumnEdge,
        Header,
        Cell,
        Chevron,
        ChartHeader,
        Bar,
        ResizeStart,
        ResizeEnd,
        Progress,
        LinkStart,
        LinkEnd,
        Link,
        Row,
        Segment
    }
}
