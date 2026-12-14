using System.Drawing.Drawing2D;

namespace XUI.Vector;

/// <summary>
/// Draws <see cref="VecShape"/>s with GDI+ (used by the canvas and PNG export).
/// </summary>
public static class ShapeRenderer
{
    public static void Draw(Graphics graphics, VecShape shape)
    {
        if (shape.Points.Count == 0)
        {
            return;
        }

        var state = graphics.Save();
        try
        {
            if (shape.Rotation != 0 && shape.Kind != ShapeKind.Polygon && shape.Kind != ShapeKind.Star)
            {
                var (x, y, w, h) = ShapeGeometry.BoundsOf(shape);
                graphics.TranslateTransform((float)(x + w / 2), (float)(y + h / 2));
                graphics.RotateTransform((float)shape.Rotation);
                graphics.TranslateTransform((float)(-(x + w / 2)), (float)(-(y + h / 2)));
            }

            DrawUnrotated(graphics, shape);
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    private static void DrawUnrotated(Graphics graphics, VecShape shape)
    {
        Color fill = WithOpacity(shape.Fill, shape.Opacity);
        Color stroke = WithOpacity(shape.Stroke, shape.Opacity);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(stroke, Math.Max(0.01f, (float)shape.StrokeWidth));

        switch (shape.Kind)
        {
            case ShapeKind.Ellipse:
                {
                    var (x, y, w, h) = ShapeGeometry.BoundsOf(shape);
                    var rect = new RectangleF((float)x, (float)y, (float)w, (float)h);
                    graphics.FillEllipse(brush, rect);
                    graphics.DrawEllipse(pen, rect);
                    break;
                }

            case ShapeKind.Rectangle:
                {
                    var (x, y, w, h) = ShapeGeometry.BoundsOf(shape);
                    var rect = new RectangleF((float)x, (float)y, (float)w, (float)h);
                    if (shape.CornerRadius > 0)
                    {
                        using var path = RoundedRect(rect, (float)shape.CornerRadius);
                        graphics.FillPath(brush, path);
                        graphics.DrawPath(pen, path);
                    }
                    else
                    {
                        graphics.FillRectangle(brush, rect);
                        graphics.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                    }

                    break;
                }

            case ShapeKind.Line:
                if (shape.Points.Count >= 2)
                {
                    graphics.DrawLine(pen, ToPointF(shape.Points[0]), ToPointF(shape.Points[1]));
                }

                break;
            case ShapeKind.Polygon:
            case ShapeKind.Star:
                {
                    using var path = PolygonPath(shape.Points.ToArray(), closed: true);
                    graphics.FillPath(brush, path);
                    graphics.DrawPath(pen, path);
                    break;
                }

            case ShapeKind.Path:
                {
                    if (shape.Points.Count < 2)
                    {
                        break;
                    }

                    using var path = PolygonPath(shape.Points.ToArray(), shape.Closed);
                    if (shape.Closed && shape.Points.Count >= 3)
                    {
                        graphics.FillPath(brush, path);
                    }

                    graphics.DrawPath(pen, path);
                    break;
                }

            case ShapeKind.Text:
                {
                    var p = shape.Points[0];
                    float size = (float)Math.Max(1, shape.FontSize);
                    using var font = new Font("Segoe UI", size);
                    graphics.DrawString(shape.Text, font, brush, (float)p.X, (float)(p.Y - size));
                    break;
                }
        }
    }

    private static PointF ToPointF(VecPoint p) => new((float)p.X, (float)p.Y);

    private static Color WithOpacity(Color color, double opacity)
    {
        double factor = Math.Clamp(opacity, 0, 1) * (color.A / 255.0);
        return Color.FromArgb((int)Math.Round(255 * factor), color.R, color.G, color.B);
    }

    private static GraphicsPath PolygonPath(VecPoint[] points, bool closed)
    {
        var path = new GraphicsPath();
        if (points.Length == 0)
        {
            return path;
        }

        path.StartFigure();
        for (int i = 1; i < points.Length; i++)
        {
            path.AddLine(ToPointF(points[i - 1]), ToPointF(points[i]));
        }

        if (closed && points.Length > 2)
        {
            path.CloseFigure();
        }

        return path;
    }

    private static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        if (d <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
