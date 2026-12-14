namespace XUI.Scheduling;

public partial class XGantt
{
    /// <summary>
    /// One printed page: the header strip and the body strip to copy from the rendered image (pixels).
    /// </summary>
    private readonly record struct PageSlice(Rectangle Header, Rectangle Body);
}
