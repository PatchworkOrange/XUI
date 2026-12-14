using System.ComponentModel;

namespace XUI.Diagrams;

public class DiagramConnectingEventArgs(DiagramShape from, DiagramShape to) : CancelEventArgs
{
    public DiagramShape From { get; } = from;
    public DiagramShape To { get; } = to;
}
