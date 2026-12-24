using System.Globalization;
using System.Xml.Linq;

namespace XUI.Vector;

/// <summary>
/// Exports shapes to SVG (subset: rect/ellipse/line/polygon/path/text with fill/stroke/opacity).
/// </summary>
public static class SvgSerializer
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Export(IReadOnlyList<VecShape> shapes, int width, int height, Color? background = null)
    {
        var root = new XElement(Svg + "svg",
            new XAttribute("width", width.ToString(Inv)),
            new XAttribute("height", height.ToString(Inv)),
            new XAttribute("viewBox", $"0 0 {width} {height}"));

        if (background is { } bg && bg.A != 0)
        {
            root.Add(new XElement(Svg + "rect",
                new XAttribute("x", "0"), new XAttribute("y", "0"),
                new XAttribute("width", width.ToString(Inv)),
                new XAttribute("height", height.ToString(Inv)),
                new XAttribute("fill", Hex(bg))));
        }

        foreach (var shape in shapes)
        {
            var element = ToElement(shape);
            if (element != null)
            {
                root.Add(element);
            }
        }

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        return doc.ToString();
    }

    private static XElement? ToElement(VecShape shape)
    {
        XElement? element = shape.Kind switch
        {
            ShapeKind.Ellipse => EllipseElement(shape),
            ShapeKind.Rectangle => RectangleElement(shape),
            ShapeKind.Line when shape.Points.Count >= 2 => new XElement(Svg + "line",
                Attr("x1", shape.Points[0].X), Attr("y1", shape.Points[0].Y),
                Attr("x2", shape.Points[shape.Points.Count - 1].X), Attr("y2", shape.Points[shape.Points.Count - 1].Y)),
            ShapeKind.Polygon or ShapeKind.Star => new XElement(Svg + "polygon",
                new XAttribute("points", PointsAttr(shape.Points))),
            ShapeKind.Path => new XElement(Svg + "path",
                new XAttribute("d", PathAttr(shape))),
            ShapeKind.Text when shape.Points.Count >= 1 => new XElement(Svg + "text",
                Attr("x", shape.Points[0].X), Attr("y", shape.Points[0].Y),
                Attr("font-size", shape.FontSize), shape.Text),
            _ => null,
        };
        if (element == null)
        {
            return null;
        }

        if (shape.Kind != ShapeKind.Text)
        {
            if (shape.Kind == ShapeKind.Line)
            {
                element.Add(new XAttribute("stroke", Hex(shape.Stroke)));
                element.Add(new XAttribute("stroke-width", Num(shape.StrokeWidth)));
                ApplyOpacity(element, shape, fill: false);
            }
            else
            {
                element.Add(new XAttribute("fill", Hex(shape.Fill)));
                element.Add(new XAttribute("stroke", Hex(shape.Stroke)));
                element.Add(new XAttribute("stroke-width", Num(shape.StrokeWidth)));
                ApplyOpacity(element, shape, fill: true);
            }
        }
        else
        {
            element.Add(new XAttribute("fill", Hex(shape.Fill)));
            ApplyOpacity(element, shape, fill: true);
        }

        if (shape.Rotation != 0 && shape.Kind is not (ShapeKind.Polygon or ShapeKind.Star))
        {
            var (x, y, w, h) = ShapeGeometry.BoundsOf(shape);
            element.Add(new XAttribute("transform",
                $"rotate({Num(shape.Rotation)} {Num(x + w / 2)} {Num(y + h / 2)})"));
        }

        if (shape.Name.Length > 0)
        {
            element.Add(new XAttribute("id", shape.Name));
        }

        return element;
    }

    private static XElement EllipseElement(VecShape shape)
    {
        var (x, y, w, h) = ShapeGeometry.BoundsOf(shape);
        return new XElement(Svg + "ellipse",
            Attr("cx", x + w / 2), Attr("cy", y + h / 2),
            Attr("rx", w / 2), Attr("ry", h / 2));
    }

    private static XElement RectangleElement(VecShape shape)
    {
        var (x, y, w, h) = ShapeGeometry.BoundsOf(shape);
        var element = new XElement(Svg + "rect",
            Attr("x", x), Attr("y", y), Attr("width", w), Attr("height", h));
        if (shape.CornerRadius > 0)
        {
            element.Add(Attr("rx", shape.CornerRadius));
        }

        return element;
    }

    private static void ApplyOpacity(XElement element, VecShape shape, bool fill)
    {
        if (Math.Abs(shape.Opacity - 1) > 0.001)
        {
            element.Add(new XAttribute(fill ? "fill-opacity" : "opacity", Num(shape.Opacity)));
        }
    }

    private static string PathAttr(VecShape shape)
    {
        if (shape.Points.Count == 0)
        {
            return "";
        }

        var sb = new System.Text.StringBuilder();
        sb.Append($"M{Num(shape.Points[0].X)} {Num(shape.Points[0].Y)}");
        for (int i = 1; i < shape.Points.Count; i++)
        {
            sb.Append($" L{Num(shape.Points[i].X)} {Num(shape.Points[i].Y)}");
        }

        if (shape.Closed)
        {
            sb.Append(" Z");
        }

        return sb.ToString();
    }

    private static string PointsAttr(IReadOnlyList<VecPoint> points) =>
        string.Join(" ", points.Select(p => $"{Num(p.X)},{Num(p.Y)}"));

    private static XAttribute Attr(string name, double value) => new(name, Num(value));
    private static string Num(double value) => value.ToString("0.##", Inv);
    private static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
}
