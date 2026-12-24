using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Controls;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// Word-sized trend chart: the series in a quiet color, the latest point in the accent; optional min / max marks.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(ValuesText))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(ValuesText), nameof(Kind), nameof(HighlightLast), nameof(HighlightExtremes))]
[Description("Sparkline: line, area, column or win/loss micro chart.")]
public class XSparkline : XControl
{
    private double[] _values = [];
    private string _valuesText = "";
    private SparklineKind _kind = SparklineKind.Line;
    private bool _last = true;
    private bool _extremes;
    private Color _color;
    private Color _accent;
    private string _format = "";
    private int _hot = -1;
    private XToolTip? _tip;

    public XSparkline()
    {
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(120, 32);

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double[] Values
    {
        get => _values;
        set
        {
            _values = value ?? [];
            Invalidate();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Values separated by commas or spaces, e.g. 3, 5, 4, 8, 7.")]
    public string ValuesText
    {
        get => _valuesText;
        set
        {
            _valuesText = value ?? "";
            Values = _valuesText.Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries)
                .Select(s => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
                    ? v
                    : double.NaN).Where(v => !double.IsNaN(v)).ToArray();
        }
    }

    [Category("Appearance"), DefaultValue(SparklineKind.Line)]
    public SparklineKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("The latest value in the accent color.")]
    public bool HighlightLast
    {
        get => _last;
        set
        {
            _last = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Mark the highest and lowest values.")]
    public bool HighlightExtremes
    {
        get => _extremes;
        set
        {
            _extremes = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Tooltip value format.")]
    public string ValueFormat
    {
        get => _format;
        set => _format = value ?? "";
    }

    [Category("Colors"), Description("Series color. Empty = a quiet gray.")]
    public Color LineColor
    {
        get => _color;
        set
        {
            _color = value;
            Invalidate();
        }
    }

    [Category("Colors"), Description("Latest-point color. Empty = the first chart color.")]
    public Color AccentColor
    {
        get => _accent;
        set
        {
            _accent = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeLineColor() => !_color.IsEmpty;
    private bool ShouldSerializeAccentColor() => !_accent.IsEmpty;
    private void ResetLineColor() => LineColor = Color.Empty;
    private void ResetAccentColor() => AccentColor = Color.Empty;

    private RectangleF Area => new(S(4f), S(4f), Width - S(8f), Height - S(8f));

    private PointF Pt(int i, double min, double max)
    {
        var a = Area;
        float x = _values.Length == 1 ? a.Left + a.Width / 2 : a.Left + a.Width * i / (_values.Length - 1);
        float y = max == min ? a.Top + a.Height / 2 : (float)(a.Bottom - (_values[i] - min) / (max - min) * a.Height);
        return new PointF(x, y);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var surface = BackColor == SystemColors.Control ? ChartPalette.Surface(t) : BackColor;
        using (var b = new SolidBrush(surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        if (_values.Length == 0)
        {
            return;
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        var quiet = _color.Or(ColorUtil.Blend(surface, t.TextMuted, 0.85f));
        var accent = _accent.Or(ChartPalette.Series(0, t.IsDark));
        double min = _values.Min();
        double max = _values.Max();
        var a = Area;
        if (_kind is SparklineKind.Column or SparklineKind.WinLoss)
        {
            double lo = _kind == SparklineKind.WinLoss ? -1 : Math.Min(0, min);
            double hi = _kind == SparklineKind.WinLoss ? 1 : Math.Max(0, max);
            float slot = a.Width / _values.Length;
            float w = Math.Max(1, Math.Min(slot - S(2f), S(8f)));
            float zero = (float)(a.Bottom - (0 - lo) / (hi - lo) * a.Height);
            for (int i = 0; i < _values.Length; i++)
            {
                double v = _kind == SparklineKind.WinLoss ? Math.Sign(_values[i]) : _values[i];
                float y = (float)(a.Bottom - (v - lo) / (hi - lo) * a.Height);
                var r = RectangleF.FromLTRB(
                    a.Left + i * slot + (slot - w) / 2,
                    Math.Min(y, zero),
                    a.Left + i * slot + (slot + w) / 2,
                    Math.Max(y, zero));
                if (r.Height < 1)
                {
                    r.Height = 1;
                }

                Color c = _kind == SparklineKind.WinLoss
                    ? (_values[i] >= 0 ? accent : ChartPalette.Critical)
                    : (i == _values.Length - 1 && _last) || i == _hot ? accent : quiet;
                using var b = new SolidBrush(c);
                g.FillRectangle(b, r);
            }

            return;
        }

        var pts = Enumerable.Range(0, _values.Length).Select(i => Pt(i, min, max)).ToArray();
        if (_kind == SparklineKind.Area && pts.Length > 1)
        {
            using var path = new GraphicsPath();
            path.AddLines(pts);
            path.AddLine(pts[^1].X, a.Bottom, pts[0].X, a.Bottom);
            path.CloseFigure();
            using var b = new SolidBrush(ColorUtil.WithAlpha(quiet, 40));
            g.FillPath(b, path);
        }

        if (pts.Length > 1)
        {
            using (var pen = new Pen(quiet, Math.Max(1.5f, S(1.5f)))
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                g.DrawLines(pen, pts);
            }
        }

        void Mark(int i, Color c)
        {
            var p = pts[i];
            float r = S(3f);
            using var sb = new SolidBrush(surface);
            g.FillEllipse(sb, p.X - r - S(1.5f), p.Y - r - S(1.5f), (r + S(1.5f)) * 2, (r + S(1.5f)) * 2);
            using var b = new SolidBrush(c);
            g.FillEllipse(b, p.X - r, p.Y - r, r * 2, r * 2);
        }

        if (_extremes)
        {
            Mark(Array.IndexOf(_values, max), quiet);
            Mark(Array.IndexOf(_values, min), quiet);
        }

        if (_last)
        {
            Mark(pts.Length - 1, accent);
        }

        if (_hot >= 0 && _hot < pts.Length)
        {
            Mark(_hot, accent);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_values.Length == 0)
        {
            return;
        }

        var a = Area;
        int i = _values.Length == 1 ? 0 : (int)Math.Round((e.X - a.Left) / a.Width * (_values.Length - 1));
        i = Math.Clamp(i, 0, _values.Length - 1);
        if (i == _hot)
        {
            return;
        }

        _hot = i;
        Invalidate();
        (_tip ??= new XToolTip()).ShowAt(ChartMath.Format(_values[i], _format, true), this, new Point(e.X + S(10), -S(28)), 2000);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        _tip?.Hide(this);
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tip?.Dispose();
        }

        base.Dispose(disposing);
    }
}
