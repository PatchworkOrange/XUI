using System.Diagnostics;
using XUI.Native;

namespace XUI.Drawing;

/// <summary>Coalesces repaint requests on each WinForms UI thread.</summary>
public static class FramePacer
{
    [ThreadStatic]
    private static FrameQueue? _queue;
    private static int _maxFramesPerSecond = 60;

    /// <summary>Maximum requested rate for animated controls. The UI thread may deliver fewer frames.</summary>
    public static int MaxFramesPerSecond
    {
        get => Volatile.Read(ref _maxFramesPerSecond);
        set => Volatile.Write(ref _maxFramesPerSecond, Math.Clamp(value, 10, 240));
    }

    internal static void RequestFrame(Control control) => RequestFrame(control, control.ClientRectangle);

    internal static void RequestFrame(Control control, Rectangle area)
    {
        if (!control.IsHandleCreated || control.Disposing || control.IsDisposed || !control.Visible ||
            area.Width <= 0 || area.Height <= 0)
        {
            return;
        }

        (_queue ??= new FrameQueue()).Enqueue(control, area);
    }

    private sealed class FrameQueue
    {
        private readonly System.Windows.Forms.Timer _timer = new();
        private Dictionary<Control, Rectangle> _pending = new();
        private Dictionary<Control, Rectangle> _current = new();

        public FrameQueue()
        {
            _timer.Tick += OnTick;
        }

        public void Enqueue(Control control, Rectangle area)
        {
            _pending[control] = _pending.TryGetValue(control, out var previous)
                ? Rectangle.Union(previous, area)
                : area;

            if (!_timer.Enabled)
            {
                _timer.Interval = (1000 + MaxFramesPerSecond - 1) / MaxFramesPerSecond;
                _timer.Start();
            }
        }

        private void OnTick(object? sender, EventArgs e)
        {
            // Stop as soon as there is no more work. Reentrant requests go into the next batch.
            if (_pending.Count == 0)
            {
                _timer.Stop();
                return;
            }

            (_current, _pending) = (_pending, _current);
            try
            {
                foreach (var (control, area) in _current)
                {
                    if (control.IsHandleCreated && !control.Disposing && !control.IsDisposed && control.Visible)
                    {
                        control.Invalidate(area);
                    }
                }
            }
            finally
            {
                _current.Clear();
            }
        }
    }

    // Retained for callers that explicitly request synchronous composition.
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
