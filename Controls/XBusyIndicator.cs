using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// An animated, timer-free busy/loading indicator: a rotating arc, a ring of fading dots, or spinning bars.
/// Animation is paced to the display refresh and only runs while <see cref="Spinning"/> is on and the control is
/// visible, so it costs nothing at rest. Colour follows the theme accent unless <see cref="Color"/> is set.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Spinning), nameof(Kind), nameof(Thickness), nameof(Count), nameof(PeriodMs), nameof(Color), nameof(CornerShape), nameof(CornerRadius))]
[Description("Animated busy/loading indicator (rotating arc, fading dots or bars). Timer-free, theme-aware.")]
public class XBusyIndicator : XControl
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly AnimatedValue _loop;
    private bool _spinning = true;
    private BusyIndicatorKind _kind = BusyIndicatorKind.Arc;
    private int _thickness = 3;
    private int _count = 8;
    private int _periodMs = 900;
    private Color _color = Color.Empty;

    public XBusyIndicator()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        _loop = CreateAnimation();
        _loop.Easing = Easing.Linear;
    }

    protected override Size DefaultSize => new(32, 32);

    [Category("Behavior"), DefaultValue(true), Description("Whether the indicator is animating.")]
    public bool Spinning
    {
        get => _spinning;
        set
        {
            if (_spinning == value)
            {
                return;
            }

            _spinning = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(BusyIndicatorKind.Arc)]
    public BusyIndicatorKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(3), Description("Stroke thickness (arc/bars) in logical pixels.")]
    public int Thickness
    {
        get => _thickness;
        set
        {
            _thickness = Math.Max(1, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(8), Description("Number of dots or bars (Dots/Bars kinds).")]
    public int Count
    {
        get => _count;
        set
        {
            _count = Math.Clamp(value, 3, 24);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(900), Description("Milliseconds for one full revolution.")]
    public int PeriodMs
    {
        get => _periodMs;
        set
        {
            _periodMs = Math.Max(200, value);
            Invalidate();
        }
    }

    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Description("Indicator colour. Empty = theme accent.")]
    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeColor() => !_color.IsEmpty;

    private void ResetColor()
    {
        _color = Color.Empty;
        Invalidate();
    }

    private Color EffColor => _color.Or(Theme.Accent);

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        bool active = _spinning && Enabled;
        if (active && !_loop.IsAnimating)
        {
            _loop.AnimateTo(_loop.Target >= 1 ? 0 : 1, _periodMs);
        }

        float phase = active ? (float)(_clock.Elapsed.TotalMilliseconds % _periodMs / _periodMs) : 0f;

        float size = Math.Min(Width, Height);
        float pad = S(_thickness) + S(2);
        var box = new RectangleF((Width - size) / 2f + pad, (Height - size) / 2f + pad, size - 2 * pad, size - 2 * pad);
        float cx = Width / 2f;
        float cy = Height / 2f;
        float radius = (size - 2 * pad) / 2f;
        Color col = Enabled ? EffColor : Theme.TextDisabled;
        if (radius <= 1)
        {
            return;
        }

        switch (_kind)
        {
            case BusyIndicatorKind.Dots:
                {
                    float dot = (S(_thickness) + S(1.5f)) / 1f;
                    for (int i = 0; i < _count; i++)
                    {
                        double ang = 2 * Math.PI * i / _count - Math.PI / 2;
                        float px = cx + (float)Math.Cos(ang) * radius;
                        float py = cy + (float)Math.Sin(ang) * radius;
                        float t = ((float)i / _count - phase + 1f) % 1f;
                        int a = Math.Clamp((int)(40 + 215 * (1f - t)), 0, 255);
                        using var b = new SolidBrush(ColorUtil.WithAlpha(col, a));
                        g.FillEllipse(b, px - dot, py - dot, dot * 2, dot * 2);
                    }

                    break;
                }

            case BusyIndicatorKind.Bars:
                {
                    float barLen = radius * 0.55f;
                    float barW = S(_thickness);
                    for (int i = 0; i < _count; i++)
                    {
                        double ang = 2 * Math.PI * i / _count - Math.PI / 2;
                        float t = ((float)i / _count - phase + 1f) % 1f;
                        int a = Math.Clamp((int)(40 + 215 * (1f - t)), 0, 255);
                        float x1 = cx + (float)Math.Cos(ang) * (radius - barLen);
                        float y1 = cy + (float)Math.Sin(ang) * (radius - barLen);
                        float x2 = cx + (float)Math.Cos(ang) * radius;
                        float y2 = cy + (float)Math.Sin(ang) * radius;
                        using var pen = new Pen(ColorUtil.WithAlpha(col, a), barW)
                        {
                            StartCap = LineCap.Round,
                            EndCap = LineCap.Round
                        };
                        g.DrawLine(pen, x1, y1, x2, y2);
                    }

                    break;
                }

            default: // Arc
                {
                    using var track = new Pen(ColorUtil.WithAlpha(col, 38), S(_thickness))
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round
                    };
                    g.DrawArc(track, box.X, box.Y, box.Width, box.Height, 0, 360);
                    using var pen = new Pen(col, S(_thickness))
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round
                    };
                    g.DrawArc(pen, box.X, box.Y, box.Width, box.Height, phase * 360f - 90f, 300f);
                    break;
                }
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            Invalidate();
        }
    }
}
