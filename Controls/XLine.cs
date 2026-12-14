using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A single flat line (horizontal or vertical) with styled caps/dashes and an optional
/// gradient, at a super-flat 1px thickness by default. For a divider with a caption use <see cref="XSeparator"/>.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Orientation))]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Orientation), nameof(Thickness), nameof(LineColor), nameof(Style), nameof(StartCap), nameof(EndCap), nameof(GradientEndColor))]
[Description("Flat horizontal/vertical line with dash style, caps and optional gradient.")]
public class XLine : XControl
{
    private Orientation _orientation = Orientation.Horizontal;
    private int _thickness = 1;
    private Color _color;
    private Color _gradientEndColor;
    private DashStyle _style = DashStyle.Solid;
    private LineCap _startCap = LineCap.Flat;
    private LineCap _endCap = LineCap.Flat;
    private float _gradientAngle = 0f;

    public XLine()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }

    protected override Size DefaultSize => new(200, 8);

    [Category("Appearance"), DefaultValue(Orientation.Horizontal)]
    [Description("Whether the line runs horizontally or vertically.")]
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            _orientation = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(1)]
    [Description("Line thickness in logical pixels (1 = super flat).")]
    public int Thickness
    {
        get => _thickness;
        set
        {
            _thickness = Math.Clamp(value, 1, 64);
            Invalidate();
        }
    }

    [Category("Appearance")]
    [Description("Line color. Empty uses the theme border.")]
    public Color LineColor
    {
        get => _color;
        set
        {
            _color = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeLineColor() => !_color.IsEmpty;
    private void ResetLineColor() => LineColor = Color.Empty;

    [Category("Appearance")]
    [Description("Gradient end color along the line direction. Empty means a solid line.")]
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

    [Category("Appearance"), DefaultValue(0f)]
    [Description("Gradient angle in degrees (0 = start to end along the line).")]
    public float GradientAngle
    {
        get => _gradientAngle;
        set
        {
            _gradientAngle = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(DashStyle.Solid)]
    [Description("Dash pattern of the line.")]
    public DashStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(LineCap.Flat)]
    [Description("Cap at the start of the line.")]
    public LineCap StartCap
    {
        get => _startCap;
        set
        {
            _startCap = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(LineCap.Flat)]
    [Description("Cap at the end of the line.")]
    public LineCap EndCap
    {
        get => _endCap;
        set
        {
            _endCap = value;
            Invalidate();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        float th = S((float)_thickness);
        if (th <= 0)
        {
            return;
        }

        PointF start;
        PointF end;
        if (_orientation == Orientation.Vertical)
        {
            float x = Width / 2f;
            start = new PointF(x, CapInset(_startCap, th));
            end = new PointF(x, Height - CapInset(_endCap, th));
        }
        else
        {
            float y = Height / 2f;
            start = new PointF(CapInset(_startCap, th), y);
            end = new PointF(Width - CapInset(_endCap, th), y);
        }

        if (end.X < start.X || end.Y < start.Y)
        {
            return;
        }

        var color = _color.Or(Theme.Border);
        using var pen = new Pen(color, th)
        {
            DashStyle = _style,
            StartCap = _startCap,
            EndCap = _endCap
        };
        if (!_gradientEndColor.IsEmpty && _gradientEndColor != color)
        {
            var bounds = new RectangleF(start, new SizeF(Math.Max(1, end.X - start.X), Math.Max(1, end.Y - start.Y)));
            if (bounds.Width < 1)
            {
                bounds.Width = 1;
            }

            if (bounds.Height < 1)
            {
                bounds.Height = 1;
            }

            pen.Brush = new LinearGradientBrush(bounds, color, _gradientEndColor, _gradientAngle);
        }

        g.DrawLine(pen, start, end);
    }

    private static float CapInset(LineCap cap, float thickness) => cap switch
    {
        LineCap.Square or LineCap.Round or LineCap.RoundAnchor or LineCap.SquareAnchor => thickness / 2f,
        LineCap.DiamondAnchor or LineCap.ArrowAnchor => thickness,
        _ => thickness / 2f,
    };
}
