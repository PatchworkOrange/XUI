using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A single flat shape (rectangle, ellipse, triangle, star, arrow, …) with a 1px border,
/// optional gradient fill, and the shared <see cref="XControl.CornerShape"/> for the rectangle kinds.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Shape))]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Shape), nameof(FillColor), nameof(BorderColor), nameof(BorderWidth), nameof(CornerShape), nameof(CornerRadius), nameof(GradientEndColor))]
[Description("Flat shape control: rectangle, ellipse, triangles, diamond, star, arrows and more.")]
public class XShape : XControl
{
    private XShapeKind _shape = XShapeKind.Rectangle;
    private Color _fillColor;
    private Color _borderColor;
    private Color _gradientEndColor;
    private int _borderWidth = 1;
    private float _gradientAngle = 90f;

    public XShape()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        CornerRadius = 6;
    }

    protected override Size DefaultSize => new(100, 100);

    [Category("Appearance"), DefaultValue(XShapeKind.Rectangle)]
    [Description("The geometry to draw.")]
    public XShapeKind Shape
    {
        get => _shape;
        set
        {
            _shape = value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    [Description("Fill color. Empty uses the theme accent.")]
    public Color FillColor
    {
        get => _fillColor;
        set
        {
            _fillColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeFillColor() => !_fillColor.IsEmpty;
    private void ResetFillColor() => FillColor = Color.Empty;

    [Category("Appearance")]
    [Description("Gradient end color. Empty means a solid fill.")]
    public Color GradientEndColor
    {
        get => _gradientEndColor;
        set
        {
            _gradientEndColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeGradientEndColor() => !_gradientEndColor.IsEmpty;
    private void ResetGradientEndColor() => GradientEndColor = Color.Empty;

    [Category("Appearance"), DefaultValue(90f)]
    [Description("Gradient angle in degrees.")]
    public float GradientAngle
    {
        get => _gradientAngle;
        set
        {
            _gradientAngle = value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    [Description("Border color. Empty uses the theme border.")]
    public Color BorderColor
    {
        get => _borderColor;
        set
        {
            _borderColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeBorderColor() => !_borderColor.IsEmpty;
    private void ResetBorderColor() => BorderColor = Color.Empty;

    [Category("Appearance"), DefaultValue(1)]
    [Description("Border width in logical pixels (1 = super flat). 0 draws no border.")]
    public int BorderWidth
    {
        get => _borderWidth;
        set
        {
            _borderWidth = Math.Max(0, value);
            Invalidate();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        float bw = S((float)_borderWidth);
        var r = new RectangleF(bw / 2f, bw / 2f, Math.Max(0, Width - bw), Math.Max(0, Height - bw));
        if (r.Width <= 1 || r.Height <= 1)
        {
            return;
        }

        using var path = BuildPath(r);
        var fill = _fillColor.Or(Theme.Accent);
        if (!_gradientEndColor.IsEmpty && _gradientEndColor != fill)
        {
            using var brush = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), fill, _gradientEndColor, _gradientAngle);
            g.FillPath(brush, path);
        }
        else
        {
            using var brush = new SolidBrush(fill);
            g.FillPath(brush, path);
        }

        if (_borderWidth > 0)
        {
            using var pen = new Pen(_borderColor.Or(Theme.Border), bw)
            {
                LineJoin = _shape is XShapeKind.Ellipse or XShapeKind.Star ? LineJoin.Round : LineJoin.Miter,
            };
            g.DrawPath(pen, path);
        }
    }

    private GraphicsPath BuildPath(RectangleF r)
    {
        switch (_shape)
        {
            case XShapeKind.Rectangle:
                return ShapePath.Create(r, 0, CornerShape.Rectangle);
            case XShapeKind.RoundedRectangle:
                return ShapePath.Create(
                    r,
                    S((float)CornerRadius),
                    CornerShape == CornerShape.Rectangle ? CornerShape.Rounded : CornerShape);
            case XShapeKind.Ellipse:
                {
                    var p = new GraphicsPath();
                    p.AddEllipse(r);
                    return p;
                }

            case XShapeKind.Diamond:
                return Polygon(r, DiamondPoints(r));
            case XShapeKind.TriangleUp:
                return Polygon(r, new PointF(r.Left, r.Bottom), new PointF(r.Right, r.Bottom), new PointF(CtrX(r), r.Top));
            case XShapeKind.TriangleDown:
                return Polygon(r, new PointF(r.Left, r.Top), new PointF(r.Right, r.Top), new PointF(CtrX(r), r.Bottom));
            case XShapeKind.TriangleLeft:
                return Polygon(r, new PointF(r.Right, r.Top), new PointF(r.Right, r.Bottom), new PointF(r.Left, CtrY(r)));
            case XShapeKind.TriangleRight:
                return Polygon(r, new PointF(r.Left, r.Top), new PointF(r.Left, r.Bottom), new PointF(r.Right, CtrY(r)));
            case XShapeKind.Parallelogram:
                {
                    float slant = Math.Min(S(16f), r.Width * 0.25f);
                    return Polygon(r,
                        new PointF(r.Left + slant, r.Top), new PointF(r.Right, r.Top),
                        new PointF(r.Right - slant, r.Bottom), new PointF(r.Left, r.Bottom));
                }

            case XShapeKind.Pentagon:
                return Polygon(r, RadialPoints(r, 5, -90));
            case XShapeKind.Hexagon:
                return Polygon(r, RadialPoints(r, 6, 0));
            case XShapeKind.Octagon:
                {
                    float c = Math.Min(r.Width, r.Height) * 0.2929f;
                    return Polygon(r,
                        new PointF(r.Left + c, r.Top), new PointF(r.Right - c, r.Top),
                        new PointF(r.Right, r.Top + c), new PointF(r.Right, r.Bottom - c),
                        new PointF(r.Right - c, r.Bottom), new PointF(r.Left + c, r.Bottom),
                        new PointF(r.Left, r.Bottom - c), new PointF(r.Left, r.Top + c));
                }

            case XShapeKind.Star:
                return Polygon(r, StarPoints(r));
            case XShapeKind.Plus:
                {
                    float t = Math.Min(r.Width, r.Height) / 3f;
                    float x0 = CtrX(r) - t / 2f;
                    float x1 = CtrX(r) + t / 2f;
                    float y0 = CtrY(r) - t / 2f;
                    float y1 = CtrY(r) + t / 2f;
                    return Polygon(r,
                        new PointF(x0, r.Top), new PointF(x1, r.Top), new PointF(x1, y0),
                        new PointF(r.Right, y0), new PointF(r.Right, y1), new PointF(x1, y1),
                        new PointF(x1, r.Bottom), new PointF(x0, r.Bottom), new PointF(x0, y1),
                        new PointF(r.Left, y1), new PointF(r.Left, y0), new PointF(x0, y0));
                }

            case XShapeKind.ArrowRight:
                {
                    float shaft = r.Height / 3f;
                    float y0 = CtrY(r) - shaft / 2f;
                    float y1 = CtrY(r) + shaft / 2f;
                    float hx = r.Right - r.Height * 0.45f;
                    return Polygon(r,
                        new PointF(r.Left, y0), new PointF(hx, y0), new PointF(hx, r.Top),
                        new PointF(r.Right, CtrY(r)), new PointF(hx, r.Bottom),
                        new PointF(hx, y1), new PointF(r.Left, y1));
                }

            case XShapeKind.ArrowLeft:
                {
                    float shaft = r.Height / 3f;
                    float y0 = CtrY(r) - shaft / 2f;
                    float y1 = CtrY(r) + shaft / 2f;
                    float hx = r.Left + r.Height * 0.45f;
                    return Polygon(r,
                        new PointF(r.Right, y0), new PointF(hx, y0), new PointF(hx, r.Top),
                        new PointF(r.Left, CtrY(r)), new PointF(hx, r.Bottom),
                        new PointF(hx, y1), new PointF(r.Right, y1));
                }

            default:
                return ShapePath.Create(r, S((float)CornerRadius), CornerShape);
        }
    }

    private static float CtrX(RectangleF r) => r.Left + r.Width / 2f;
    private static float CtrY(RectangleF r) => r.Top + r.Height / 2f;

    private static GraphicsPath Polygon(RectangleF r, params PointF[] points)
    {
        var p = new GraphicsPath();
        if (points.Length >= 2)
        {
            p.AddPolygon(points);
            p.CloseFigure();
        }

        return p;
    }

    private static PointF[] DiamondPoints(RectangleF r) =>
    [
        new(CtrX(r), r.Top), new(r.Right, CtrY(r)),
        new(CtrX(r), r.Bottom), new(r.Left, CtrY(r)),
    ];

    private static PointF[] RadialPoints(RectangleF r, int count, double startDegrees)
    {
        var pts = new PointF[count];
        float cx = CtrX(r);
        float cy = CtrY(r);
        float rx = r.Width / 2f;
        float ry = r.Height / 2f;
        for (int i = 0; i < count; i++)
        {
            double a = (startDegrees + 360d * i / count) * Math.PI / 180d;
            pts[i] = new PointF(cx + (float)(Math.Cos(a) * rx), cy + (float)(Math.Sin(a) * ry));
        }

        return pts;
    }

    private static PointF[] StarPoints(RectangleF r)
    {
        var pts = new PointF[10];
        float cx = CtrX(r);
        float cy = CtrY(r);
        float rx = r.Width / 2f;
        float ry = r.Height / 2f;
        for (int i = 0; i < 10; i++)
        {
            double a = (-90d + 36d * i) * Math.PI / 180d;
            float k = i % 2 == 0 ? 1f : 0.45f;
            pts[i] = new PointF(cx + (float)(Math.Cos(a) * rx * k), cy + (float)(Math.Sin(a) * ry * k));
        }

        return pts;
    }
}
