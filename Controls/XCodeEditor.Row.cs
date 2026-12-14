namespace XUI.Controls;

public partial class XCodeEditor
{
    private readonly record struct Row(int Line, int Start, int End, int Indent, bool Last);
}
