namespace XUI.Controls;

public partial class XLibraryViewer
{
    private sealed record ArchiveMember(string Name, int Offset, int Size, string Machine, bool IsSpecial);
}
