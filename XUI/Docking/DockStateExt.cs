using System.Diagnostics.CodeAnalysis;

namespace XUI.Docking;

internal static class DockStateExt
{
    public static bool IsDocked(this DockState s) => s is DockState.DockLeft
        or DockState.DockRight
        or DockState.DockTop
        or DockState.DockBottom;
    public static bool IsAutoHide(this DockState s) => s is DockState.AutoHideLeft
        or DockState.AutoHideRight
        or DockState.AutoHideTop
        or DockState.AutoHideBottom;

    public static DockState ToAutoHide(this DockState s) => s switch
    {
        DockState.DockLeft => DockState.AutoHideLeft,
        DockState.DockRight => DockState.AutoHideRight,
        DockState.DockTop => DockState.AutoHideTop,
        DockState.DockBottom => DockState.AutoHideBottom,
        _ => s,
    };

    public static DockState ToDocked(this DockState s) => s switch
    {
        DockState.AutoHideLeft => DockState.DockLeft,
        DockState.AutoHideRight => DockState.DockRight,
        DockState.AutoHideTop => DockState.DockTop,
        DockState.AutoHideBottom => DockState.DockBottom,
        _ => s,
    };

    public static bool IsVertical(this DockState s) => s is DockState.DockLeft
        or DockState.DockRight
        or DockState.AutoHideLeft
        or DockState.AutoHideRight;
}
