using System.Diagnostics;

namespace XUI.Drawing;

/// <summary>
/// Interpolates between states using elapsed time. The owner requests a repaint
/// from <see cref="FramePacer"/> only while the transition is active.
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
                _animating = false;
                return _value = _to;
            }

            _value = _from + (_to - _from) * (float)Ease(t);
            return _value;
        }
    }

    public void AnimateTo(float target, int durationMs)
    {
        if (durationMs <= 0)
        {
            Snap(target);
            return;
        }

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

    private static double Cube(double value) => value * value * value;

    private double Ease(double t) => Easing switch
    {
        Easing.Linear => t,
        Easing.EaseInOutCubic => t < 0.5 ? 4 * t * t * t : 1 - 4 * Cube(1 - t),
        Easing.EaseOutBack => 1 + 2.70158 * Cube(t - 1) + 1.70158 * (t - 1) * (t - 1),
        _ => 1 - Cube(1 - t),
    };
}
