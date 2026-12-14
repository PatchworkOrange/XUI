using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A circular (ring) progress control with an optional percentage label in the centre. Progress changes are animated.
/// Set <see cref="Indeterminate"/> for a spinning "working…" ring when the amount of work is unknown. Colour follows
/// the theme accent unless <see cref="Color"/> is set.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Minimum), nameof(Maximum), nameof(Thickness), nameof(ShowPercent), nameof(Indeterminate), nameof(Color), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Value))]
[Description("Ring progress indicator with centre percentage; supports an indeterminate spinning mode.")]
public class XCircularProgress : XControl
{
    private readonly AnimatedValue _progress;
    private readonly AnimatedValue _loop;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _value;
    private double _min;
    private double _max = 100;
    private int _thickness = 6;
    private bool _showPercent = true;
    private bool _indeterminate;
    private Color _color = Color.Empty;

    public XCircularProgress()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        _progress = CreateAnimation(0);
        _loop = CreateAnimation();
        _loop.Easing = Easing.Linear;
    }

    protected override Size DefaultSize => new(96, 96);

    /// <summary>
    /// Raised whenever <see cref="Value"/> changes.
    /// </summary>
    public event EventHandler? ValueChanged;

    [Category("Behavior"), DefaultValue(0.0)]
    public double Value
    {
        get => _value;
        set
        {
            value = Math.Clamp(value, _min, _max);
            if (Math.Abs(_value - value) < double.Epsilon)
            {
                return;
            }

            _value = value;
            _progress.AnimateTo((float)Normalized, AnimationDuration <= 0 ? 250 : AnimationDuration);
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0.0)]
    public double Minimum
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
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(100.0)]
    public double Maximum
    {
        get => _max;
        set
        {
            _max = value;
            if (_max < _min)
            {
                _min = _max;
            }

            Value = _value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(6), Description("Ring thickness in logical pixels.")]
    public int Thickness
    {
        get => _thickness;
        set
        {
            _thickness = Math.Max(1, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Show the percentage text in the centre.")]
    public bool ShowPercent
    {
        get => _showPercent;
        set
        {
            _showPercent = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Spin continuously instead of showing a fixed amount.")]
    public bool Indeterminate
    {
        get => _indeterminate;
        set
        {
            _indeterminate = value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Description("Ring colour. Empty = theme accent.")]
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

    private double Normalized => _max <= _min ? 0 : Math.Clamp((_value - _min) / (_max - _min), 0, 1);

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        float size = Math.Min(Width, Height);
        float pad = S(_thickness) + S(2);
        var box = new RectangleF((Width - size) / 2f + pad, (Height - size) / 2f + pad, size - 2 * pad, size - 2 * pad);
        if (box.Width <= 1)
        {
            return;
        }

        Color col = Enabled ? _color.Or(Theme.Accent) : Theme.TextDisabled;

        using var track = new Pen(Enabled ? Theme.Track.Or(ColorUtil.WithAlpha(col, 36)) : Theme.SurfaceAlt, S(_thickness))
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
        if (_indeterminate && Enabled)
        {
            if (!_loop.IsAnimating)
            {
                _loop.AnimateTo(_loop.Target >= 1 ? 0 : 1, 900);
            }

            float phase = (float)(_clock.Elapsed.TotalMilliseconds % 900 / 900);
            g.DrawArc(pen, box.X, box.Y, box.Width, box.Height, phase * 360f - 90f, 110f);
        }
        else
        {
            float sweep = (float)(_progress.Value * 360.0);
            if (sweep > 0.1f)
            {
                g.DrawArc(pen, box.X, box.Y, box.Width, box.Height, -90f, sweep);
            }

            if (_showPercent)
            {
                string txt = Math.Round(Normalized * 100).ToString("0") + "%";
                using var f = new Font(Font.FontFamily, Math.Max(8f, size / 5.5f), FontStyle.Bold, GraphicsUnit.Pixel);
                TextRenderer.DrawText(g, txt, f, new Rectangle(0, 0, Width, Height), Enabled ? Theme.Text : Theme.TextDisabled,
                    TextFormatFlags.HorizontalCenter
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.SingleLine
                        | TextFormatFlags.NoPadding);
            }
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            _progress.Snap((float)Normalized);
            Invalidate();
        }
    }
}
