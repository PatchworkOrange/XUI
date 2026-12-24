namespace XUI.Diagrams;

public class DiagramItemEventArgs(DiagramItem item) : EventArgs
{
    public DiagramItem Item { get; } = item;
}
