using System.Diagnostics;

namespace XUI.Drawing;

/// <summary>
/// A value that eases toward a target. No timers: the owning control calls <see cref="Value"/>
/// while painting and, if <see cref="IsAnimating"/>, invalidates itself again. Frames are paced to
/// the display refresh via <see cref="FramePacer"/> (DwmFlush), so animation only costs anything
/// while it is actually running.
/// </summary>
public sealed class AnimatedValue
{
    private float _from;
    private float _to;
    private float _value;
    private long _start;
    private int _duration;

    public AnimatedValue(float initial = 0f)
    {
        _from = _to = _value = initial;
    }

    public Easing Easing { get; set; } = Easing.EaseOutCubic;

    private bool _animating;

    /// <summary>
    /// True while the animation is still running. Checks the clock itself, so a paint loop that never reads
    /// <see cref="Value"/> (e.g. the animated element is scrolled out of view) still stops on time.
    /// </summary>
    public bool IsAnimating
    {
        get
        {
            if (_animating && (_duration <= 0 || Stopwatch.GetElapsedTime(_start).TotalMilliseconds >= _duration))
            {
                _animating = false;
                _value = _to;
            }

            return _animating;
        }
        private set => _animating = value;
    }

    public float Target => _to;

    public float Value
    {
        get
        {
            if (!_animating)
            {
                return _value;
            }

            double t = _duration <= 0 ? 1 : Stopwatch.GetElapsedTime(_start).TotalMilliseconds / _duration;
            if (t >= 1)
            {
                t = 1;
                _animating = false;
            }

            _value = _from + (_to - _from) * (float)Ease(t);
            return _value;
        }
    }

    public void AnimateTo(float target, int durationMs)
    {
        if (target == _to && (IsAnimating || _value == target))
        {
            return;
        }

        _from = Value;
        _to = target;
        _duration = durationMs;
        _start = Stopwatch.GetTimestamp();
        IsAnimating = durationMs > 0 && _from != _to;
        if (!IsAnimating)
        {
            _value = target;
        }
    }

    public void Snap(float value)
    {
        _from = _to = _value = value;
        IsAnimating = false;
    }

    private double Ease(double t) => Easing switch
    {
        Easing.Linear => t,
        Easing.EaseInOutCubic => t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2,
        Easing.EaseOutBack => 1 + 2.70158 * Math.Pow(t - 1, 3) + 1.70158 * Math.Pow(t - 1, 2),
        _ => 1 - Math.Pow(1 - t, 3),
    };
}
