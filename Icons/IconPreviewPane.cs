using System.ComponentModel;
using XUI.Controls;
using XUI.Navigation;

namespace XUI.Icons;

/// <summary>
/// Big previews of the chosen icon at common sizes plus the name, code and C# constant.
/// </summary>
[System.ComponentModel.ToolboxItem(false)]
internal sealed class IconPreviewPane : XControl
{
    private string _glyph = "";

    public IconPreviewPane()
    {
        SetStyle(ControlStyles.Selectable, false);
        AnimationDuration = 0;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            Invalidate();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.SurfaceAlt))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        var s = GlyphPainter.Resolve(_glyph);
        int pad = S(12);
        int y = pad;
        if (s.Length == 0)
        {
            TextRenderer.DrawText(
                g,
                "No icon",
                Font,
                new Rectangle(0, 0, Width, S(140)),
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        // large tile
        int big = Math.Min(Width - 2 * pad, S(110));
        var tile = new Rectangle((Width - big) / 2, y, big, big);
        Drawing.Painter.FillShape(g, t.Surface, tile, S(8), CornerShape);
        GlyphPainter.Draw(g, s, tile, t.Text, big * 0.6f);
        y = tile.Bottom + S(12);
        // size ramp 16 / 24 / 32 / 48, plus an accent-on-accent swatch
        int x = pad;
        foreach (int px in new[] { 16, 24, 32, 48 })
        {
            int box = S(px) + S(8);
            var r = new Rectangle(x, y + (S(56) - box) / 2, box, box);
            GlyphPainter.Draw(g, s, r, t.Text, S(px));
            TextRenderer.DrawText(
                g,
                px.ToString(),
                Font,
                new Rectangle(r.X - S(6), y + S(56), r.Width + S(12), Font.Height),
                t.TextMuted,
                TextFormatFlags.HorizontalCenter);
            x = r.Right + S(6);
        }

        y += S(56) + Font.Height + S(10);
        var swatch = new Rectangle(pad, y, S(40), S(40));
        Drawing.Painter.FillShape(g, t.Accent, swatch, S(6), CornerShape);
        GlyphPainter.Draw(g, s, swatch, t.AccentText, S(22));
        var sw2 = new Rectangle(swatch.Right + S(8), y, S(40), S(40));
        Drawing.Painter.FillShape(g, t.Danger, sw2, S(6), CornerShape);
        GlyphPainter.Draw(g, s, sw2, Color.White, S(22));
        y = swatch.Bottom + S(14);
        // details
        int code = char.ConvertToUtf32(s, 0);
        var info = XIcons.FromCode(code);
        using var bold = new Font(Font, FontStyle.Bold);
        void Line(string text, Font f, Color c)
        {
            var rc = new Rectangle(pad, y, Width - 2 * pad, f.Height * 2);
            var sz = TextRenderer.MeasureText(
                g,
                text,
                f,
                new Size(rc.Width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, text, f, rc, c, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            y += Math.Min(sz.Height, rc.Height) + S(4);
        }

        Line(info?.Name ?? "Unnamed glyph", bold, t.Text);
        Line($"U+{code:X4}" + (info != null ? $" · {info.Category}" : ""), Font, t.TextMuted);
        if (info != null)
        {
            Line(info.Set == IconSet.Fluent ? $"XIcons.{info.Name}" : $"XSymbols.{info.Name}", Font, t.Accent);
        }

        if (info is { Keywords.Length: > 0 })
        {
            Line(info.Keywords, Font, t.TextMuted);
        }
    }
}
