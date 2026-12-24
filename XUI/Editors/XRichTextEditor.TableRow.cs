namespace XUI.Editors;

public partial class XRichTextEditor
{
    private readonly record struct TableRow(int Start, int End); // [Start = U+FFF9, End = after the CR that follows U+FFFB)
}
