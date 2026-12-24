using System.Diagnostics.CodeAnalysis;

namespace XUI.Navigation;

public enum NavPaneMode
{
    /// <summary>
    /// Full pane on the left (hamburger toggles compact).
    /// </summary>
    Left,
    /// <summary>
    /// Icon-only pane on the left (hamburger opens it).
    /// </summary>
    LeftCompact,
    /// <summary>
    /// Horizontal bar at the top.
    /// </summary>
    Top,
    /// <summary>
    /// Left when wide, compact when narrower than AutoCompactWidth.
    /// </summary>
    Auto,
}
