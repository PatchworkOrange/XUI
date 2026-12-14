using System.Drawing.Drawing2D;
using System.Xml.Linq;

namespace XUI.Diagrams;

/// <summary>
/// Shape outlines and connector routes.
/// </summary>
public static class DiagramGeometry
{
    public static GraphicsPath ShapePath(DiagramShapeKind kind, RectangleF b)
    {
        var p = new GraphicsPath();
        float l = b.Left;
        float t = b.Top;
        float r = b.Right;
        float bt = b.Bottom;
        float w = b.Width;
        float h = b.Height;
        float cx = l + w / 2;
        float cy = t + h / 2;
        void Poly(params PointF[] pts) => p.AddPolygon(pts);
        switch (kind)
        {
            case DiagramShapeKind.RoundedRectangle:
                RoundRect(p, b, Math.Min(12, Math.Min(w, h) / 3));
                break;
            case DiagramShapeKind.Terminator:
                RoundRect(p, b, h / 2);
                break;
            case DiagramShapeKind.Ellipse:
                p.AddEllipse(b);
                break;
            case DiagramShapeKind.Diamond:
                Poly(new(cx, t), new(r, cy), new(cx, bt), new(l, cy));
                break;
            case DiagramShapeKind.Triangle:
                Poly(new(cx, t), new(r, bt), new(l, bt));
                break;
            case DiagramShapeKind.Hexagon:
                {
                    float d = Math.Min(w / 4, h / 2);
                    Poly(new(l + d, t), new(r - d, t), new(r, cy), new(r - d, bt), new(l + d, bt), new(l, cy));
                    break;
                }

            case DiagramShapeKind.Parallelogram:
                {
                    float d = w * 0.2f;
                    Poly(new(l + d, t), new(r, t), new(r - d, bt), new(l, bt));
                    break;
                }

            case DiagramShapeKind.Trapezoid:
                {
                    float d = w * 0.18f;
                    Poly(new(l + d, t), new(r - d, t), new(r, bt), new(l, bt));
                    break;
                }

            case DiagramShapeKind.ManualInput:
                Poly(new(l, t + h * 0.3f), new(r, t), new(r, bt), new(l, bt));
                break;
            case DiagramShapeKind.Note:
                {
                    float f = Math.Min(16, Math.Min(w, h) / 3);
                    Poly(new(l, t), new(r - f, t), new(r, t + f), new(r, bt), new(l, bt));
                    break;
                }

            case DiagramShapeKind.Cylinder:
                {
                    float e = Math.Min(h * 0.18f, 16);
                    p.AddArc(l, t, w, 2 * e, 180, 180);
                    p.AddLine(r, t + e, r, bt - e);
                    p.AddArc(l, bt - 2 * e, w, 2 * e, 0, 180);
                    p.CloseFigure();
                    break;
                }

            case DiagramShapeKind.Document:
                {
                    float wave = h * 0.12f;
                    p.AddLine(l, t, r, t);
                    p.AddLine(r, t, r, bt - wave);
                    p.AddBezier(r, bt - wave, l + w * 0.75f, bt - wave * 3, l + w * 0.25f, bt + wave, l, bt - wave);
                    p.CloseFigure();
                    break;
                }

            case DiagramShapeKind.Star:
                {
                    var pts = new PointF[10];
                    for (int i = 0; i < 10; i++)
                    {
                        double a = -Math.PI / 2 + i * Math.PI / 5;
                        float rr = i % 2 == 0 ? 1f : 0.45f;
                        pts[i] = new PointF(cx + (float)Math.Cos(a) * w / 2 * rr, cy + (float)Math.Sin(a) * h / 2 * rr);
                    }

                    Poly(pts);
                    break;
                }

            default:
                p.AddRectangle(b);
                break;
        }

        return p;
    }

    /// <summary>
    /// Extra lines drawn inside some shapes (the cylinder's top rim, the predefined process's side bars, the note's fold).
    /// </summary>
    public static List<PointF[]> Decorations(DiagramShapeKind kind, RectangleF b)
    {
        var list = new List<PointF[]>();
        switch (kind)
        {
            case DiagramShapeKind.PredefinedProcess:
                {
                    float d = Math.Min(12, b.Width / 8);
                    list.Add([new(b.Left + d, b.Top), new(b.Left + d, b.Bottom)]);
                    list.Add([new(b.Right - d, b.Top), new(b.Right - d, b.Bottom)]);
                    break;
                }

            case DiagramShapeKind.Note:
                {
                    float f = Math.Min(16, Math.Min(b.Width, b.Height) / 3);
                    list.Add([new(b.Right - f, b.Top), new(b.Right - f, b.Top + f), new(b.Right, b.Top + f)]);
                    break;
                }

            case DiagramShapeKind.Cylinder:
                {
                    float e = Math.Min(b.Height * 0.18f, 16);
                    using var arc = new GraphicsPath();
                    arc.AddArc(b.Left, b.Top, b.Width, 2 * e, 0, 180);
                    arc.Flatten(new Matrix(), 0.5f);
                    list.Add(arc.PathPoints);
                    break;
                }
        }

        return list;
    }

    private static void RoundRect(GraphicsPath p, RectangleF b, float r)
    {
        float d = Math.Max(0.1f, Math.Min(2 * r, Math.Min(b.Width, b.Height)));
        p.AddArc(b.Left, b.Top, d, d, 180, 90);
        p.AddArc(b.Right - d, b.Top, d, d, 270, 90);
        p.AddArc(b.Right - d, b.Bottom - d, d, d, 0, 90);
        p.AddArc(b.Left, b.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
    }

    /// <summary>
    /// The route between two ports (points + leaving directions).
    /// </summary>
    public static PointF[] Route(ConnectorRouting routing, PointF s, PointF ds, PointF e, PointF de)
    {
        if (routing == ConnectorRouting.Straight)
        {
            return [s, e];
        }

        if (routing == ConnectorRouting.Curved)
        {
            float k = Math.Max(30, Distance(s, e) * 0.4f);
            return [s, new(s.X + ds.X * k, s.Y + ds.Y * k), new(e.X + de.X * k, e.Y + de.Y * k), e];
        }

        // orthogonal: step out of each port, then join with one or two elbows
        const float m = 20;
        var s1 = new PointF(s.X + ds.X * m, s.Y + ds.Y * m);
        var e1 = new PointF(e.X + de.X * m, e.Y + de.Y * m);
        bool sh = ds.X != 0;
        bool eh = de.X != 0;
        var pts = new List<PointF> { s, s1 };
        if (sh && eh)
        {
            float mx = (s1.X + e1.X) / 2;
            // facing each other with room: a single vertical jog in the middle; otherwise go around via the mid-height
            if (ds.X * (e.X - s.X) > 0 && de.X * (s.X - e.X) > 0)
            {
                pts.Add(new(mx, s1.Y));
                pts.Add(new(mx, e1.Y));
            }
            else
            {
                float my = (s1.Y + e1.Y) / 2;
                pts.Add(new(s1.X, my));
                pts.Add(new(e1.X, my));
            }
        }
        else if (!sh && !eh)
        {
            float my = (s1.Y + e1.Y) / 2;
            if (ds.Y * (e.Y - s.Y) > 0 && de.Y * (s.Y - e.Y) > 0)
            {
                pts.Add(new(s1.X, my));
                pts.Add(new(e1.X, my));
            }
            else
            {
                float mx = (s1.X + e1.X) / 2;
                pts.Add(new(mx, s1.Y));
                pts.Add(new(mx, e1.Y));
            }
        }
        else if (sh)
        {
            pts.Add(new(e1.X, s1.Y));
        }
        else
        {
            pts.Add(new(s1.X, e1.Y));
        }

        pts.Add(e1);
        pts.Add(e);
        return Simplify(pts);
    }

    /// <summary>
    /// Drops repeated and collinear points.
    /// </summary>
    private static PointF[] Simplify(List<PointF> pts)
    {
        var r = new List<PointF>();
        foreach (var p in pts)
        {
            if (r.Count > 0 && Distance(r[^1], p) < 0.01f)
            {
                continue;
            }

            if (r.Count >= 2)
            {
                var a = r[^2];
                var b = r[^1];
                if (Math.Abs((b.X - a.X) * (p.Y - b.Y) - (b.Y - a.Y) * (p.X - b.X)) < 0.01f)
                {
                    r[^1] = p;
                    continue;
                }
            }

            r.Add(p);
        }

        return [.. r];
    }

    public static float Distance(PointF a, PointF b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    /// <summary>
    /// Distance from a point to a polyline (or a Bézier when <paramref name="curved"/>).
    /// </summary>
    public static float DistanceToRoute(PointF p, PointF[] route, bool curved)
    {
        var pts = curved ? FlattenBezier(route) : route;
        float best = float.MaxValue;
        for (int i = 1; i < pts.Length; i++)
        {
            best = Math.Min(best, DistanceToSegment(p, pts[i - 1], pts[i]));
        }

        return best;
    }

    public static PointF[] FlattenBezier(PointF[] b, int steps = 24)
    {
        if (b.Length != 4)
        {
            return b;
        }

        var r = new PointF[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float u = 1 - t;
            r[i] = new PointF(u * u * u * b[0].X + 3 * u * u * t * b[1].X + 3 * u * t * t * b[2].X + t * t * t * b[3].X,
                              u * u * u * b[0].Y + 3 * u * u * t * b[1].Y + 3 * u * t * t * b[2].Y + t * t * t * b[3].Y);
        }

        return r;
    }

    public static float DistanceToSegment(PointF p, PointF a, PointF b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        float len = dx * dx + dy * dy;
        float t = len == 0 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / len, 0, 1);
        return Distance(p, new PointF(a.X + t * dx, a.Y + t * dy));
    }

    /// <summary>
    /// The middle of a route (where its label goes).
    /// </summary>
    public static PointF Midpoint(PointF[] route, bool curved)
    {
        var pts = curved ? FlattenBezier(route) : route;
        float total = 0;
        for (int i = 1; i < pts.Length; i++)
        {
            total += Distance(pts[i - 1], pts[i]);
        }

        float half = total / 2;
        for (int i = 1; i < pts.Length; i++)
        {
            float d = Distance(pts[i - 1], pts[i]);
            if (half <= d && d > 0)
            {
                float t = half / d;
                return new PointF(pts[i - 1].X + (pts[i].X - pts[i - 1].X) * t, pts[i - 1].Y + (pts[i].Y - pts[i - 1].Y) * t);
            }

            half -= d;
        }

        return pts[^1];
    }
}
