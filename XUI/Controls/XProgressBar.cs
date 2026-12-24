using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed progress bar with gradient, text, segmented and marquee styles.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Value))]
[Designer("XUI.Design.XProgressBarDesigner, XUI")]
[Description("Themed progress bar: continuous, segmented or marquee, with optional text.")]
public class XProgressBar : XControl
{
    private int _min;
    private int _max = 100;
    private int _value;
    private int _segments = 10;
    private ProgressStyle _style = ProgressStyle.Continuous;
    private Orientation _orientation = Orientation.Horizontal;
    private bool _showText;
    private string _format = "{0}%";
    private Color _bar;
    private Color _barEnd;
    private Color _track;
    private Color _textColor;
    private readonly AnimatedValue _display;
    private readonly AnimatedValue _marquee;

    public XProgressBar()
    {
        SetStyle(ControlStyles.Selectable, false);
        _display = CreateAnimation();
        _marquee = CreateAnimation();
        _marquee.Easing = Easing.Linear;
    }

    protected override Size DefaultSize => new(220, 8);

    [Category("Behavior"), DefaultValue(0)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int Minimum
    {
        get => _min;
        set
        {
            _min = value;
            if (_max < _min)
            {
                _max = _min;
            }

            Value = _value;
        }
    }

    [Category("Behavior"), DefaultValue(100)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int Maximum
    {
        get => _max;
        set
        {
            _max = Math.Max(value, _min);
            Value = _value;
        }
    }

    [Category("Behavior"), DefaultValue(0), Bindable(true)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int Value
    {
        get => _value;
        set
        {
            _value = Math.Clamp(value, _min, _max);
            _display.AnimateTo(Fraction, IsHandleCreated ? AnimationDuration * 2 : 0);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(ProgressStyle.Continuous)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public ProgressStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            if (value == ProgressStyle.Marquee)
            {
                RestartMarquee();
            }

            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(Orientation.Horizontal)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            _orientation = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(4)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override int CornerRadius
    {
        get => base.CornerRadius;
        set => base.CornerRadius = value;
    }

    [Category("Appearance"), DefaultValue(10)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int Segments
    {
        get => _segments;
        set
        {
            _segments = Math.Clamp(value, 2, 100);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool ShowText
    {
        get => _showText;
        set
        {
            _showText = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("{0}%"), Description("{0} = percent, {1} = value, {2} = maximum.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string TextFormat
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color BarColor
    {
        get => _bar;
        set
        {
            _bar = value;
            Invalidate();
        }
    }

    [Category("Colors"), Description("Gradient end. Empty = theme gradient or solid.")]
    public Color BarColorEnd
    {
        get => _barEnd;
        set
        {
            _barEnd = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TrackColor
    {
        get => _track;
        set
        {
            _track = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TextColor
    {
        get => _textColor;
        set
        {
            _textColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeBarColor() => !_bar.IsEmpty;
    private bool ShouldSerializeBarColorEnd() => !_barEnd.IsEmpty;
    private bool ShouldSerializeTrackColor() => !_track.IsEmpty;
    private bool ShouldSerializeTextColor() => !_textColor.IsEmpty;
    private void ResetBarColor() => BarColor = Color.Empty;
    private void ResetBarColorEnd() => BarColorEnd = Color.Empty;
    private void ResetTrackColor() => TrackColor = Color.Empty;
    private void ResetTextColor() => TextColor = Color.Empty;

    private float Fraction => _max == _min ? 0 : (float)(_value - _min) / (_max - _min);

    private void RestartMarquee()
    {
        _marquee.Snap(0);
        _marquee.AnimateTo(1, 1400);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _display.Snap(Fraction);
        if (_style == ProgressStyle.Marquee)
        {
            RestartMarquee();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var r = new RectangleF(0, 0, Width, Height);
        bool vertical = _orientation == Orientation.Vertical;
        float radius = CornerShape == CornerShape.Rectangle
            ? 0f
            : Math.Min(S((float)CornerRadius), Math.Min(Width, Height) / 2f);
        var bar = Enabled ? _bar.Or(t.Accent) : t.TextDisabled;
        var barEnd = _barEnd.Or(t.AccentGradientEnd);
        float angle = vertical ? 270 : 0;
        Painter.FillShape(g, _track.Or(t.Track), r, radius, CornerShape);

        switch (_style)
        {
            case ProgressStyle.Marquee:
                {
                    bool stationary = AnimationDuration == 0 || DesignEnvironment.IsDesignMode(this);
                    float m = stationary ? 0.5f : _marquee.Value;
                    // Do not schedule new frames for the designer or reduced motion.
                    if (!_marquee.IsAnimating && !stationary)
                    {
                        RestartMarquee();
                    }

                    float len = (vertical ? Height : Width) * 0.3f;
                    float total = (vertical ? Height : Width) + len;
                    float pos = -len + total * m;
                    var state = g.Save();
                    using var clip = ShapePath.Create(r, radius, CornerShape);
                    g.SetClip(clip);
                    var br = vertical ? new RectangleF(0, Height - pos - len, Width, len) : new RectangleF(pos, 0, len, Height);
                    Painter.FillShape(g, bar, barEnd, angle, br, radius, CornerShape);

                    g.Restore(state);
                    break;
                }

            case ProgressStyle.Segmented:
                {
                    float f = _display.Value;
                    float gap = S(3f);
                    float len = ((vertical ? Height : Width) - gap * (_segments - 1)) / _segments;
                    int lit = (int)Math.Round(f * _segments);
                    for (int i = 0; i < _segments; i++)
                    {
                        var sr = vertical
                            ? new RectangleF(0, Height - (i + 1) * len - i * gap, Width, len)
                            : new RectangleF(i * (len + gap), 0, len, Height);
                        var c = i < lit
                            ? (barEnd.IsEmpty ? bar : ColorUtil.Blend(bar, barEnd, i / (float)Math.Max(1, _segments - 1)))
                            : _track.Or(t.Track);
                        Painter.FillShape(g, c, sr, Math.Min(radius, len / 2), CornerShape);
                    }

                    break;
                }

            default:
                {
                    float f = _display.Value;
                    if (f <= 0)
                    {
                        break;
                    }

                    var br = vertical ? new RectangleF(0, Height * (1 - f), Width, Height * f) : new RectangleF(0, 0, Width * f, Height);
                    if (br.Width < radius * 2 && !vertical)
                    {
                        br.Width = Math.Max(br.Width, Math.Min(radius * 2, Width));
                    }

                    Painter.FillShape(g, bar, barEnd, angle, br, radius, CornerShape);

                    break;
                }
        }

        if (_showText && _style != ProgressStyle.Marquee)
        {
            string text;
            try
            {
                text = string.Format(_format, (int)Math.Round(Fraction * 100), _value, _max);
            }
            catch (FormatException)
            {
                text = _format;
            }

            TextRenderer.DrawText(
                g,
                text,
                Font,
                ClientRectangle,
                _textColor.Or(t.Text),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
