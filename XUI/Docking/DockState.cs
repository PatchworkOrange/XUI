using System.Diagnostics.CodeAnalysis;

namespace XUI.Docking;

public enum DockState
{
    DockLeft,
    DockRight,
    DockTop,
    DockBottom,
    /// <summary>
    /// A tab in the document area.
    /// </summary>
    Document,
    /// <summary>
    /// In its own floating window.
    /// </summary>
    Float,
    AutoHideLeft,
    AutoHideRight,
    AutoHideTop,
    AutoHideBottom,
    /// <summary>
    /// Closed (can be shown again with ShowPane).
    /// </summary>
    Hidden,
}
