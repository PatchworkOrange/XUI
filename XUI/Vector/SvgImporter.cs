using System.Globalization;
using System.Xml.Linq;

namespace XUI.Vector;

/// <summary>
/// Imports the SVG subset written by <see cref="SvgSerializer"/> (rect, ellipse,
/// circle, line, polyline, polygon, path M/L/H/V/Z and C/Q/A endpoints, text).
/// Unknown elements are skipped; transform attributes other than rotate are ignored.
/// </summary>
public static class SvgImporter
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static (List<VecShape> Shapes, int Width, int Height) Parse(string svgText)
    {
        var doc = XDocument.Parse(svgText);
        var root = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "svg")
            ?? throw new InvalidDataException("No <svg> element found.");

        int width = ParseInt(root, "width", 1200);
        int height = ParseInt(root, "height", 800);
        if (width <= 0 || height <= 0)
        {
            string? viewBox = Attr(root, "viewBox") ?? Attr(root, "viewbox");
            if (viewBox != null)
            {
                var parts = viewBox.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 4 && double.TryParse(parts[2], NumberStyles.Float, Inv, out double w)
                    && double.TryParse(parts[3], NumberStyles.Float, Inv, out double h))
                {
                    width = Math.Max(1, (int)Math.Round(w));
                    height = Math.Max(1, (int)Math.Round(h));
                }
            }
        }

        var shapes = new List<VecShape>();
        foreach (var element in root.Descendants())
        {
            var shape = element.Name.LocalName switch
            {
                "rect" => ParseRect(element),
                "ellipse" => ParseEllipse(element),
                "circle" => ParseCircle(element),
                "line" => ParseLine(element),
                "polyline" => ParsePoints(element, ShapeKind.Path, closed: false),
                "polygon" => ParsePoints(element, ShapeKind.Polygon, closed: true),
                "path" => ParsePath(element),
                "text" => ParseText(element),
                _ => null,
            };
            if (shape != null)
            {
                shapes.Add(shape);
            }
        }

        return (shapes, width, height);
    }

    private static VecShape? ParseRect(XElement e)
    {
        double x = Num(e, "x");
        double y = Num(e, "y");
        double w = Num(e, "width");
        double h = Num(e, "height");
        if (w <= 0 || h <= 0)
        {
            return null;
        }

        var shape = ShapeGeometry.CreateRectangle(new VecPoint(x, y), new VecPoint(x + w, y + h));
        shape.CornerRadius = Num(e, "rx");
        ApplyStyle(e, shape);
        return shape;
    }

    private static VecShape? ParseEllipse(XElement e)
    {
        double cx = Num(e, "cx");
        double cy = Num(e, "cy");
        double rx = Num(e, "rx");
        double ry = Num(e, "ry");
        if (rx <= 0 || ry <= 0)
        {
            return null;
        }

        var shape = ShapeGeometry.CreateEllipse(new VecPoint(cx - rx, cy - ry), new VecPoint(cx + rx, cy + ry));
        ApplyStyle(e, shape);
        return shape;
    }

    private static VecShape? ParseCircle(XElement e)
    {
        double cx = Num(e, "cx");
        double cy = Num(e, "cy");
        double r = Num(e, "r");
        if (r <= 0)
        {
            return null;
        }

        var shape = ShapeGeometry.CreateEllipse(new VecPoint(cx - r, cy - r), new VecPoint(cx + r, cy + r));
        ApplyStyle(e, shape);
        return shape;
    }

    private static VecShape? ParseLine(XElement e)
    {
        var shape = ShapeGeometry.CreateLine(
            new VecPoint(Num(e, "x1"), Num(e, "y1")),
            new VecPoint(Num(e, "x2"), Num(e, "y2")));
        ApplyStyle(e, shape);
        return shape;
    }

    private static VecShape? ParsePoints(XElement e, ShapeKind kind, bool closed)
    {
        string? points = Attr(e, "points");
        if (string.IsNullOrWhiteSpace(points))
        {
            return null;
        }

        var pts = ParsePointList(points);
        if (pts.Count < 2)
        {
            return null;
        }

        var shape = new VecShape
        {
            Kind = kind,
            Name = kind.ToString(),
            Points = pts,
            Closed = closed
        };
        ApplyStyle(e, shape);
        return shape;
    }

    private static VecShape? ParsePath(XElement e)
    {
        string? d = Attr(e, "d");
        if (string.IsNullOrWhiteSpace(d))
        {
            return null;
        }

        var points = ParsePathData(d, out bool closed);
        if (points.Count < 2 && !closed)
        {
            return points.Count == 0 ? null : null;
        }

        var shape = new VecShape
        {
            Kind = ShapeKind.Path,
            Name = "Path",
            Points = points,
            Closed = closed
        };
        ApplyStyle(e, shape);
        return shape;
    }

    private static VecShape? ParseText(XElement e)
    {
        double x = Num(e, "x");
        double y = Num(e, "y");
        var shape = new VecShape
        {
            Kind = ShapeKind.Text,
            Name = "Text",
            Points = [new VecPoint(x, y)],
            Text = e.Value.Trim(),
            FontSize = Num(e, "font-size", 24),
            Closed = false,
        };
        ApplyStyle(e, shape);
        return shape;
    }

    // ---------------------------------------------------------------- style

    private static void ApplyStyle(XElement e, VecShape shape)
    {
        if (Attr(e, "fill") is { } fill)
        {
            shape.Fill = ParseColor(fill, shape.Fill);
        }

        if (Attr(e, "stroke") is { } stroke)
        {
            shape.Stroke = ParseColor(stroke, shape.Stroke);
        }

        if (Attr(e, "stroke-width") is { } sw && double.TryParse(sw, NumberStyles.Float, Inv, out double widthValue))
        {
            shape.StrokeWidth = widthValue;
        }

        if (double.TryParse(Attr(e, "fill-opacity") ?? Attr(e, "opacity") ?? "", NumberStyles.Float, Inv, out double opacity))
        {
            shape.Opacity = Math.Clamp(opacity, 0, 1);
        }

        if (Attr(e, "id") is { Length: > 0 } id)
        {
            shape.Name = id;
        }
    }

    private static Color ParseColor(string value, Color fallback)
    {
        string v = value.Trim().ToLowerInvariant();
        if (v == "none" || v == "transparent")
        {
            return Color.Transparent;
        }

        if (v.StartsWith('#') && v.Length == 7
            && int.TryParse(v.AsSpan(1), NumberStyles.HexNumber, Inv, out int rgb))
        {
            return Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        if (v.StartsWith('#') && v.Length == 9
            && int.TryParse(v.AsSpan(1), NumberStyles.HexNumber, Inv, out int argb))
        {
            return Color.FromArgb((argb >> 24) & 0xFF, (argb >> 16) & 0xFF, (argb >> 8) & 0xFF, argb & 0xFF);
        }

        return v switch
        {
            "black" => Color.Black,
            "white" => Color.White,
            "red" => Color.Red,
            "green" => Color.Green,
            "blue" => Color.Blue,
            "yellow" => Color.Yellow,
            "gray" or "grey" => Color.Gray,
            "orange" => Color.Orange,
            "purple" => Color.Purple,
            _ => fallback,
        };
    }

    // ---------------------------------------------------------------- path data

    private static List<VecPoint> ParsePathData(string d, out bool closed)
    {
        closed = false;
        var tokens = System.Text.RegularExpressions.Regex
            .Matches(d, @"[MLHVZCSQTAmlhvzcsqta]|-?\d*\.?\d+(?:e[-+]?\d+)?", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            .Select(m => m.Value)
            .ToList();

        var points = new List<VecPoint>();
        char command = 'M';
        double cx = 0;
        double cy = 0;
        int i = 0;

        double NextNum() => double.Parse(tokens[i++], NumberStyles.Float, Inv);
        bool IsCommand(string token) => token.Length == 1 && char.IsLetter(token[0]);

        while (i < tokens.Count)
        {
            if (IsCommand(tokens[i]))
            {
                command = tokens[i++][0];
            }

            bool rel = char.IsLower(command);
            char cmd = char.ToUpperInvariant(command);

            if (cmd == 'Z')
            {
                closed = true;
                break;
            }

            if (i >= tokens.Count)
            {
                break;
            }

            switch (cmd)
            {
                case 'M':
                case 'L':
                    {
                        double x = NextNum();
                        double y = NextNum();
                        var p = rel ? new VecPoint(cx + x, cy + y) : new VecPoint(x, y);
                        points.Add(p);
                        cx = p.X;
                        cy = p.Y;
                        if (cmd == 'M')
                        {
                            command = rel ? 'l' : 'L';
                        }

                        break;
                    }

                case 'H':
                    {
                        double x = NextNum();
                        cx = rel ? cx + x : x;
                        points.Add(new VecPoint(cx, cy));
                        break;
                    }

                case 'V':
                    {
                        double y = NextNum();
                        cy = rel ? cy + y : y;
                        points.Add(new VecPoint(cx, cy));
                        break;
                    }

                case 'C':
                    NextNum();
                    NextNum();
                    NextNum();
                    NextNum();
                    {
                        double x = NextNum();
                        double y = NextNum();
                        var p = rel ? new VecPoint(cx + x, cy + y) : new VecPoint(x, y);
                        points.Add(p);
                        cx = p.X;
                        cy = p.Y;
                    }

                    break;
                case 'S':
                    NextNum();
                    NextNum();
                    {
                        double x = NextNum();
                        double y = NextNum();
                        var p = rel ? new VecPoint(cx + x, cy + y) : new VecPoint(x, y);
                        points.Add(p);
                        cx = p.X;
                        cy = p.Y;
                    }

                    break;
                case 'Q':
                    NextNum();
                    NextNum();
                    {
                        double x = NextNum();
                        double y = NextNum();
                        var p = rel ? new VecPoint(cx + x, cy + y) : new VecPoint(x, y);
                        points.Add(p);
                        cx = p.X;
                        cy = p.Y;
                    }

                    break;
                case 'T':
                    {
                        double x = NextNum();
                        double y = NextNum();
                        var p = rel ? new VecPoint(cx + x, cy + y) : new VecPoint(x, y);
                        points.Add(p);
                        cx = p.X;
                        cy = p.Y;
                        break;
                    }

                case 'A':
                    NextNum();
                    NextNum();
                    NextNum();
                    NextNum();
                    NextNum();
                    {
                        double x = NextNum();
                        double y = NextNum();
                        var p = rel ? new VecPoint(cx + x, cy + y) : new VecPoint(x, y);
                        points.Add(p);
                        cx = p.X;
                        cy = p.Y;
                    }

                    break;
                default:
                    i++;
                    break;
            }
        }

        return points;
    }

    private static List<VecPoint> ParsePointList(string points)
    {
        var numbers = System.Text.RegularExpressions.Regex
            .Matches(points, @"-?\d*\.?\d+(?:e[-+]?\d+)?", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            .Select(m => double.Parse(m.Value, NumberStyles.Float, Inv))
            .ToList();
        var result = new List<VecPoint>();
        for (int i = 0; i + 1 < numbers.Count; i += 2)
        {
            result.Add(new VecPoint(numbers[i], numbers[i + 1]));
        }

        return result;
    }

    // ---------------------------------------------------------------- attr helpers

    private static string? Attr(XElement e, string name) =>
        e.Attributes().FirstOrDefault(a => a.Name.LocalName == name)?.Value;

    private static double Num(XElement e, string name, double fallback = 0) =>
        double.TryParse(Attr(e, name) ?? "", NumberStyles.Float, Inv, out double v) ? v : fallback;

    private static int ParseInt(XElement e, string name, int fallback) =>
        int.TryParse(Attr(e, name) ?? "", NumberStyles.Integer, Inv, out int v) ? v : fallback;
}
