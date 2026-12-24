using System.ComponentModel;

namespace XUI.Forms;

/// <summary>
/// The themed system menu of an <see cref="XForm"/> is about to open; change its items or cancel.
/// </summary>
public class SystemMenuEventArgs(ContextMenuStrip menu) : CancelEventArgs
{
    /// <summary>
    /// The menu (items carry their SC_* command in Tag; add your own items with their own Click handlers).
    /// </summary>
    public ContextMenuStrip Menu { get; } = menu;
}
