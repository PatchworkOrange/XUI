using System.ComponentModel;
using System.DirectoryServices;

namespace XUI.Controls;

public partial class XDirectoryBrowser
{
    private sealed record EntryRow(string Path, string Name, string Class, string Description);
}
