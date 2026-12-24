using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;
using XUI.Drawing;

namespace XUI.Charts;

/// <summary>
/// The drawing surface charts paint on: either a GDI+ <see cref="Graphics"/> (the screen, bitmaps, printing) or an SVG
/// document being written. Chart code paints once and gets both, so SVG exports match the screen exactly.
/// </summary>
internal sealed class ChartCanvas
{
    private readonly Graphics? _g;
    private readonly StringBuilder? _svg;
    private readonly StringBuilder? _defs;
    private readonly float _dpi;
    private Matrix _matrix = new();
    private string? _clip;
    private readonly Stack<(Matrix Matrix, string? Clip)> _states = new();
    private int _clipId;

    public ChartCanvas(Graphics g, float dpi)
    {
        _g = g;
        _dpi = dpi;
    }

    private ChartCanvas(int width, int height, float dpi)
    {
        _dpi = dpi;
        _svg = new StringBuilder();
        _defs = new StringBuilder();
        Width = width;
        Height = height;
    }

    /// <summary>
    /// A canvas that writes SVG; call <see cref="ToSvg"/> when painting is done.
    /// </summary>
    public static ChartCanvas Svg(int width, int height, float dpi) => new(width, height, dpi);

    public bool IsSvg => _svg != null;
    public Graphics? Graphics => _g;

    public int Width { get; }

    public int Height { get; }

    /// <summary>
    /// Corner shape used by the Shape fills on this canvas (screen painting; SVG output stays rounded).
    /// </summary>
    public CornerShape CornerShape { get; set; } = XUI.Theming.ThemeManager.DefaultShape;

    public string ToSvg()
    {
        var sb = new StringBuilder();
        sb.Append(
            CultureInfo.InvariantCulture,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{Width}\" height=\"{Height}\" viewBox=\"0 0 {Width} {Height}\">\n");
        if (_defs!.Length > 0)
        {
            sb.Append("<defs>\n").Append(_defs).Append("</defs>\n");
        }

        sb.Append(_svg).Append("</svg>\n");
        return sb.ToString();
    }

    #region State

    public SmoothingMode SmoothingMode
    {
        get => _g?.SmoothingMode ?? SmoothingMode.AntiAlias;
        set
        {
            if (_g != null)
            {
                _g.SmoothingMode = value;
            }
        }
    }

    public object Save()
    {
        if (_g != null)
        {
            return _g.Save();
        }

        _states.Push((_matrix.Clone(), _clip));
        return _states.Count;
    }

    public void Restore(object state)
    {
        if (_g != null)
        {
            _g.Restore((GraphicsState)state);
            return;
        }

        while (_states.Count >= (int)state && _states.Count > 0)
        {
            var (m, c) = _states.Pop();
            _matrix.Dispose();
            _matrix = m;
            _clip = c;
        }
    }

    public void SetClip(Rectangle r)
    {
        if (_g != null)
        {
            _g.SetClip(r);
            return;
        }

        var pts = new[] { new PointF(r.Left, r.Top), new PointF(r.Right, r.Bottom) };
        _matrix.TransformPoints(pts);
        var id = "c" + ++_clipId;
        _defs!.Append(
            CultureInfo.InvariantCulture,
            $"<clipPath id=\"{id}\"><rect x=\"{N(Math.Min(pts[0].X, pts[1].X))}\" y=\"{N(Math.Min(pts[0].Y, pts[1].Y))}\" width=\"{N(Math.Abs(pts[1].X - pts[0].X))}\" height=\"{N(Math.Abs(pts[1].Y - pts[0].Y))}\"/></clipPath>\n");
        _clip = id;
    }

    public void TranslateTransform(float dx, float dy)
    {
        if (_g != null)
        {
            _g.TranslateTransform(dx, dy);
        }
        else
        {
            _matrix.Translate(dx, dy);
        }
    }

    public void RotateTransform(float angle)
    {
        if (_g != null)
        {
            _g.RotateTransform(angle);
        }
        else
        {
            _matrix.Rotate(angle);
        }
    }

    #endregion

    #region Shapes

    public void FillRectangle(Brush b, RectangleF r) => FillRectangle(b, r.X, r.Y, r.Width, r.Height);

    public void FillRectangle(Brush b, Rectangle r) => FillRectangle(b, r.X, r.Y, r.Width, r.Height);

    public void FillRectangle(Brush b, float x, float y, float w, float h)
    {
        if (_g != null)
        {
            _g.FillRectangle(b, x, y, w, h);
            return;
        }

        Emit($"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(w)}\" height=\"{N(h)}\"{Fill(b)}/>");
    }

    public void DrawRectangle(Pen p, float x, float y, float w, float h)
    {
        if (_g != null)
        {
            _g.DrawRectangle(p, x, y, w, h);
            return;
        }

        Emit($"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(w)}\" height=\"{N(h)}\" fill=\"none\"{Stroke(p)}/>");
    }

    public void DrawRectangle(Pen p, Rectangle r) => DrawRectangle(p, r.X, r.Y, r.Width, r.Height);

    public void DrawLine(Pen p, PointF a, PointF b) => DrawLine(p, a.X, a.Y, b.X, b.Y);

    public void DrawLine(Pen p, float x1, float y1, float x2, float y2)
    {
        if (_g != null)
        {
            _g.DrawLine(p, x1, y1, x2, y2);
            return;
        }

        Emit($"<line x1=\"{N(x1)}\" y1=\"{N(y1)}\" x2=\"{N(x2)}\" y2=\"{N(y2)}\"{Stroke(p)}/>");
    }

    public void DrawLines(Pen p, PointF[] pts)
    {
        if (_g != null)
        {
            _g.DrawLines(p, pts);
            return;
        }

        if (pts.Length < 2)
        {
            return;
        }

        Emit($"<polyline points=\"{string.Join(" ", pts.Select(q => N(q.X) + "," + N(q.Y)))}\" fill=\"none\"{Stroke(p)}/>");
    }

    public void DrawCurve(Pen p, PointF[] pts, float tension)
    {
        if (_g != null)
        {
            _g.DrawCurve(p, pts, tension);
            return;
        }

        using var path = new GraphicsPath();
        path.AddCurve(pts, tension);
        DrawPath(p, path);
    }

    public void FillPath(Brush b, GraphicsPath path)
    {
        if (_g != null)
        {
            _g.FillPath(b, path);
            return;
        }

        Emit($"<path d=\"{PathData(path)}\"{Fill(b)}{(path.FillMode == FillMode.Alternate ? " fill-rule=\"evenodd\"" : "")}/>");
    }

    public void DrawPath(Pen p, GraphicsPath path)
    {
        if (_g != null)
        {
            _g.DrawPath(p, path);
            return;
        }

        Emit($"<path d=\"{PathData(path)}\" fill=\"none\"{Stroke(p)}/>");
    }

    public void FillEllipse(Brush b, RectangleF r) => FillEllipse(b, r.X, r.Y, r.Width, r.Height);

    public void FillEllipse(Brush b, float x, float y, float w, float h)
    {
        if (_g != null)
        {
            _g.FillEllipse(b, x, y, w, h);
            return;
        }

        Emit($"<ellipse cx=\"{N(x + w / 2)}\" cy=\"{N(y + h / 2)}\" rx=\"{N(w / 2)}\" ry=\"{N(h / 2)}\"{Fill(b)}/>");
    }

    public void DrawEllipse(Pen p, RectangleF r) => DrawEllipse(p, r.X, r.Y, r.Width, r.Height);

    public void DrawEllipse(Pen p, float x, float y, float w, float h)
    {
        if (_g != null)
        {
            _g.DrawEllipse(p, x, y, w, h);
            return;
        }

        Emit($"<ellipse cx=\"{N(x + w / 2)}\" cy=\"{N(y + h / 2)}\" rx=\"{N(w / 2)}\" ry=\"{N(h / 2)}\" fill=\"none\"{Stroke(p)}/>");
    }

    public void FillRound(Color c, RectangleF r, float radius)
    {
        if (_g != null)
        {
            Painter.FillShape(_g, c, r, radius, CornerShape);
            return;
        }

        Emit($"<rect x=\"{N(r.X)}\" y=\"{N(r.Y)}\" width=\"{N(r.Width)}\" height=\"{N(r.Height)}\" rx=\"{N(radius)}\"{Fill(c)}/>");
    }

    public void DrawRound(Color c, float width, RectangleF r, float radius)
    {
        if (_g != null)
        {
            Painter.DrawShape(_g, c, width, r, radius, CornerShape);
            return;
        }

        Emit($"<rect x=\"{N(r.X)}\" y=\"{N(r.Y)}\" width=\"{N(r.Width)}\" height=\"{N(r.Height)}\" rx=\"{N(radius)}\" fill=\"none\" stroke=\"{Hex(c)}\"{Opacity("stroke", c)} stroke-width=\"{N(width)}\"/>");
    }

    #endregion

    #region Text

    public Size MeasureText(string text, Font font) => _g != null
        ? TextRenderer.MeasureText(_g, text, font)
        : TextRenderer.MeasureText(text, font);

    public Size MeasureText(string text, Font font, Size proposed, TextFormatFlags flags) =>
        _g != null ? TextRenderer.MeasureText(_g, text, font, proposed, flags) : TextRenderer.MeasureText(text, font, proposed, flags);

    public void DrawText(string text, Font font, Point at, Color color) => DrawText(text, font, at, color, TextFormatFlags.Default);

    public void DrawText(string text, Font font, Point at, Color color, TextFormatFlags flags)
    {
        if (_g != null)
        {
            TextRenderer.DrawText(_g, text, font, at, color, flags);
            return;
        }

        var size = MeasureText(text, font, Size.Empty, flags);
        DrawText(
            text,
            font,
            new Rectangle(at, size),
            color,
            flags & ~(TextFormatFlags.HorizontalCenter | TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.Bottom));
    }

    public void DrawText(string text, Font font, Rectangle r, Color color, TextFormatFlags flags)
    {
        if (_g != null)
        {
            TextRenderer.DrawText(_g, text, font, r, color, flags);
            return;
        }

        if (string.IsNullOrEmpty(text) || color.A == 0)
        {
            return;
        }

        float px = font.SizeInPoints * _dpi / 72f;
        float pad = flags.HasFlag(TextFormatFlags.NoPadding) ? 0 : px / 6f;
        if (flags.HasFlag(TextFormatFlags.EndEllipsis) && r.Width > 0 && MeasureText(text, font, Size.Empty, flags).Width > r.Width)
        {
            var s = text;
            while (s.Length > 1 && MeasureText(s + "…", font, Size.Empty, flags).Width > r.Width)
            {
                s = s[..^1];
            }

            text = s.TrimEnd() + "…";
        }

        int lineH = MeasureText("Ag", font, Size.Empty, flags).Height;
        string anchor;
        float x;
        if (flags.HasFlag(TextFormatFlags.HorizontalCenter))
        {
            anchor = "middle";
            x = r.Left + r.Width / 2f;
        }
        else if (flags.HasFlag(TextFormatFlags.Right))
        {
            anchor = "end";
            x = r.Right - pad;
        }
        else
        {
            anchor = "start";
            x = r.Left + pad;
        }

        float y = flags.HasFlag(TextFormatFlags.VerticalCenter)
            ? r.Top + r.Height / 2f
            : flags.HasFlag(TextFormatFlags.Bottom) ? r.Bottom - lineH / 2f : r.Top + lineH / 2f;
        EmitText(text, font, x, y, anchor, color);
    }

    /// <summary>
    /// GDI+ text (used for rotated axis titles).
    /// </summary>
    public void DrawString(string text, Font font, Brush b, float x, float y, StringFormat sf)
    {
        if (_g != null)
        {
            _g.DrawString(text, font, b, x, y, sf);
            return;
        }

        var c = (b as SolidBrush)?.Color ?? Color.Gray;
        string anchor = sf.Alignment switch
        {
            StringAlignment.Center => "middle",
            StringAlignment.Far => "end",
            _ => "start"
        };
        float lineH = font.GetHeight(_dpi);
        float yy = sf.LineAlignment switch
        {
            StringAlignment.Center => y,
            StringAlignment.Far => y - lineH / 2,
            _ => y + lineH / 2
        };
        EmitText(text, font, x, yy, anchor, c);
    }

    private void EmitText(string text, Font font, float x, float y, string anchor, Color c)
    {
        float px = font.SizeInPoints * _dpi / 72f;
        string weight = font.Bold ? " font-weight=\"bold\"" : "";
        string style = font.Italic ? " font-style=\"italic\"" : "";
        Emit($"<text x=\"{N(x)}\" y=\"{N(y)}\" font-family=\"{Esc(font.FontFamily.Name)}, Segoe UI, sans-serif\" font-size=\"{N(px)}\"{weight}{style} text-anchor=\"{anchor}\" dominant-baseline=\"central\"{Fill(c)}>{Esc(text)}</text>");
    }

    #endregion

    #region SVG helpers

    private void Emit(string element)
    {
        var sb = _svg!;
        if (_clip != null)
        {
            sb.Append("<g clip-path=\"url(#").Append(_clip).Append(")\">");
        }

        if (!_matrix.IsIdentity)
        {
            var e = _matrix.Elements;
            int i = element.IndexOf(' ');
            element = element[..i] + $" transform=\"matrix({N(e[0])} {N(e[1])} {N(e[2])} {N(e[3])} {N(e[4])} {N(e[5])})\"" + element[i..];
        }

        sb.Append(element);
        if (_clip != null)
        {
            sb.Append("</g>");
        }

        sb.Append('\n');
    }

    private static string Fill(Brush b) => b switch
    {
        SolidBrush s => Fill(s.Color),
        LinearGradientBrush l => Fill(l.LinearColors[0]),
        _ => " fill=\"#808080\"",
    };

    private static string Fill(Color c) => $" fill=\"{Hex(c)}\"{Opacity("fill", c)}";

    private static string Stroke(Pen p)
    {
        var c = p.Color;
        var sb = new StringBuilder($" stroke=\"{Hex(c)}\"{Opacity("stroke", c)} stroke-width=\"{N(p.Width)}\"");
        if (p.StartCap == LineCap.Round || p.EndCap == LineCap.Round)
        {
            sb.Append(" stroke-linecap=\"round\"");
        }

        if (p.LineJoin == LineJoin.Round)
        {
            sb.Append(" stroke-linejoin=\"round\"");
        }

        if (p.DashStyle != DashStyle.Solid)
        {
            float w = Math.Max(1, p.Width);
            float[] pattern = p.DashStyle switch
            {
                DashStyle.Dash => [3, 1],
                DashStyle.Dot => [1, 1],
                DashStyle.DashDot => [3, 1, 1, 1],
                DashStyle.DashDotDot => [3, 1, 1, 1, 1, 1],
                _ => p.DashPattern,
            };
            sb.Append(" stroke-dasharray=\"").Append(string.Join(" ", pattern.Select(v => N(v * w)))).Append('"');
        }

        return sb.ToString();
    }

    private static string Opacity(string what, Color c) => c.A < 255 ? $" {what}-opacity=\"{N(c.A / 255f)}\"" : "";
    private static string Hex(Color c) => $"#{c.R:x2}{c.G:x2}{c.B:x2}";
    private static string N(float v) => Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture);
    private static string N(double v) => Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture);

    private static string Esc(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>
    /// GDI+ path → SVG path data (lines, cubic Béziers, closed figures).
    /// </summary>
    internal static string PathData(GraphicsPath path)
    {
        if (path.PointCount == 0)
        {
            return "";
        }

        var pts = path.PathPoints;
        var types = path.PathTypes;
        var sb = new StringBuilder();
        for (int i = 0; i < pts.Length; i++)
        {
            int t = types[i] & 7;
            if (t == 0)
            {
                sb.Append('M').Append(N(pts[i].X)).Append(' ').Append(N(pts[i].Y)).Append(' ');
            }
            else if (t == 1)
            {
                sb.Append('L').Append(N(pts[i].X)).Append(' ').Append(N(pts[i].Y)).Append(' ');
            }
            else if (t == 3 && i + 2 < pts.Length)
            {
                sb.Append('C');
                for (int k = 0; k < 3; k++)
                {
                    sb.Append(N(pts[i + k].X)).Append(' ').Append(N(pts[i + k].Y)).Append(' ');
                }

                i += 2;
            }

            if ((types[i] & 0x80) != 0)
            {
                sb.Append("Z ");
            }
        }

        return sb.ToString().TrimEnd();
    }

    #endregion
}
