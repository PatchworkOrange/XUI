namespace XUI.Vector;

/// <summary>
/// Shape factories, bounds, hit testing and translation.
/// </summary>
public static class ShapeGeometry
{
    public static VecShape CreateEllipse(VecPoint a, VecPoint b) => new()
    {
        Kind = ShapeKind.Ellipse,
        Name = "Ellipse",
        Points = [a, b],
    };

    public static VecShape CreateRectangle(VecPoint a, VecPoint b) => new()
    {
        Kind = ShapeKind.Rectangle,
        Name = "Rectangle",
        Points = [a, b],
    };

    public static VecShape CreateLine(VecPoint a, VecPoint b) => new()
    {
        Kind = ShapeKind.Line,
        Name = "Line",
        Points = [a, b],
        Closed = false,
    };

    public static VecShape CreatePolygon(VecPoint center, double radius, int sides, double rotationDegrees = -90)
    {
        var points = new List<VecPoint>();
        for (int i = 0; i < sides; i++)
        {
            double angle = (rotationDegrees + 360.0 * i / sides) * Math.PI / 180.0;
            points.Add(new VecPoint(
                center.X + radius * Math.Cos(angle),
                center.Y + radius * Math.Sin(angle)));
        }

        return new VecShape
        {
            Kind = ShapeKind.Polygon,
            Name = "Polygon",
            Points = points
        };
    }

    public static VecShape CreateStar(VecPoint center, double outerRadius, int pointsCount = 5,
        double innerRatio = 0.5, double rotationDegrees = -90)
    {
        var points = new List<VecPoint>();
        for (int i = 0; i < pointsCount * 2; i++)
        {
            double radius = i % 2 == 0 ? outerRadius : outerRadius * innerRatio;
            double angle = (rotationDegrees + 180.0 * i / pointsCount) * Math.PI / 180.0;
            points.Add(new VecPoint(
                center.X + radius * Math.Cos(angle),
                center.Y + radius * Math.Sin(angle)));
        }

        return new VecShape
        {
            Kind = ShapeKind.Star,
            Name = "Star",
            Points = points
        };
    }

    /// <summary>
    /// Axis-aligned bounds (x, y, width, height); zeros for empty shapes.
    /// </summary>
    public static (double X, double Y, double W, double H) BoundsOf(VecShape shape)
    {
        if (shape.Points.Count == 0)
        {
            return (0, 0, 0, 0);
        }

        if (shape.Kind == ShapeKind.Text)
        {
            var p = shape.Points[0];
            double w = Math.Max(1, shape.Text.Length * shape.FontSize * 0.6);
            return (p.X, p.Y - shape.FontSize, w, shape.FontSize * 1.2);
        }

        double minX = shape.Points.Min(p => p.X);
        double maxX = shape.Points.Max(p => p.X);
        double minY = shape.Points.Min(p => p.Y);
        double maxY = shape.Points.Max(p => p.Y);
        return (minX, minY, maxX - minX, maxY - minY);
    }

    public static void Translate(VecShape shape, double dx, double dy)
    {
        for (int i = 0; i < shape.Points.Count; i++)
        {
            shape.Points[i] = new VecPoint(shape.Points[i].X + dx, shape.Points[i].Y + dy);
        }
    }

    /// <summary>
    /// Hit test in world coordinates; <paramref name="tolerance"/> expands thin geometry.
    /// </summary>
    public static bool HitTest(VecShape shape, VecPoint point, double tolerance = 2)
    {
        double tol = Math.Max(tolerance, shape.StrokeWidth / 2);
        switch (shape.Kind)
        {
            case ShapeKind.Ellipse:
                {
                    var (x, y, w, h) = BoundsOf(shape);
                    if (w <= 0 || h <= 0)
                    {
                        return false;
                    }

                    double cx = x + w / 2;
                    double cy = y + h / 2;
                    double nx = (point.X - cx) / (w / 2 + tol);
                    double ny = (point.Y - cy) / (h / 2 + tol);
                    return nx * nx + ny * ny <= 1;
                }

            case ShapeKind.Rectangle:
                {
                    var (x, y, w, h) = BoundsOf(shape);
                    return point.X >= x - tol && point.X <= x + w + tol
                        && point.Y >= y - tol && point.Y <= y + h + tol;
                }

            case ShapeKind.Line:
                return shape.Points.Count >= 2
                    && DistanceToSegment(point, shape.Points[0], shape.Points[1]) <= tol;
            case ShapeKind.Polygon:
            case ShapeKind.Star:
                return PointInPolygon(point, shape.Points)
                    || DistanceToPolyline(point, shape.Points, closed: true) <= tol;
            case ShapeKind.Path:
                if (shape.Closed && shape.Points.Count >= 3 && PointInPolygon(point, shape.Points))
                {
                    return true;
                }

                return DistanceToPolyline(point, shape.Points, shape.Closed) <= tol;
            case ShapeKind.Text:
                {
                    var (x, y, w, h) = BoundsOf(shape);
                    return point.X >= x - tol && point.X <= x + w + tol
                        && point.Y >= y - tol && point.Y <= y + h + tol;
                }

            default:
                return false;
        }
    }

    private static bool PointInPolygon(VecPoint point, IReadOnlyList<VecPoint> vertices)
    {
        bool inside = false;
        for (int i = 0, j = vertices.Count - 1; i < vertices.Count; j = i++)
        {
            var a = vertices[i];
            var b = vertices[j];
            bool crosses = (a.Y > point.Y) != (b.Y > point.Y)
                && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X;
            if (crosses)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    private static double DistanceToPolyline(VecPoint point, IReadOnlyList<VecPoint> points, bool closed)
    {
        if (points.Count < 2)
        {
            return double.MaxValue;
        }

        double best = double.MaxValue;
        int segments = closed ? points.Count : points.Count - 1;
        for (int i = 0; i < segments; i++)
        {
            best = Math.Min(best, DistanceToSegment(point, points[i], points[(i + 1) % points.Count]));
        }

        return best;
    }

    private static double DistanceToSegment(VecPoint p, VecPoint a, VecPoint b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double len2 = dx * dx + dy * dy;
        double t = len2 == 0 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / len2, 0, 1);
        double px = a.X + t * dx;
        double py = a.Y + t * dy;
        return Math.Sqrt((p.X - px) * (p.X - px) + (p.Y - py) * (p.Y - py));
    }
}
