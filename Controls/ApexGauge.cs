using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Drawing;

namespace XUI.Controls;

/// <summary>
/// A radial gauge with an animated needle, a colored value arc, optional warning/critical zones and a center
/// readout. Driven by the suite's frame-pacer (no timers), so the needle eases to new values. Useful for
/// diagnostics dashboards — CPU, temperature, memory, throughput.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Value), nameof(Minimum), nameof(Maximum), nameof(WarningLevel), nameof(CriticalLevel), nameof(ShowZones), nameof(Caption), nameof(Unit), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Value))]
[Description("Radial gauge with an animated needle and colored value arc.")]
public class XGauge : XControl
{
    private readonly AnimatedValue _needle;
    private double _value;
    private double _min;
    private double _max = 100;
    private double _warn = 70;
    private double _crit = 90;
    private string _caption = "";
    private string _unit = "%";
    private bool _showZones = true;

    public XGauge()
    {
        SetStyle(ControlStyles.ResizeRedraw, true);
        _needle = CreateAnimation();
        Size = new Size(200, 180);
    }

    protected override Size DefaultSize => new(200, 180);

    [Category("Behavior"), DefaultValue(0.0), Description("Current value (animates to this).")]
    public double Value
    {
        get => _value;
        set
        {
            _value = value;
            _needle.AnimateTo((float)Norm(value), 450);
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
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(70.0), Description("Start of the warning (amber) zone.")]
    public double WarningLevel
    {
        get => _warn;
        set
        {
            _warn = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(90.0), Description("Start of the critical (red) zone.")]
    public double CriticalLevel
    {
        get => _crit;
        set
        {
            _crit = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowZones
    {
        get => _showZones;
        set
        {
            _showZones = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("")]
    public string Caption
    {
        get => _caption;
        set
        {
            _caption = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("%")]
    public string Unit
    {
        get => _unit;
        set
        {
            _unit = value ?? "";
            Invalidate();
        }
    }

    private double Norm(double v) => _max <= _min ? 0 : Math.Clamp((v - _min) / (_max - _min), 0, 1);

    private const float StartAngle = 135f;   // sweep from 135° clockwise 270°
    private const float SweepAngle = 270f;

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var t = Theme;

        int size = Math.Min(Width, Height - S(10));
        float thick = size * 0.10f;
        var rect = new RectangleF((Width - size) / 2f + thick / 2, S(6) + thick / 2, size - thick, size - thick);
        var center = new PointF(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);

        // track
        using (var pen = new Pen(t.Track, thick)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        })
        {
            g.DrawArc(pen, rect, StartAngle, SweepAngle);
        }

        // zones
        if (_showZones)
        {
            float wn = (float)Norm(_warn);
            float cn = (float)Norm(_crit);
            using var warnPen = new Pen(t.Warning, thick * 0.5f);
            using var critPen = new Pen(t.Danger, thick * 0.5f);
            g.DrawArc(warnPen, rect, StartAngle + SweepAngle * wn, SweepAngle * (cn - wn));
            g.DrawArc(critPen, rect, StartAngle + SweepAngle * cn, SweepAngle * (1 - cn));
        }

        // value arc (needle animation value)
        float frac = _needle.Value;
        Color arcColor = _value >= _crit ? t.Danger : _value >= _warn ? t.Warning : t.Accent;
        using (var pen = new Pen(arcColor, thick)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        })
        {
            if (frac > 0.001f)
            {
                g.DrawArc(pen, rect, StartAngle, SweepAngle * frac);
            }
        }

        // needle
        double ang = (StartAngle + SweepAngle * frac) * Math.PI / 180.0;
        float nlen = rect.Width / 2 - thick * 0.3f;
        var tip = new PointF(center.X + (float)Math.Cos(ang) * nlen, center.Y + (float)Math.Sin(ang) * nlen);
        using (var pen = new Pen(t.Text, S(3))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        })
        {
            g.DrawLine(pen, center, tip);
        }

        using (var hub = new SolidBrush(arcColor))
        {
            g.FillEllipse(hub, center.X - S(6), center.Y - S(6), S(12), S(12));
        }

        // center readout
        string val = Math.Abs(_value % 1) < 0.01 ? _value.ToString("0") : _value.ToString("0.0");
        using var big = new Font(Font.FontFamily, Font.Size * 1.8f, FontStyle.Bold);
        var txt = val + _unit;
        var tsz = g.MeasureString(txt, big);
        using (var tb = new SolidBrush(arcColor))
        {
            g.DrawString(txt, big, tb, center.X - tsz.Width / 2, center.Y + S(6));
        }

        if (_caption.Length > 0)
        {
            var csz = g.MeasureString(_caption, Font);
            using var cb = new SolidBrush(t.TextMuted);
            g.DrawString(_caption, Font, cb, center.X - csz.Width / 2, rect.Bottom - S(2));
        }
    }
}
