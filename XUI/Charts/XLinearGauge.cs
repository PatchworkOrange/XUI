using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Drawing;

namespace XUI.Charts;

/// <summary>
/// Linear gauge (meter / bullet bar): track, severity fill, bands, ticks, target marker; horizontal or vertical.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Value), nameof(Minimum), nameof(Maximum), nameof(Orientation), nameof(RangesText), nameof(Target), nameof(Label))]
[Description("Linear gauge with severity fill, bands, ticks and target marker.")]
public class XLinearGauge : XGaugeBase
{
    private Orientation _orientation = Orientation.Horizontal;
    private int _thickness = 10;
    private bool _showTicks = true;
    private bool _showValue = true;

    protected override Size DefaultSize => new(280, 72);

    [Category("Appearance"), DefaultValue(Orientation.Horizontal)]
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            _orientation = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(10)]
    public int BarThickness
    {
        get => _thickness;
        set
        {
            _thickness = Math.Clamp(value, 3, 60);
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
    public bool ShowValue
    {
        get => _showValue;
        set
        {
            _showValue = value;
            Invalidate();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(SurfaceColor))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        double shown = Shown.Value;
        var fill = FillFor(Value);
        float th = S((float)BarThickness);
        bool vertical = _orientation == Orientation.Vertical;
        using var bold = new Font(Font, FontStyle.Bold);
        string valueText = FormatValue(shown) + (Unit.Length > 0 ? " " + Unit : "");
        int pad = S(6);

        RectangleF track;
        if (!vertical)
        {
            int top = pad;
            if (Label.Length > 0 || _showValue)
            {
                TextRenderer.DrawText(
                    g,
                    Label,
                    Font,
                    new Rectangle(pad, top, Width - pad * 2, Font.Height + S(2)),
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (_showValue)
                {
                    TextRenderer.DrawText(
                        g,
                        valueText,
                        bold,
                        new Rectangle(pad, top, Width - pad * 2, Font.Height + S(2)),
                        t.Text,
                        TextFormatFlags.Right);
                }

                top += Font.Height + S(6);
            }

            track = new RectangleF(pad + th / 2, top + S(4), Width - pad * 2 - th, th);
        }
        else
        {
            int bottom = Height - pad;
            if (_showValue)
            {
                TextRenderer.DrawText(
                    g,
                    valueText,
                    bold,
                    new Rectangle(0, bottom - Font.Height, Width, Font.Height + S(2)),
                    t.Text,
                    TextFormatFlags.HorizontalCenter);
                bottom -= Font.Height + S(6);
            }

            if (Label.Length > 0)
            {
                TextRenderer.DrawText(
                    g,
                    Label,
                    Font,
                    new Rectangle(0, pad, Width, Font.Height + S(2)),
                    t.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            }

            int top = pad + (Label.Length > 0 ? Font.Height + S(8) : 0);
            track = new RectangleF((Width - th) / 2f - (_showTicks ? S(10) : 0), top + S(4), th, bottom - top - S(8));
        }

        // track, bands under the track edge, fill
        Painter.FillShape(g, TrackFor(fill), track, th / 2, CornerShape);
        foreach (var rg in Ranges)
        {
            float a = (float)Fraction(rg.From);
            float b = (float)Fraction(rg.To);
            var br = vertical
                ? RectangleF.FromLTRB(
                    track.Right + S(3),
                    track.Bottom - b * track.Height,
                    track.Right + S(6),
                    track.Bottom - a * track.Height)
                : RectangleF.FromLTRB(track.Left + a * track.Width, track.Bottom + S(3), track.Left + b * track.Width, track.Bottom + S(6));
            using var bb = new SolidBrush(rg.Color);
            g.FillRectangle(bb, br);
        }

        float f = (float)Fraction(shown);
        if (f > 0)
        {
            var fr = vertical
                ? RectangleF.FromLTRB(track.Left, track.Bottom - Math.Max(th, f * track.Height), track.Right, track.Bottom)
                : new RectangleF(track.Left, track.Top, Math.Max(th, f * track.Width), th);
            Painter.FillShape(g, FillFor(shown), fr, th / 2, CornerShape);
        }

        if (!double.IsNaN(Target))
        {
            float tf = (float)Fraction(Target);
            using var tp = new Pen(t.Text, Math.Max(1.5f, S(2f)))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            if (vertical)
            {
                float y = track.Bottom - tf * track.Height;
                g.DrawLine(tp, track.Left - S(4), y, track.Right + S(4), y);
            }
            else
            {
                float x = track.Left + tf * track.Width;
                g.DrawLine(tp, x, track.Top - S(4), x, track.Bottom + S(4));
            }
        }

        if (_showTicks)
        {
            using var small = new Font(Font.FontFamily, Font.Size * 0.85f);
            var ticks = Ticks(Math.Clamp((int)((vertical ? track.Height : track.Width) / S(56)), 2, 10));
            foreach (var v in ticks)
            {
                float tf = (float)Fraction(v);
                var text = FormatValue(v);
                var sz = TextRenderer.MeasureText(g, text, small, Size.Empty, TextFormatFlags.NoPadding);
                if (vertical)
                {
                    TextRenderer.DrawText(
                        g,
                        text,
                        small,
                        new Point((int)track.Right + S(10), (int)(track.Bottom - tf * track.Height - sz.Height / 2f)),
                        t.TextMuted,
                        TextFormatFlags.NoPadding);
                }
                else
                {
                    TextRenderer.DrawText(
                        g,
                        text,
                        small,
                        new Point(
                            (int)Math.Clamp(track.Left + tf * track.Width - sz.Width / 2f, 0, Width - sz.Width),
                            (int)track.Bottom + S(9)),
                        t.TextMuted,
                        TextFormatFlags.NoPadding);
                }
            }
        }
    }
}
