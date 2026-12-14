using System.Runtime.InteropServices;

namespace XUI.Editors;

public partial class XPropertyGrid
{
    private static partial class Native
    {
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool WaitMessage();
    }
}
