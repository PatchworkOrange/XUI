namespace XUI.Vector;

/// <summary>
/// One vector shape. Geometry encoding by kind:
/// Ellipse/Rectangle = bounding-box corners [topLeft, bottomRight];
/// Line = [start, end]; Polygon/Star = vertices in order;
/// Path = polyline points (<see cref="Closed"/> fills); Text = [anchor].
/// </summary>
public sealed class VecShape
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public ShapeKind Kind
 { get; set; }

    public List<VecPoint> Points { get; set; } = [];
    public Color Fill { get; set; } = Color.FromArgb(70, 130, 200);
    public Color Stroke { get; set; } = Color.Black;
    public double StrokeWidth { get; set; } = 2;
    public double Opacity { get; set; } = 1;

    public double CornerRadius
 { get; set; }

    public bool Closed { get; set; } = true;
    public string Text { get; set; } = "";
    public double FontSize { get; set; } = 24;

    public double Rotation
 { get; set; }

    public int LayerIndex
 { get; set; }

    public string Name { get; set; } = "";

    public VecShape Clone() => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        Kind = Kind,
        Points = new List<VecPoint>(Points),
        Fill = Fill,
        Stroke = Stroke,
        StrokeWidth = StrokeWidth,
        Opacity = Opacity,
        CornerRadius = CornerRadius,
        Closed = Closed,
        Text = Text,
        FontSize = FontSize,
        Rotation = Rotation,
        LayerIndex = LayerIndex,
        Name = Name,
    };
}
