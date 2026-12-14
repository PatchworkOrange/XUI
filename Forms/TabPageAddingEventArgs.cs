using System.ComponentModel;
using XUI.Controls;

namespace XUI.Forms;

public class TabPageAddingEventArgs : CancelEventArgs
{
    /// <summary>
    /// Supply a page to add instead of the default "New Tab".
    /// </summary>
    public XTabPage? Page
 { get; set; }
}
