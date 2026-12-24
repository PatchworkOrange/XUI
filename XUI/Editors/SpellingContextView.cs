using System.ComponentModel;
using System.Text.RegularExpressions;
using XUI.Controls;

namespace XUI.Editors;

/// <summary>
/// The sentence around the misspelled word, with the word highlighted.
/// </summary>
[ToolboxItem(false)]
internal sealed class SpellingContextView : XControl
{
    private string _before = "";
    private string _word = "";
    private string _after = "";

    public SpellingContextView()
    {
        AnimationDuration = 0;
    }

    public void Set(string before, string word, string after)
    {
        _before = before;
        _word = word;
        _after = after;
        Invalidate();
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var b = new SolidBrush(Parent?.BackColor ?? t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        Drawing.Painter.FillShape(g, t.InputBack, r, S(4f), CornerShape);
        Drawing.Painter.DrawShape(g, t.InputBorder, S(1f), r, S(4f), CornerShape);
        // lay the three parts out word by word, wrapping inside the box
        var area = Rectangle.Inflate(r, -S(10), -S(8));
        using var bold = new Font(Font, FontStyle.Bold);
        int x = area.Left;
        int y = area.Top;
        int lineH = Font.Height + S(2);
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        void Run(string text, Font f, Color c, bool mark)
        {
            foreach (var piece in Regex.Split(text, @"(?<=\s)"))
            {
                if (piece.Length == 0)
                {
                    continue;
                }

                int w = TextRenderer.MeasureText(g, piece, f, Size.Empty, flags).Width;
                if (x + w > area.Right && x > area.Left)
                {
                    x = area.Left;
                    y += lineH;
                }

                if (y + lineH > area.Bottom + S(2))
                {
                    return;
                }

                TextRenderer.DrawText(g, piece, f, new Point(x, y), c, flags);
                if (mark)
                {
                    using var pen = new Pen(Color.FromArgb(232, 17, 35), Math.Max(1f, S(1.2f)));
                    int wy = y + Font.Height;
                    var pts = new List<PointF>();
                    for (float px = x, k = 0; px <= x + w; px += S(2f), k++)
                    {
                        pts.Add(new PointF(px, wy + (k % 2 == 0 ? -S(1f) : S(1f))));
                    }

                    if (pts.Count > 1)
                    {
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                        g.DrawLines(pen, pts.ToArray());
                    }
                }

                x += w;
            }
        }

        Run(_before, Font, t.TextMuted, false);
        Run(_word, bold, t.Text, true);
        Run(_after, Font, t.TextMuted, false);
    }
}
