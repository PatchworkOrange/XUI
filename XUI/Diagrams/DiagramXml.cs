using System.Globalization;
using System.Xml.Linq;

namespace XUI.Diagrams;

/// <summary>
/// Saves and loads a diagram as XML (what DiagramData holds).
/// </summary>
public static class DiagramXml
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static string F(float v) => v.ToString("0.##", Inv);
    private static string C(Color c) => c.IsEmpty ? "" : $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";
    private static Color PC(string? s) => string.IsNullOrEmpty(s)
        ? Color.Empty
        : Color.FromArgb(int.Parse(s.TrimStart('#'), NumberStyles.HexNumber));

    public static string Save(IEnumerable<DiagramShape> shapes, IEnumerable<DiagramConnector> connectors)
    {
        var root = new XElement("Diagram");
        foreach (var s in shapes)
        {
            root.Add(new XElement("Shape", new XAttribute("id", s.Id), new XAttribute("kind", s.Kind),
                new XAttribute("x", F(s.X)), new XAttribute("y", F(s.Y)), new XAttribute("w", F(s.Width)), new XAttribute("h", F(s.Height)),
                s.Text.Length > 0 ? new XAttribute("text", s.Text) : null, s.Glyph.Length > 0 ? new XAttribute("glyph", s.Glyph) : null,
                s.ColorSlot >= 0 ? new XAttribute("slot", s.ColorSlot) : null, !s.FillColor.IsEmpty
                    ? new XAttribute("fill", C(s.FillColor))
                    : null,
                !s.StrokeColor.IsEmpty
                    ? new XAttribute("stroke", C(s.StrokeColor))
                    : null, !s.TextColor.IsEmpty ? new XAttribute("textColor", C(s.TextColor)) : null,
                s.FontSize > 0 ? new XAttribute("fontSize", F(s.FontSize)) : null, s.Bold ? new XAttribute("bold", 1) : null));
        }

        foreach (var c in connectors)
        {
            root.Add(new XElement("Connector", new XAttribute("id", c.Id),
                c.From != null
                    ? new XAttribute("from", c.From.Id)
                    : new XAttribute("fx", F(c.FromPoint.X)), c.From == null ? new XAttribute("fy", F(c.FromPoint.Y)) : null,
                c.To != null
                    ? new XAttribute("to", c.To.Id)
                    : new XAttribute("tx", F(c.ToPoint.X)), c.To == null ? new XAttribute("ty", F(c.ToPoint.Y)) : null,
                c.FromPort != DiagramPort.Auto
                    ? new XAttribute("fromPort", c.FromPort)
                    : null, c.ToPort != DiagramPort.Auto ? new XAttribute("toPort", c.ToPort) : null,
                new XAttribute("routing", c.Routing), c.StartArrow != ArrowStyle.None
                    ? new XAttribute("start", c.StartArrow)
                    : null, new XAttribute("end", c.EndArrow),
                c.Text.Length > 0 ? new XAttribute("text", c.Text) : null, !c.StrokeColor.IsEmpty
                    ? new XAttribute("stroke", C(c.StrokeColor))
                    : null,
                c.Dashed ? new XAttribute("dashed", 1) : null, Math.Abs(c.LineWidth - 1.5f) > 0.01f
                    ? new XAttribute("width", F(c.LineWidth))
                    : null));
        }

        return root.ToString(SaveOptions.DisableFormatting);
    }

    public static (List<DiagramShape> Shapes, List<DiagramConnector> Connectors) Load(string xml)
    {
        var root = XElement.Parse(xml);
        var shapes = new List<DiagramShape>();
        var byId = new Dictionary<string, DiagramShape>();
        float N(XElement e, string a, float d = 0) => float.TryParse((string?)e.Attribute(a), NumberStyles.Float, Inv, out var v) ? v : d;
        T E<T>(XElement e, string a, T d) where T : struct, Enum => Enum.TryParse<T>((string?)e.Attribute(a), out var v) ? v : d;
        foreach (var e in root.Elements("Shape"))
        {
            var s = new DiagramShape(
                E(e, "kind", DiagramShapeKind.Rectangle),
                (string?)e.Attribute("text") ?? "",
                N(e, "x"),
                N(e, "y"),
                N(e, "w", 120),
                N(e, "h", 60))
            {
                Id = (string?)e.Attribute("id") ?? "",
                Glyph = (string?)e.Attribute("glyph") ?? "",
                ColorSlot = e.Attribute("slot") != null ? (int)N(e, "slot") : -1,
                FillColor = PC((string?)e.Attribute("fill")),
                StrokeColor = PC((string?)e.Attribute("stroke")),
                TextColor = PC((string?)e.Attribute("textColor")),
                FontSize = N(e, "fontSize"),
                Bold = (string?)e.Attribute("bold") == "1",
            };
            shapes.Add(s);
            if (s.Id.Length > 0)
            {
                byId[s.Id] = s;
            }
        }

        var conns = new List<DiagramConnector>();
        foreach (var e in root.Elements("Connector"))
        {
            var c = new DiagramConnector
            {
                Id = (string?)e.Attribute("id") ?? "",
                From = byId.GetValueOrDefault((string?)e.Attribute("from") ?? "\0"),
                To = byId.GetValueOrDefault((string?)e.Attribute("to") ?? "\0"),
                FromPoint = new PointF(N(e, "fx"), N(e, "fy")),
                ToPoint = new PointF(N(e, "tx"), N(e, "ty")),
                FromPort = E(e, "fromPort", DiagramPort.Auto),
                ToPort = E(e, "toPort", DiagramPort.Auto),
                Routing = E(e, "routing", ConnectorRouting.Orthogonal),
                StartArrow = E(e, "start", ArrowStyle.None),
                EndArrow = E(e, "end", ArrowStyle.Filled),
                Text = (string?)e.Attribute("text") ?? "",
                StrokeColor = PC((string?)e.Attribute("stroke")),
                Dashed = (string?)e.Attribute("dashed") == "1",
                LineWidth = N(e, "width", 1.5f),
            };
            conns.Add(c);
        }

        return (shapes, conns);
    }
}
