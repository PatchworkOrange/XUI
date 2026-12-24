namespace XUI.Syntax;

public sealed class DocumentChangedEventArgs(int firstLine, int removedLines, int insertedLines) : EventArgs
{
    public int FirstLine { get; } = firstLine;

    public int RemovedLines { get; } = removedLines;

    public int InsertedLines { get; } = insertedLines;
}
