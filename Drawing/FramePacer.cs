using System.Diagnostics;
using XUI.Native;

namespace XUI.Drawing;

/// <summary>
/// Paces paint-driven animation to vsync. Called after an animating control paints; at most one
/// DwmFlush per composition frame across all controls, so many simultaneous animations stay cheap.
/// </summary>
public static class FramePacer
{
    private static long _lastFlush;
    private static readonly long FrameTicks = Stopwatch.Frequency / 240;

    public static void EndFrame()
    {
        long now = Stopwatch.GetTimestamp();
        if (now - _lastFlush < FrameTicks)
        {
            return;
        }

        try
        {
            NativeMethods.DwmFlush();
        }
        catch (DllNotFoundException)
        {
        }

        _lastFlush = Stopwatch.GetTimestamp();
    }
}
