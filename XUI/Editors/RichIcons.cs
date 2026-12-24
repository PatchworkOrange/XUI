using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using XUI.Navigation;

namespace XUI.Editors;

/// <summary>
/// Formatting toolbar icons, drawn as vectors so they stay crisp at any DPI and follow the theme.
/// </summary>
internal static class RichIcons
{
    public static Bitmap Draw(string key, int px, Color fore, Color accent)
    {
        var bmp = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        float u = px / 16f;
        using var pen = new Pen(fore, Math.Max(1f, 1.3f * u))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        using var brush = new SolidBrush(fore);
        void Lines(params (float x1, float x2)[] rows)
        {
            float y = 3 * u;
            foreach (var (a, b) in rows)
            {
                g.DrawLine(pen, a * u, y, b * u, y);
                y += 3.3f * u;
            }
        }

        void Letter(string s, FontStyle style, float sizePx = 13)
        {
            using var f = new Font("Segoe UI", sizePx * u, style, GraphicsUnit.Pixel);
            using var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(s, f, brush, new RectangleF(0, -0.5f * u, px, px), sf);
        }

        switch (key)
        {
            case "bold":
                Letter("B", FontStyle.Bold);
                break;
            case "italic":
                Letter("I", FontStyle.Italic | FontStyle.Bold);
                break;
            case "underline":
                Letter("U", FontStyle.Underline);
                break;
            case "strike":
                Letter("S", FontStyle.Strikeout);
                break;
            case "left":
                Lines((2, 14), (2, 10), (2, 14), (2, 9));
                break;
            case "center":
                Lines((2, 14), (4, 12), (2, 14), (5, 11));
                break;
            case "right":
                Lines((2, 14), (6, 14), (2, 14), (7, 14));
                break;
            case "justify":
                Lines((2, 14), (2, 14), (2, 14), (2, 14));
                break;
            case "bullets":
                for (int i = 0; i < 3; i++)
                {
                    float y = (3.5f + i * 4.5f) * u;
                    g.FillEllipse(brush, 1.5f * u, y - 1.2f * u, 2.4f * u, 2.4f * u);
                    g.DrawLine(pen, 6 * u, y, 14.5f * u, y);
                }

                break;
            case "numbers":
                using (var f = new Font("Segoe UI", 5.6f * u, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float y = (3.5f + i * 4.5f) * u;
                        g.DrawString((i + 1).ToString(), f, brush, 0.4f * u, y - 3.6f * u);
                        g.DrawLine(pen, 6 * u, y, 14.5f * u, y);
                    }
                }

                break;
            case "indent" or "outdent":
                Lines((2, 14), (8, 14), (8, 14), (2, 14));
                bool inward = key == "indent";
                float cy = 8 * u;
                using (var ap = new Pen(accent, Math.Max(1f, 1.4f * u))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                })
                {
                    g.DrawLines(ap, inward
                        ? new[] { new PointF(2 * u, cy - 2.5f * u), new PointF(5 * u, cy), new PointF(2 * u, cy + 2.5f * u) }
                        : new[] { new PointF(5 * u, cy - 2.5f * u), new PointF(2 * u, cy), new PointF(5 * u, cy + 2.5f * u) });
                }

                break;
            case "color":
                using (var f = new Font("Segoe UI", 11 * u, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                    {
                        g.DrawString("A", f, brush, new RectangleF(0, -1.5f * u, px, px), sf);
                    }
                }

                using (var cb = new SolidBrush(accent))
                {
                    g.FillRectangle(cb, 1.5f * u, 12.5f * u, 13 * u, 3 * u);
                }

                break;
            case "highlight":
                GlyphPainter.Draw(g, "E7E6", new Rectangle(0, -(int)(2 * u), px, px), fore, 12 * u);
                using (var cb = new SolidBrush(accent))
                {
                    g.FillRectangle(cb, 1.5f * u, 12.5f * u, 13 * u, 3 * u);
                }

                break;
            case "grow" or "shrink":
                using (var f = new Font("Segoe UI", 11 * u, FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    g.DrawString("A", f, brush, -0.5f * u, 0.5f * u);
                }

                using (var ap = new Pen(accent, Math.Max(1f, 1.3f * u))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                })
                {
                    g.DrawLines(ap, key == "grow"
                        ? new[] { new PointF(10 * u, 6 * u), new PointF(12.5f * u, 3.5f * u), new PointF(15 * u, 6 * u) }
                        : new[] { new PointF(10 * u, 3.5f * u), new PointF(12.5f * u, 6 * u), new PointF(15 * u, 3.5f * u) });
                }

                break;
            case "image":
                GlyphPainter.Draw(g, "E8B9", new Rectangle(0, 0, px, px), fore, 14 * u);
                break;
            case "find":
                GlyphPainter.Draw(g, "E721", new Rectangle(0, 0, px, px), fore, 13 * u);
                break;
            case "spelling":
                using (var f = new Font("Segoe UI", 7.5f * u, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    g.DrawString("abc", f, brush, -0.5f * u, 0.5f * u);
                }

                using (var ap = new Pen(accent, Math.Max(1f, 1.4f * u))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                })
                {
                    g.DrawLines(ap, new[] { new PointF(5 * u, 11.5f * u), new PointF(8 * u, 14.5f * u), new PointF(14.5f * u, 8 * u) });
                }

                break;
            case "table":
                using (var tp = new Pen(fore, Math.Max(1f, 1.1f * u)))
                {
                    g.DrawRectangle(tp, 1.5f * u, 2.5f * u, 13 * u, 11 * u);
                    g.DrawLine(tp, 1.5f * u, 6.2f * u, 14.5f * u, 6.2f * u);
                    g.DrawLine(tp, 1.5f * u, 9.9f * u, 14.5f * u, 9.9f * u);
                    g.DrawLine(tp, 6 * u, 2.5f * u, 6 * u, 13.5f * u);
                    g.DrawLine(tp, 10.3f * u, 2.5f * u, 10.3f * u, 13.5f * u);
                }

                using (var hb = new SolidBrush(Color.FromArgb(90, accent)))
                {
                    g.FillRectangle(hb, 1.5f * u, 2.5f * u, 13 * u, 3.7f * u);
                }

                break;
            case "undo":
                GlyphPainter.Draw(g, "E7A7", new Rectangle(0, 0, px, px), fore, 13 * u);
                break;
            case "redo":
                GlyphPainter.Draw(g, "E7A6", new Rectangle(0, 0, px, px), fore, 13 * u);
                break;
            case "clear":
                Letter("A", FontStyle.Regular, 12);
                using (var xp = new Pen(accent, Math.Max(1f, 1.4f * u))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                })
                {
                    g.DrawLine(xp, 10 * u, 10 * u, 15 * u, 15 * u);
                    g.DrawLine(xp, 15 * u, 10 * u, 10 * u, 15 * u);
                }

                break;
        }

        return bmp;
    }
}
