using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace XUI.Charts;

/// <summary>
/// Radial gauge. Arc style is a meter (the fill carries severity, the track is a lighter step of the same color);
/// Needle style is a classic dial with colored bands, ticks and a needle. The value animates; Target adds a marker.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Value), nameof(Minimum), nameof(Maximum), nameof(Style), nameof(RangesText), nameof(Unit), nameof(Label))]
[Description("Radial gauge: meter arc or needle dial with bands, ticks and target.")]
public class XRadialGauge : XGaugeBase
{
    private RadialGaugeStyle _style = RadialGaugeStyle.Arc;
    private float _start = 135;
    private float _sweep = 270;
    private int _thickness = 14;
    private bool _showTicks = true;
    private bool _showTickLabels = true;

    protected override Size DefaultSize => new(220, 200);

    [Category("Appearance"), DefaultValue(RadialGaugeStyle.Arc)]
    public RadialGaugeStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(135f), Description("Angle of the minimum (degrees, 0 = 3 o'clock, clockwise).")]
    public float StartAngle
    {
        get => _start;
        set
        {
            _start = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(270f)]
    public float SweepAngle
    {
        get => _sweep;
        set
        {
            _sweep = Math.Clamp(value, 30, 360);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(14)]
    public int ArcThickness
    {
        get => _thickness;
        set
        {
            _thickness = Math.Clamp(value, 2, 60);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowTicks
    {
        get => _showTicks;
        set
        {
            _showTicks = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowTickLabels
    {
        get => _showTickLabels;
        set
        {
            _showTickLabels = value;
            Invalidate();
        }
    }

    private (PointF Center, float Radius) Geometry(int textBelow)
    {
        // extents of the arc (unit circle) so any sweep fits the control
        float minX = 0;
        float maxX = 0;
        float minY = 0;
        float maxY = 0;
        for (int i = 0; i <= 64; i++)
        {
            double a = (_start + _sweep * i / 64.0) * Math.PI / 180;
            minX = Math.Min(minX, (float)Math.Cos(a));
            maxX = Math.Max(maxX, (float)Math.Cos(a));
            minY = Math.Min(minY, (float)Math.Sin(a));
            maxY = Math.Max(maxY, (float)Math.Sin(a));
        }

        maxY = Math.Max(maxY, 0.35f); // room for the value text
        float pad = S(8f) + (_showTickLabels && _style == RadialGaugeStyle.Needle ? 0 : 0);
        float w = Width - pad * 2;
        float h = Height - pad * 2 - textBelow;
        float r = Math.Max(S(10f), Math.Min(w / (maxX - minX), h / (maxY - minY)));
        var c = new PointF(pad + (-minX) * r + (w - (maxX - minX) * r) / 2, pad + (-minY) * r + (h - (maxY - minY) * r) / 2);
        return (c, r);
    }

    private PointF At(PointF c, float r, double angleDeg)
    {
        double a = angleDeg * Math.PI / 180;
        return new PointF(c.X + (float)Math.Cos(a) * r, c.Y + (float)Math.Sin(a) * r);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var surface = SurfaceColor;
        using (var b = new SolidBrush(surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        int labelH = Label.Length > 0 ? Font.Height + S(4) : 0;
        var (c, r) = Geometry(labelH);
        double shown = Shown.Value;
        float th = Math.Min(S((float)ArcThickness), r * 0.3f);
        var fill = FillFor(Value);

        if (_style == RadialGaugeStyle.Arc)
        {
            float rr = r - th / 2;
            var rect = new RectangleF(c.X - rr, c.Y - rr, rr * 2, rr * 2);
            using (var track = new Pen(TrackFor(fill), th)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                g.DrawArc(track, rect, _start, _sweep);
            }

            float sw = (float)(Fraction(shown) * _sweep);
            if (sw > 0.2f)
            {
                using (var pen = new Pen(FillFor(shown), th)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                })
                {
                    g.DrawArc(pen, rect, _start, sw);
                }
            }

            // range boundaries as small ticks just outside the arc
            using (var tp = new Pen(ChartPalette.Baseline(t), Math.Max(1f, S(1.5f))))
            {
                foreach (var rg in Ranges.Skip(1))
                {
                    double a = _start + Fraction(rg.From) * _sweep;
                    g.DrawLine(tp, At(c, r + S(2f), a), At(c, r + S(6f), a));
                }
            }

            if (_showTickLabels)
            {
                using var small = new Font(Font.FontFamily, Font.Size * 0.85f);
                DrawTextAt(g, FormatValue(Minimum), small, At(c, r - th / 2, _start), t.TextMuted, below: true);
                DrawTextAt(g, FormatValue(Maximum), small, At(c, r - th / 2, _start + _sweep), t.TextMuted, below: true);
            }
        }
        else
        {
            // colored bands on the outer edge
            float bandTh = Math.Max(S(4f), th * 0.45f);
            float br = r - bandTh / 2;
            var brect = new RectangleF(c.X - br, c.Y - br, br * 2, br * 2);
            using (var track = new Pen(ChartPalette.Grid(t), bandTh))
            {
                g.DrawArc(track, brect, _start, _sweep);
            }

            foreach (var rg in Ranges)
            {
                float a0 = (float)(_start + Fraction(rg.From) * _sweep);
                float a1 = (float)(_start + Fraction(rg.To) * _sweep);
                using var bp = new Pen(rg.Color, bandTh);
                g.DrawArc(bp, brect, a0, a1 - a0);
            }

            if (_showTicks)
            {
                var ticks = Ticks(Math.Clamp((int)(r / S(22)), 4, 10));
                using var major = new Pen(t.TextMuted, Math.Max(1f, S(1.5f)));
                using var minor = new Pen(ChartPalette.Baseline(t), 1f);
                using var small = new Font(Font.FontFamily, Font.Size * 0.85f);
                for (int i = 0; i < ticks.Count; i++)
                {
                    double a = _start + Fraction(ticks[i]) * _sweep;
                    g.DrawLine(major, At(c, r - bandTh - S(2f), a), At(c, r - bandTh - S(10f), a));
                    if (_showTickLabels)
                    {
                        DrawTextAt(
                            g,
                            FormatValue(ticks[i]),
                            small,
                            At(c, r - bandTh - S(10f) - small.Height * 0.9f, a),
                            t.TextMuted,
                            below: false);
                    }

                    if (i < ticks.Count - 1)
                    {
                        for (int k = 1; k < 5; k++)
                        {
                            double am = _start + Fraction(ticks[i] + (ticks[i + 1] - ticks[i]) * k / 5) * _sweep;
                            g.DrawLine(minor, At(c, r - bandTh - S(2f), am), At(c, r - bandTh - S(6f), am));
                        }
                    }
                }
            }

            // needle
            double na = _start + Fraction(shown) * _sweep;
            float len = r - bandTh - S(6f);
            var tip = At(c, len, na);
            var left = At(c, S(5f), na - 90);
            var right = At(c, S(5f), na + 90);
            var tail = At(c, S(14f), na + 180);
            using (var nb = new SolidBrush(t.Text))
            {
                g.FillPolygon(nb, [tip, left, tail, right]);
            }

            float hub = S(8f);
            using (var hb = new SolidBrush(FillFor(shown)))
            {
                g.FillEllipse(hb, c.X - hub, c.Y - hub, hub * 2, hub * 2);
            }

            using (var hr = new Pen(surface, S(2f)))
            {
                g.DrawEllipse(hr, c.X - hub, c.Y - hub, hub * 2, hub * 2);
            }
        }

        // target marker
        if (!double.IsNaN(Target))
        {
            double a = _start + Fraction(Target) * _sweep;
            using var tp = new Pen(t.Text, Math.Max(1.5f, S(2f)))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLine(tp, At(c, r + S(3f), a), At(c, r - th - S(3f), a));
        }

        // value
        float valueSize = Math.Max(Font.Size, r / (_style == RadialGaugeStyle.Needle ? 5f : 3.2f) * 72f / DeviceDpi);
        using var big = new Font(Font.FontFamily, valueSize, FontStyle.Bold);
        using var unitFont = new Font(Font.FontFamily, Math.Max(Font.Size * 0.9f, valueSize * 0.45f));
        var text = FormatValue(shown);
        var sz = TextRenderer.MeasureText(g, text, big, Size.Empty, TextFormatFlags.NoPadding);
        var usz = Unit.Length > 0 ? TextRenderer.MeasureText(g, Unit, unitFont, Size.Empty, TextFormatFlags.NoPadding) : Size.Empty;
        float vy = _style == RadialGaugeStyle.Needle ? c.Y + r * 0.3f : c.Y - sz.Height / 2f;
        float vx = c.X - (sz.Width + usz.Width + (usz.Width > 0 ? S(3) : 0)) / 2f;
        TextRenderer.DrawText(g, text, big, new Point((int)vx, (int)vy), t.Text, TextFormatFlags.NoPadding);
        if (usz.Width > 0)
        {
            TextRenderer.DrawText(
                g,
                Unit,
                unitFont,
                new Point((int)(vx + sz.Width + S(3)), (int)(vy + sz.Height - usz.Height - S(2))),
                t.TextMuted,
                TextFormatFlags.NoPadding);
        }

        if (Label.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                Label,
                Font,
                new Rectangle(0, Height - labelH - S(6), Width, labelH),
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    private static void DrawTextAt(Graphics g, string text, Font f, PointF p, Color c, bool below)
    {
        var sz = TextRenderer.MeasureText(g, text, f, Size.Empty, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(
            g,
            text,
            f,
            new Point((int)(p.X - sz.Width / 2f), (int)(below ? p.Y + 2 : p.Y - sz.Height / 2f)),
            c,
            TextFormatFlags.NoPadding);
    }
}
