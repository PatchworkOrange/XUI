using System.Diagnostics;

namespace XUI.Controls;

public partial class XHiddenFolderList
{
    private sealed class Entry
    {
        public required string Path;
        public DateTime HiddenSince;
        public string State = "Unknown"; // Hidden | Visible | Missing
        public long Items = -1;
        public long Size = -1;
    }
}
