namespace XUI.Diagrams;

public partial class XDiagram
{
    private sealed record UndoStep(string Label, string Before, string After, string[] SelBefore, string[] SelAfter);
}
