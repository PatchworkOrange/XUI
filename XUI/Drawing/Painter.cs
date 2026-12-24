using System.Drawing.Drawing2D;

namespace XUI.Drawing;

public static class Painter
{
    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0.5f || r.Width <= 1 || r.Height <= 1)
        {
            path.AddRectangle(r);
            return path;
        }

        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void HighQuality(this Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    }

    public static void FillRound(Graphics g, Color color, RectangleF r, float radius)
    {
        if (color.A == 0 || r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        using var b = new SolidBrush(color);
        if (radius <= 0.5f)
        {
            g.FillRectangle(b, r);
            return;
        }

        using var p = RoundRect(r, radius);
        g.FillPath(b, p);
    }

    public static void FillRound(Graphics g, Color c1, Color c2, float angle, RectangleF r, float radius)
    {
        if (c2.IsEmpty || c1 == c2)
        {
            FillRound(g, c1, r, radius);
            return;
        }

        if (r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        using var b = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), c1, c2, angle);
        using var p = RoundRect(r, radius);
        g.FillPath(b, p);
    }

    public static void FillShape(Graphics g, Color c1, Color c2, float angle, RectangleF r, float radius, CornerShape shape)
    {
        if (c2.IsEmpty || c1 == c2)
        {
            FillShape(g, c1, r, radius, shape);
            return;
        }

        if (r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        using var b = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), c1, c2, angle);
        if (shape == CornerShape.Rectangle || radius <= 0)
        {
            g.FillRectangle(b, r);
            return;
        }

        using var p = ShapePath.Create(r, radius, shape);
        g.FillPath(b, p);
    }

    /// <summary>Use for a hairline border at any DPI.</summary>
    public const float BorderPixel = 1f;

    /// <summary>Draws an inset rounded border in device pixels.</summary>
    public static void DrawRound(Graphics g, Color color, float width, RectangleF r, float radius)
    {
        DrawShape(g, color, width, r, radius, CornerShape.Rounded);
    }

    public static void FillShape(Graphics g, Color color, RectangleF r, float radius, CornerShape shape)
    {
        if (color.A == 0 || r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        using var b = new SolidBrush(color);
        if (shape == CornerShape.Rectangle || radius <= 0.5f)
        {
            g.FillRectangle(b, r);
            return;
        }

        using var p = ShapePath.Create(r, radius, shape);
        g.FillPath(b, p);
    }

    /// <summary>
    /// Draws the requested thickness inside the bounds. Square edges need no path or antialiasing.
    /// </summary>
    public static void DrawShape(Graphics g, Color color, float width, RectangleF r, float radius, CornerShape shape)
    {
        if (color.A == 0 || !float.IsFinite(width) || width <= 0 || r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        width = Math.Max(BorderPixel, MathF.Round(width));
        if (width * 2 >= Math.Min(r.Width, r.Height))
        {
            FillShape(g, color, r, radius, shape);
            return;
        }

        float inset = width / 2f;
        var inner = RectangleF.Inflate(r, -inset, -inset);
        using var pen = new Pen(color, width);
        var offset = g.PixelOffsetMode;
        var smoothing = g.SmoothingMode;

        try
        {
            g.PixelOffsetMode = PixelOffsetMode.Half;
            if (shape == CornerShape.Rectangle || radius <= inset)
            {
                g.SmoothingMode = SmoothingMode.None;
                g.DrawRectangle(pen, inner.X, inner.Y, inner.Width, inner.Height);
                return;
            }

            using var path = ShapePath.Create(inner, radius - inset, shape);
            g.DrawPath(pen, path);
        }
        finally
        {
            g.SmoothingMode = smoothing;
            g.PixelOffsetMode = offset;
        }
    }

    public static TextFormatFlags ToFlags(ContentAlignment a, bool wordWrap = false, bool ellipsis = true)
    {
        TextFormatFlags f = a switch
        {
            ContentAlignment.TopLeft => TextFormatFlags.Top | TextFormatFlags.Left,
            ContentAlignment.TopCenter => TextFormatFlags.Top | TextFormatFlags.HorizontalCenter,
            ContentAlignment.TopRight => TextFormatFlags.Top | TextFormatFlags.Right,
            ContentAlignment.MiddleLeft => TextFormatFlags.VerticalCenter | TextFormatFlags.Left,
            ContentAlignment.MiddleCenter => TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter,
            ContentAlignment.MiddleRight => TextFormatFlags.VerticalCenter | TextFormatFlags.Right,
            ContentAlignment.BottomLeft => TextFormatFlags.Bottom | TextFormatFlags.Left,
            ContentAlignment.BottomCenter => TextFormatFlags.Bottom | TextFormatFlags.HorizontalCenter,
            _ => TextFormatFlags.Bottom | TextFormatFlags.Right,
        };
        f |= wordWrap ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine;
        if (ellipsis)
        {
            f |= TextFormatFlags.EndEllipsis;
        }

        return f;
    }

    public static Rectangle Align(Size item, Rectangle bounds, ContentAlignment a)
    {
        int x = a switch
        {
            ContentAlignment.TopLeft or ContentAlignment.MiddleLeft or ContentAlignment.BottomLeft => bounds.Left,
            ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight => bounds.Right - item.Width,
            _ => bounds.Left + (bounds.Width - item.Width) / 2,
        };
        int y = a switch
        {
            ContentAlignment.TopLeft or ContentAlignment.TopCenter or ContentAlignment.TopRight => bounds.Top,
            ContentAlignment.BottomLeft or ContentAlignment.BottomCenter or ContentAlignment.BottomRight => bounds.Bottom - item.Height,
            _ => bounds.Top + (bounds.Height - item.Height) / 2,
        };
        return new Rectangle(new Point(x, y), item);
    }

    /// <summary>
    /// Draws a chevron (down/up/left/right) centered in <paramref name="r"/>.
    /// </summary>
    public static void Chevron(Graphics g, Color color, RectangleF r, float size, ArrowDirection dir, float thickness = 1.3f)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = r.X + r.Width / 2f;
        float cy = r.Y + r.Height / 2f;
        float h = size / 2f;
        float q = size / 4f;
        PointF[] pts = dir switch
        {
            ArrowDirection.Down => [new(cx - h, cy - q), new(cx, cy + q), new(cx + h, cy - q)],
            ArrowDirection.Up => [new(cx - h, cy + q), new(cx, cy - q), new(cx + h, cy + q)],
            ArrowDirection.Left => [new(cx + q, cy - h), new(cx - q, cy), new(cx + q, cy + h)],
            _ => [new(cx - q, cy - h), new(cx + q, cy), new(cx - q, cy + h)],
        };
        using var pen = new Pen(color, thickness)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawLines(pen, pts);
        g.SmoothingMode = old;
    }

    public static void CloseGlyph(Graphics g, Color color, RectangleF r, float size, float thickness)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = r.X + r.Width / 2f;
        float cy = r.Y + r.Height / 2f;
        float h = size / 2f;
        using var pen = new Pen(color, thickness)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawLine(pen, cx - h, cy - h, cx + h, cy + h);
        g.DrawLine(pen, cx + h, cy - h, cx - h, cy + h);
        g.SmoothingMode = old;
    }

    public static void PlusGlyph(Graphics g, Color color, RectangleF r, float size, float thickness)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = r.X + r.Width / 2f;
        float cy = r.Y + r.Height / 2f;
        float h = size / 2f;
        using var pen = new Pen(color, thickness)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawLine(pen, cx - h, cy, cx + h, cy);
        g.DrawLine(pen, cx, cy - h, cx, cy + h);
        g.SmoothingMode = old;
    }

    public static void DrawImage(Graphics g, Image img, Rectangle r, bool enabled)
    {
        if (enabled)
        {
            g.DrawImage(img, r);
            return;
        }

        ControlPaint.DrawImageDisabled(g, img, r.X, r.Y, Color.Transparent);
    }
}
