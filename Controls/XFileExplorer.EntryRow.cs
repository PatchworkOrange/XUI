using System.Diagnostics;

namespace XUI.Controls;

public partial class XFileExplorer
{
    private sealed record EntryRow(string Path, string Name, bool IsFolder, long Size, string Type, DateTime Modified);
}
