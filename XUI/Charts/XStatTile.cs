using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// KPI stat tile: label, value (auto-compact: 1,284 / 12.9K / $4.2M), a signed delta vs a named period colored by
/// direction × whether up is good (with an arrow, so color is never alone), and an optional trend sparkline.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Value))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Label), nameof(Value), nameof(ValueFormat), nameof(Delta), nameof(DeltaCaption), nameof(UpIsGood), nameof(TrendText))]
[Description("KPI tile: label, value, delta with arrow, trend sparkline.")]
public class XStatTile : XControl
{
    private string _label = "Revenue";
    private string _format = "";
    private string _prefix = "";
    private string _suffix = "";
    private string _deltaFormat = "+0.0%;-0.0%;0.0%";
    private string _caption = "";
    private string _trendText = "";
    private double _value;
    private double _delta = double.NaN;
    private bool _upIsGood = true;
    private int _radius = 8;
    private double[] _trend = [];

    public XStatTile()
    {
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(240, 120);

    [Category("Data"), DefaultValue("Revenue"), Localizable(true), Description("Sentence case, no trailing colon.")]
    public string Label
    {
        get => _label;
        set
        {
            _label = value ?? "";
            Invalidate();
        }
    }

    [Category("Data"), DefaultValue(0d)]
    public double Value
    {
        get => _value;
        set
        {
            _value = value;
            Invalidate();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Value format (empty = auto-compact).")]
    public string ValueFormat
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Invalidate();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Before the value, e.g. $.")]
    public string Prefix
    {
        get => _prefix;
        set
        {
            _prefix = value ?? "";
            Invalidate();
        }
    }

    [Category("Data"), DefaultValue(""), Description("After the value, e.g. ms.")]
    public string Suffix
    {
        get => _suffix;
        set
        {
            _suffix = value ?? "";
            Invalidate();
        }
    }

    [Category("Delta"), Description("Change vs the comparison period as a fraction (0.12 = +12%). NaN = none.")]
    public double Delta
    {
        get => _delta;
        set
        {
            _delta = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeDelta() => !double.IsNaN(_delta);
    private void ResetDelta() => Delta = double.NaN;

    [Category("Delta"), DefaultValue("+0.0%;-0.0%;0.0%")]
    public string DeltaFormat
    {
        get => _deltaFormat;
        set
        {
            _deltaFormat = value ?? "";
            Invalidate();
        }
    }

    [Category("Delta"), DefaultValue(""), Localizable(true), Description("The named period, e.g. \"vs last month\".")]
    public string DeltaCaption
    {
        get => _caption;
        set
        {
            _caption = value ?? "";
            Invalidate();
        }
    }

    [Category("Delta"), DefaultValue(true), Description("False for metrics where down is good (latency, cost, churn).")]
    public bool UpIsGood
    {
        get => _upIsGood;
        set
        {
            _upIsGood = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(8)]
    public override int CornerRadius
    {
        get => _radius;
        set
        {
            _radius = Math.Max(0, value);
            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double[] Trend
    {
        get => _trend;
        set
        {
            _trend = value ?? [];
            Invalidate();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Trend values (about 12 periods), comma separated.")]
    public string TrendText
    {
        get => _trendText;
        set
        {
            _trendText = value ?? "";
            Trend = _trendText.Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries)
                .Select(s => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
                    ? v
                    : double.NaN).Where(v => !double.IsNaN(v)).ToArray();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(Parent?.BackColor ?? t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        var surface = ChartPalette.Surface(t);
        var card = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        Painter.FillShape(g, t.IsDark ? t.Surface : surface, card, S((float)_radius), CornerShape);
        Painter.DrawShape(g, ColorUtil.WithAlpha(t.Text, 22), 1f, card, S((float)_radius), CornerShape);
        int pad = S(14);
        TextRenderer.DrawText(
            g,
            _label,
            Font,
            new Rectangle(pad, pad, Width - pad * 2, Font.Height + S(2)),
            t.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        string value = _prefix + ChartMath.Format(_value, _format, compact: true) + _suffix;
        float size = Math.Max(Font.Size * 1.6f, Math.Min(Height / 4.2f, Width / Math.Max(4, value.Length) * 0.9f) * 72f / DeviceDpi);
        using var big = new Font(Font.FontFamily, size, FontStyle.Bold);
        int vy = pad + Font.Height + S(4);
        TextRenderer.DrawText(g, value, big, new Point(pad - S(2), vy), t.Text, TextFormatFlags.NoPadding);
        int dy = vy + big.Height + S(4);
        if (!double.IsNaN(_delta))
        {
            bool up = _delta > 0;
            bool flat = _delta == 0;
            bool good = flat || up == _upIsGood;
            var color = flat ? t.TextMuted : good ? (t.IsDark ? ChartPalette.Good : Color.FromArgb(0, 99, 0)) : ChartPalette.Critical;
            string arrow = flat ? "–" : up ? "▲" : "▼";
            string text;
            try
            {
                text = _delta.ToString(_deltaFormat, CultureInfo.CurrentCulture);
            }
            catch (FormatException)
            {
                text = _delta.ToString("P1", CultureInfo.CurrentCulture);
            }

            using var small = new Font(Font.FontFamily, Font.Size * 0.8f);
            var asz = TextRenderer.MeasureText(g, arrow, small, Size.Empty, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, arrow, small, new Point(pad, dy + (Font.Height - asz.Height) / 2), color, TextFormatFlags.NoPadding);
            using var bold = new Font(Font, FontStyle.Bold);
            var dsz = TextRenderer.MeasureText(g, text, bold, Size.Empty, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, text, bold, new Point(pad + asz.Width + S(4), dy), color, TextFormatFlags.NoPadding);
            if (_caption.Length > 0)
            {
                TextRenderer.DrawText(
                    g,
                    _caption,
                    Font,
                    new Point(pad + asz.Width + S(4) + dsz.Width + S(6), dy),
                    t.TextMuted,
                    TextFormatFlags.NoPadding);
            }
        }

        if (_trend.Length > 1)
        {
            // trend in the de-emphasis gray, current period in the accent
            var area = new RectangleF(Width * 0.58f, pad + S(2), Width * 0.42f - pad, Math.Min(S(34), Height * 0.3f));
            double min = _trend.Min();
            double max = _trend.Max();
            var pts = _trend
                .Select((v, i) => new PointF(
                    area.Left + area.Width * i / (_trend.Length - 1),
                    max == min ? area.Top + area.Height / 2 : (float)(area.Bottom - (v - min) / (max - min) * area.Height)))
                .ToArray();
            using (var pen = new Pen(ColorUtil.Blend(surface, t.TextMuted, 0.8f), Math.Max(1.5f, S(1.5f)))
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                g.DrawLines(pen, pts);
            }

            float r = S(3f);
            var last = pts[^1];
            using (var sb = new SolidBrush(t.IsDark ? t.Surface : surface))
            {
                g.FillEllipse(sb, last.X - r - S(1.5f), last.Y - r - S(1.5f), (r + S(1.5f)) * 2, (r + S(1.5f)) * 2);
            }

            using (var ab = new SolidBrush(ChartPalette.Series(0, t.IsDark)))
            {
                g.FillEllipse(ab, last.X - r, last.Y - r, r * 2, r * 2);
            }
        }
    }
}
