using System.Drawing.Drawing2D;
using XUI.Charts;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Diagrams;

/// <summary>
/// Draws shapes and connectors through a <see cref="ChartCanvas"/> (screen, bitmap or SVG) in device coordinates.
/// </summary>
internal sealed class DiagramRenderer(XTheme theme, Font font, float scale, PointF offset)
{
    public XTheme Theme = theme;
    public Font Font = font;
    public float Scale = scale;
    public PointF Offset = offset;
    public Color Canvas = theme.Surface;
    public ISet<DiagramItem>? Selected;
    public DiagramItem? Hot;
    public DiagramItem? Editing;
    private readonly Dictionary<(float, bool), Font> _fonts = [];

    public PointF P(PointF d) => new(d.X * Scale + Offset.X, d.Y * Scale + Offset.Y);
    public RectangleF R(RectangleF d) => new(d.X * Scale + Offset.X, d.Y * Scale + Offset.Y, d.Width * Scale, d.Height * Scale);

    private Font FontFor(float points, bool bold)
    {
        // pixel-sized fonts: diagram units are 1/96 inch, and Scale already includes zoom and DPI, so the text scales exactly like the shapes
        float size = Math.Max(1f, (points > 0 ? points : Font.SizeInPoints) * 96f / 72f * Scale);
        var key = ((float)Math.Round(size * 4) / 4, bold);
        if (!_fonts.TryGetValue(key, out var f))
        {
            _fonts[key] = f = new Font(Font.FontFamily, key.Item1, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }

        return f;
    }

    public void Dispose()
    {
        foreach (var f in _fonts.Values)
        {
            f.Dispose();
        }

        _fonts.Clear();
    }

    public (Color Fill, Color Stroke, Color Text) Colors(DiagramShape s)
    {
        var t = Theme;
        Color fill;
        Color stroke;
        if (s.Kind == DiagramShapeKind.Text)
        {
            return (Color.Empty, Color.Empty, s.TextColor.IsEmpty ? t.Text : s.TextColor);
        }

        if (!s.FillColor.IsEmpty)
        {
            fill = s.FillColor;
            stroke = ColorUtil.Blend(fill, t.IsDark ? Color.White : Color.Black, 0.35f);
        }
        else if (s.ColorSlot >= 0)
        {
            var c = ChartPalette.Series(s.ColorSlot, t.IsDark);
            fill = ColorUtil.Blend(Canvas, c, t.IsDark ? 0.35f : 0.22f);
            stroke = c;
        }
        else
        {
            fill = ColorUtil.Blend(Canvas, t.Text, t.IsDark ? 0.08f : 0.03f);
            stroke = ColorUtil.Blend(Canvas, t.Text, 0.45f);
        }

        if (!s.StrokeColor.IsEmpty)
        {
            stroke = s.StrokeColor;
        }

        var text = !s.TextColor.IsEmpty
            ? s.TextColor
            : fill.GetBrightness() > 0.55f ? Color.FromArgb(0x1F, 0x1F, 0x1F) : t.IsDark ? Color.FromArgb(0xF0, 0xF0, 0xF0) : t.Text;
        return (fill, stroke, text);
    }

    public void Render(ChartCanvas c, IEnumerable<DiagramShape> shapes, IEnumerable<DiagramConnector> connectors)
    {
        foreach (var k in connectors)
        {
            DrawConnector(c, k);
        }

        foreach (var s in shapes)
        {
            DrawShape(c, s);
        }
    }

    public void DrawShape(ChartCanvas c, DiagramShape s)
    {
        var (fill, stroke, text) = Colors(s);
        var b = R(s.Bounds);
        using var path = DiagramGeometry.ShapePath(s.Kind, b);
        bool sel = Selected?.Contains(s) == true;
        if (!fill.IsEmpty)
        {
            using (var fb = new SolidBrush(fill))
            {
                c.FillPath(fb, path);
            }
        }

        if (!stroke.IsEmpty)
        {
            using var pen = new Pen(stroke, Math.Max(1f, 1.4f * Scale));
            c.DrawPath(pen, path);
            foreach (var d in DiagramGeometry.Decorations(s.Kind, b))
            {
                c.DrawLines(pen, d);
            }
        }

        if (s == Hot && !sel)
        {
            using (var hp = new Pen(ColorUtil.WithAlpha(Theme.Accent, 150), Math.Max(1f, 2f * Scale)))
            {
                c.DrawPath(hp, path);
            }
        }

        if (s == Editing)
        {
            return;
        }

        // text area: inset, and smaller for shapes that don't fill their box
        float ix = s.Kind switch
        {
            DiagramShapeKind.Diamond => b.Width * 0.18f,
            DiagramShapeKind.Hexagon or DiagramShapeKind.Parallelogram or DiagramShapeKind.Trapezoid => b.Width * 0.16f,
            DiagramShapeKind.Ellipse or DiagramShapeKind.Star => b.Width * 0.14f,
            DiagramShapeKind.PredefinedProcess => 14 * Scale,
            _ => 6 * Scale
        };
        float iy = s.Kind switch
        {
            DiagramShapeKind.Diamond => b.Height * 0.18f,
            DiagramShapeKind.Triangle => b.Height * 0.35f,
            DiagramShapeKind.Ellipse or DiagramShapeKind.Star => b.Height * 0.14f,
            _ => 4 * Scale
        };
        var tr = RectangleF.FromLTRB(
            b.Left + ix,
            b.Top + iy,
            b.Right - ix,
            b.Bottom - iy - (s.Kind == DiagramShapeKind.Document ? b.Height * 0.1f : 0));
        if (s.Kind == DiagramShapeKind.Triangle)
        {
            tr.Y += b.Height * 0.12f;
        }

        if (s.Glyph.Length > 0)
        {
            float gs = Math.Min(22 * Scale, tr.Height * 0.45f);
            if (gs >= 6)
            {
                var gr = s.Text.Length > 0
                    ? new RectangleF(tr.Left, tr.Top + (tr.Height - gs - FontFor(s.FontSize, s.Bold).Height * 1.1f) / 2, tr.Width, gs)
                    : new RectangleF(tr.Left, tr.Top + (tr.Height - gs) / 2, tr.Width, gs);
                c.DrawText(GlyphPainter.Resolve(s.Glyph), GlyphPainter.GetFontFor(
                    GlyphPainter.Resolve(s.Glyph),
                    gs), Rectangle.Round(gr), s.ColorSlot >= 0
                    ? ChartPalette.Series(s.ColorSlot, Theme.IsDark)
                    : text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                if (s.Text.Length > 0)
                {
                    tr = RectangleF.FromLTRB(tr.Left, gr.Bottom + 2 * Scale, tr.Right, tr.Bottom);
                }
            }
        }

        if (s.Text.Length > 0 && tr.Width > 4 && tr.Height > 4)
        {
            c.DrawText(s.Text, FontFor(s.FontSize, s.Bold), Rectangle.Round(tr), text,
                TextFormatFlags.HorizontalCenter
                    | (s.Glyph.Length > 0 ? TextFormatFlags.Top : TextFormatFlags.VerticalCenter)
                    | TextFormatFlags.WordBreak
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.EndEllipsis);
        }
    }

    public Color ConnectorColor(DiagramConnector k) => !k.StrokeColor.IsEmpty ? k.StrokeColor : ColorUtil.Blend(Canvas, Theme.Text, 0.6f);

    public void DrawConnector(ChartCanvas c, DiagramConnector k)
    {
        var route = k.Route().Select(P).ToArray();
        if (route.Length < 2)
        {
            return;
        }

        bool sel = Selected?.Contains(k) == true;
        bool hot = k == Hot;
        var color = sel ? Theme.Accent : hot ? ColorUtil.Blend(ConnectorColor(k), Theme.Accent, 0.5f) : ConnectorColor(k);
        float w = Math.Max(1f, k.LineWidth * Scale * (sel ? 1.3f : 1));
        using var pen = new Pen(color, w)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        if (k.Dashed)
        {
            pen.DashPattern = [4f, 3f];
        }

        bool curved = k.Routing == ConnectorRouting.Curved && route.Length == 4;
        // shorten the line under filled arrowheads so the tip stays sharp
        float head = Math.Max(8 * Scale, w * 3.2f);
        var line = (PointF[])route.Clone();
        if (k.EndArrow != ArrowStyle.None)
        {
            line[^1] = Toward(line[^1], line[^2], head * 0.8f);
        }

        if (k.StartArrow != ArrowStyle.None)
        {
            line[0] = Toward(line[0], line[1], head * 0.8f);
        }

        if (curved)
        {
            using var gp = new GraphicsPath();
            gp.AddBezier(line[0], line[1], line[2], line[3]);
            c.DrawPath(pen, gp);
        }
        else
        {
            c.DrawLines(pen, line);
        }

        Arrow(c, k.EndArrow, route[^1], route[^2], head, color, w);
        Arrow(c, k.StartArrow, route[0], route[1], head, color, w);
        if (k.Text.Length > 0)
        {
            var mid = DiagramGeometry.Midpoint(route, curved);
            var f = FontFor(0, false);
            var sz = c.MeasureText(k.Text, f);
            var lr = new RectangleF(mid.X - sz.Width / 2f - 4 * Scale, mid.Y - sz.Height / 2f - 1, sz.Width + 8 * Scale, sz.Height + 2);
            c.FillRound(Canvas, lr, 4 * Scale);
            c.DrawText(
                k.Text,
                f,
                Rectangle.Round(lr),
                ColorUtil.Blend(Canvas, Theme.Text, 0.85f),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    private static PointF Toward(PointF from, PointF to, float d)
    {
        float len = DiagramGeometry.Distance(from, to);
        if (len < 0.01f)
        {
            return from;
        }

        float t = Math.Min(1, d / len);
        return new PointF(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
    }

    private void Arrow(ChartCanvas c, ArrowStyle style, PointF tip, PointF prev, float size, Color color, float w)
    {
        if (style == ArrowStyle.None)
        {
            return;
        }

        float dx = tip.X - prev.X;
        float dy = tip.Y - prev.Y;
        float len = (float)Math.Sqrt(dx * dx + dy * dy);
        if (len < 0.01f)
        {
            return;
        }

        dx /= len;
        dy /= len;
        float nx = -dy;
        float ny = dx;
        var back = new PointF(tip.X - dx * size, tip.Y - dy * size);
        using var b = new SolidBrush(color);
        using var p = new Pen(color, w) { LineJoin = LineJoin.Round };
        switch (style)
        {
            case ArrowStyle.Filled:
                {
                    using var gp = new GraphicsPath();
                    gp.AddPolygon([
                        tip,
                        new(back.X + nx * size * 0.45f, back.Y + ny * size * 0.45f),
                        new(back.X - nx * size * 0.45f, back.Y - ny * size * 0.45f)]);
                    c.FillPath(b, gp);
                    break;
                }

            case ArrowStyle.Arrow:
                c.DrawLines(
                    p,
                    [
                        new(back.X + nx * size * 0.45f, back.Y + ny * size * 0.45f),
                        tip,
                        new(back.X - nx * size * 0.45f, back.Y - ny * size * 0.45f)]);
                break;
            case ArrowStyle.Diamond:
                {
                    var mid = new PointF(tip.X - dx * size * 0.6f, tip.Y - dy * size * 0.6f);
                    var end = new PointF(tip.X - dx * size * 1.2f, tip.Y - dy * size * 1.2f);
                    using var gp = new GraphicsPath();
                    gp.AddPolygon([
                        tip,
                        new(mid.X + nx * size * 0.35f, mid.Y + ny * size * 0.35f),
                        end,
                        new(mid.X - nx * size * 0.35f, mid.Y - ny * size * 0.35f)]);
                    using (var fb = new SolidBrush(Canvas))
                    {
                        c.FillPath(fb, gp);
                    }

                    c.DrawPath(p, gp);
                    break;
                }

            case ArrowStyle.Circle:
                {
                    float r = size * 0.32f;
                    var cc = new PointF(tip.X - dx * r, tip.Y - dy * r);
                    c.FillEllipse(b, cc.X - r, cc.Y - r, 2 * r, 2 * r);
                    break;
                }
        }
    }
}
