using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Syntax;

namespace XUI.Theming;

/// <summary>
/// A painted miniature application in a given theme: title bar, ribbon, tabs, form controls, list, menu, code and
/// status bar. Every element is drawn with the theme color it uses in the real controls, and clicking one reports
/// that color's slot key (<see cref="SlotClicked"/>), so a theme editor can jump to it.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(PreviewThemeName))]
[Description("Live miniature of an app in a theme; click an element to find the theme color it uses.")]
public class XThemePreview : XControl
{
    private XTheme? _theme;
    private readonly List<(Rectangle Bounds, string Key)> _hits = [];
    private string? _hotKey;
    private string? _highlight;

    public XThemePreview()
    {
        SetStyle(ControlStyles.Selectable, false);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(520, 360);

    /// <summary>
    /// The theme to draw (null = the current theme).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XTheme? PreviewTheme
    {
        get => _theme;
        set
        {
            _theme = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The previewed theme by name (pick one at design time); empty follows the current theme.
    /// </summary>
    [Category("Appearance"), DefaultValue(""), TypeConverter(typeof(ThemeNameConverter)), Description("Theme to preview; empty = the application's current theme.")]
    public string PreviewThemeName
    {
        get => _theme?.Name ?? "";
        set => PreviewTheme = string.IsNullOrEmpty(value) ? null : ThemeManager.Find(value);
    }

    /// <summary>
    /// A slot to outline (e.g. the one selected in the editor).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? HighlightKey
    {
        get => _highlight;
        set
        {
            _highlight = value;
            Invalidate();
        }
    }

    public event EventHandler<string>? SlotClicked;

    /// <summary>
    /// The slot under a client point (null when none).
    /// </summary>
    public string? SlotAt(Point p)
    {
        for (int i = _hits.Count - 1; i >= 0; i--)
        {
            if (_hits[i].Bounds.Contains(p))
            {
                return _hits[i].Key;
            }
        }

        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var k = SlotAt(e.Location);
        if (k != _hotKey)
        {
            _hotKey = k;
            Cursor = k != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hotKey = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (SlotAt(e.Location) is { } k)
        {
            SlotClicked?.Invoke(this, k);
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var host = Theme;
        using (var b = new SolidBrush(BackColor.A == 255 && BackColor != SystemColors.Control ? BackColor : host.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        var t = _theme ?? Theme;
        _hits.Clear();
        const float W = 680;
        const float H = 470;
        float scale = Math.Min((Width - 8) / W, (Height - 8) / H);
        if (scale <= 0.1f)
        {
            return;
        }

        float ox = (Width - W * scale) / 2;
        float oy = (Height - H * scale) / 2;
        Rectangle R(float x, float y, float w, float h) => Rectangle.Round(new RectangleF(
            ox + x * scale,
            oy + y * scale,
            w * scale,
            h * scale));
        var fonts = new Dictionary<(float, FontStyle), Font>();
        Font F(float size, FontStyle st = FontStyle.Regular)
        {
            if (!fonts.TryGetValue((size, st), out var f))
            {
                fonts[(size, st)] = f = t.CreateFont(Math.Max(4f, size * scale * 96f / DeviceDpi), st);
            }

            return f;
        }

        void Fill(Color c, Rectangle r, string? key = null, float radius = 0)
        {
            if (c.IsEmpty)
            {
                return;
            }

            if (radius > 0)
            {
                Painter.FillShape(g, c, r, radius * scale, CornerShape);
            }
            else
            {
                using (var b = new SolidBrush(c))
                {
                    g.FillRectangle(b, r);
                }
            }

            if (key != null)
            {
                _hits.Add((r, key));
            }
        }

        void Grad(Color a, Color b2, Rectangle r, string key, string? keyEnd = null, float radius = 0)
        {
            if (b2.IsEmpty)
            {
                Fill(a, r, key, radius);
                return;
            }

            using var lg = new LinearGradientBrush(
                new Rectangle(r.X - 1, r.Y, r.Width + 2, r.Height),
                a,
                b2,
                LinearGradientMode.Horizontal);
            if (radius > 0)
            {
                using var path = Painter.RoundRect(r, radius * scale);
                g.FillPath(lg, path);
            }
            else
            {
                g.FillRectangle(lg, r);
            }

            _hits.Add((r, key));
            if (keyEnd != null)
            {
                _hits.Add((new Rectangle(r.X + r.Width * 2 / 3, r.Y, r.Width / 3, r.Height), keyEnd));
            }
        }

        void Line(Color c, float x1, float y1, float x2, float y2, string? key = null, float width = 1)
        {
            using var p = new Pen(c, Math.Max(1, width * scale));
            g.DrawLine(p, ox + x1 * scale, oy + y1 * scale, ox + x2 * scale, oy + y2 * scale);
            if (key != null)
            {
                _hits.Add((Rectangle.FromLTRB(
                    (int)(ox + Math.Min(x1, x2) * scale) - 3,
                    (int)(oy + Math.Min(y1, y2) * scale) - 3,
                    (int)(ox + Math.Max(x1, x2) * scale) + 3,
                    (int)(oy + Math.Max(y1, y2) * scale) + 3), key));
            }
        }

        void Box(Color c, Rectangle r, string? key = null, float radius = 4)
        {
            Painter.DrawShape(g, c, Math.Max(1, scale), r, radius * scale, CornerShape);
            if (key != null)
            {
                _hits.Add((new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, 4), key));
                _hits.Add((new Rectangle(r.X - 2, r.Bottom - 2, r.Width + 4, 4), key));
            }
        }

        void Text(
            string s,
            Color c,
            Rectangle r,
            string? key = null,
            float size = 9,
            FontStyle st = FontStyle.Regular,
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter)
        {
            TextRenderer.DrawText(
                g,
                s,
                F(size, st),
                r,
                c,
                flags | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (key != null)
            {
                var sz = TextRenderer.MeasureText(g, s, F(size, st), Size.Empty, TextFormatFlags.NoPadding);
                int x = (flags & TextFormatFlags.HorizontalCenter) != 0
                    ? r.X + (r.Width - sz.Width) / 2
                    : (flags & TextFormatFlags.Right) != 0 ? r.Right - sz.Width : r.X;
                _hits.Add((new Rectangle(x, r.Y + (r.Height - sz.Height) / 2, Math.Min(sz.Width, r.Width), sz.Height), key));
            }
        }

        // ---- window ----
        Fill(t.Window, R(0, 0, W, H), "Window");
        // ---- title bar ----
        Grad(t.TitleBarBack, t.TitleBarBackEnd, R(0, 0, W, 30), "TitleBarBack", "TitleBarBackEnd");
        Fill(t.Accent, R(10, 9, 12, 12), null, 2);
        Text("Setlist.apx - My App", t.TitleBarText, R(30, 0, 300, 30), "TitleBarText");
        Fill(ThemeContrast.Over(t.CaptionButtonHover, t.TitleBarBack), R(W - 138, 0, 46, 30), "CaptionButtonHover");
        Line(t.TitleBarText, W - 121, 15, W - 109, 15);
        Box(t.TitleBarText, R(W - 70, 10, 10, 10), null, 0);
        Fill(t.CloseButtonHover, R(W - 46, 0, 46, 30), "CloseButtonHover");
        Line(t.CloseButtonHoverText, W - 28, 10, W - 18, 20, "CloseButtonHoverText");
        Line(t.CloseButtonHoverText, W - 28, 20, W - 18, 10);
        // ---- ribbon ----
        Fill(t.RibbonTabStripBack, R(0, 30, W, 26), "RibbonTabStripBack");
        Fill(t.RibbonAppButton, R(0, 30, 46, 26), "RibbonAppButton");
        Text(
            "File",
            t.RibbonAppButtonText,
            R(0, 30, 46, 26),
            "RibbonAppButtonText",
            9,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Fill(t.RibbonBack, R(52, 33, 60, 23), "RibbonBack");
        Text(
            "Home",
            t.Text,
            R(52, 33, 60, 23),
            "Text",
            9,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Text(
            "Insert",
            t.TextMuted,
            R(116, 33, 60, 23),
            "TextMuted",
            9,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Fill(t.RibbonBack, R(0, 56, W, 58), "RibbonBack");
        for (int i = 0; i < 3; i++)
        {
            Fill(ColorUtil.Blend(t.RibbonBack, t.Text, 0.55f), R(16 + i * 34, 64, 22, 22), null, 4);
        }

        Line(t.RibbonGroupSeparator, 124, 62, 124, 108, "RibbonGroupSeparator");
        for (int i = 0; i < 4; i++)
        {
            Fill(ColorUtil.Blend(t.RibbonBack, t.Text, 0.55f), R(136 + i * 30, 64, 20, 20), null, 4);
        }

        Line(t.RibbonGroupSeparator, 262, 62, 262, 108, "RibbonGroupSeparator");
        Text(
            "Clipboard",
            t.RibbonGroupCaption,
            R(10, 92, 110, 18),
            "RibbonGroupCaption",
            8,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Text(
            "Font",
            t.RibbonGroupCaption,
            R(130, 92, 130, 18),
            "RibbonGroupCaption",
            8,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        // ---- document tabs ----
        Fill(t.TabStripBack, R(0, 114, W, 30), "TabStripBack");
        Fill(t.TabSelected, R(10, 118, 96, 26), "TabSelected", 4);
        Fill(t.Accent, R(30, 141, 56, 3), "Accent", 1.5f);
        Text(
            "Overview",
            t.TabSelectedText,
            R(10, 118, 96, 23),
            "TabSelectedText",
            9,
            FontStyle.Bold,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Fill(t.TabHover, R(110, 118, 86, 26), "TabHover", 4);
        Text(
            "Details",
            t.Text,
            R(110, 118, 86, 23),
            "Text",
            9,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Text(
            "Notes",
            t.TextMuted,
            R(200, 118, 86, 23),
            "TextMuted",
            9,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        // ---- left card: form controls ----
        var card = R(12, 154, 330, 282);
        Fill(t.Surface, card, "Surface", 6);
        Box(t.Border, card, "Border", 6);
        Text("Sign in", t.Text, R(26, 162, 200, 22), "Text", 11, FontStyle.Bold);
        var tb1 = R(26, 190, 300, 26);
        Fill(t.InputBack, tb1, "InputBack", 4);
        Box(t.InputBorder, tb1, "InputBorder");
        Text("Kelly", t.Text, R(34, 190, 40, 26), "Text");
        var selR = R(72, 194, 56, 18);
        Fill(t.Selection, selR, "Selection");
        Text(
            "Keagy",
            t.SelectionText,
            selR,
            "SelectionText",
            9,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        var tb2 = R(26, 224, 300, 26);
        Fill(t.InputBack, tb2, "InputBack", 4);
        Painter.DrawShape(g, t.BorderFocused, 2 * scale, tb2, 4 * scale, CornerShape);
        _hits.Add((new Rectangle(tb2.X - 2, tb2.Y - 2, tb2.Width + 4, 5), "BorderFocused"));
        Text("Password (focused)", t.TextDisabled, R(34, 224, 200, 26), "TextDisabled");
        // check box + toggle
        Grad(t.Accent, t.AccentGradientEnd, R(26, 260, 16, 16), "Accent", null, 3);
        Line(t.AccentText, 29.5f, 268, 32.5f, 271.5f, "AccentText", 1.8f);
        Line(t.AccentText, 32.5f, 271.5f, 38.5f, 264, null, 1.8f);
        Text("Remember me", t.Text, R(48, 258, 110, 20), "Text");
        Grad(t.Accent, t.AccentGradientEnd, R(186, 259, 36, 18), "Accent", null, 9);
        using (var b = new SolidBrush(t.AccentText))
        {
            g.FillEllipse(b, R(206, 262, 12, 12));
        }

        Fill(t.Track, R(234, 259, 36, 18), "Track", 9);
        using (var b = new SolidBrush(t.TextMuted))
        {
            g.FillEllipse(b, R(238, 262, 12, 12));
        }

        // buttons
        float bx = 26;
        void Btn(string label, Color back, string backKey, Color fore, string foreKey, Color border, float w)
        {
            var r = R(bx, 288, w, 28);
            Fill(back, r, backKey, 4);
            if (!border.IsEmpty)
            {
                Box(border, r, "Border");
            }

            Text(label, fore, r, foreKey, 9, FontStyle.Regular, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            bx += w + 6;
        }

        Btn("Cancel", t.Surface, "Surface", t.Text, "Text", t.Border, 62);
        Btn("Hover", t.SurfaceHover, "SurfaceHover", t.Text, "Text", t.BorderHover, 56);
        Btn("Pressed", t.SurfacePressed, "SurfacePressed", t.Text, "Text", t.Border, 62);
        var prim = R(bx, 288, 92, 28);
        Grad(t.Accent, t.AccentGradientEnd, prim, "Accent", "AccentGradientEnd", 4);
        Text(
            "Sign in",
            t.AccentText,
            prim,
            "AccentText",
            9,
            FontStyle.Bold,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        bx += 98;
        var hovP = R(26, 322, 92, 26);
        Fill(t.AccentHover, hovP, "AccentHover", 4);
        Text(
            "Hover",
            t.AccentText,
            hovP,
            "AccentText",
            9,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        var preP = R(124, 322, 92, 26);
        Fill(t.AccentPressed, preP, "AccentPressed", 4);
        Text(
            "Pressed",
            t.AccentText,
            preP,
            "AccentText",
            9,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        Text(
            "Disabled",
            t.TextDisabled,
            R(232, 322, 92, 26),
            "TextDisabled",
            9,
            FontStyle.Regular,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        // status
        Text("● Error", t.Danger, R(26, 356, 70, 20), "Danger", 9, FontStyle.Bold);
        Text("● Saved", t.Success, R(104, 356, 70, 20), "Success", 9, FontStyle.Bold);
        Text("● Low space", t.Warning, R(182, 356, 100, 20), "Warning", 9, FontStyle.Bold);
        Fill(t.Track, R(26, 388, 300, 6), "Track", 3);
        Grad(t.Accent, t.AccentGradientEnd, R(26, 388, 190, 6), "Accent", null, 3);
        Text("Uploading 63%", t.TextMuted, R(26, 400, 300, 20), "TextMuted", 8);

        // ---- right: list + menu + code ----
        var list = R(352, 154, 316, 132);
        Fill(t.Surface, list, "Surface", 6);
        Box(t.Border, list, "Border", 6);
        string[] rows = ["Sister Christian", "Rock in America", "When You Close Your Eyes", "Sentimental Street", "Goodbye"];
        for (int i = 0; i < rows.Length; i++)
        {
            var rr = R(358, 160 + i * 24, 304, 24);
            Color back = i == 2 ? t.Selection : i == 1 ? t.SurfaceHover : i % 2 == 1 ? t.SurfaceAlt : Color.Empty;
            string backKey = i == 2 ? "Selection" : i == 1 ? "SurfaceHover" : "SurfaceAlt";
            if (!back.IsEmpty)
            {
                Fill(back, rr, backKey, 4);
            }

            Color fore = i == 2 ? t.SelectionText : i == 4 ? t.TextDisabled : t.Text;
            Text(rows[i], fore, R(368, 160 + i * 24, 220, 24), i == 2 ? "SelectionText" : i == 4 ? "TextDisabled" : "Text");
            Text(
                i == 4 ? "—" : $"{4 + i % 2}:{12 + i * 7:00}",
                i == 2 ? t.SelectionText : t.TextMuted,
                R(590, 160 + i * 24, 64, 24),
                i == 2 ? "SelectionText" : "TextMuted",
                9,
                FontStyle.Regular,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        // a context menu over the list
        var menu = R(520, 230, 140, 100);
        using (var sh = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
        {
            g.FillRectangle(sh, Rectangle.Inflate(menu, 0, 0) with
            {
                X = menu.X + 3,
                Y = menu.Y + 4
            });
        }

        Fill(t.MenuBack, menu, "MenuBack");
        using (var p = new Pen(t.MenuBorder))
        {
            g.DrawRectangle(p, menu.X, menu.Y, menu.Width - 1, menu.Height - 1);
        }

        _hits.Add((new Rectangle(menu.X - 2, menu.Y - 2, menu.Width + 4, 4), "MenuBorder"));
        Text("Copy", t.Text, R(532, 234, 120, 22), "Text");
        Fill(t.MenuHover, R(524, 256, 132, 22), "MenuHover", 3);
        Text("Rename", t.Text, R(532, 256, 120, 22), "Text");
        Line(t.MenuSeparator, 528, 283, 652, 283, "MenuSeparator");
        Text("Delete", t.Danger, R(532, 288, 120, 22), "Danger");
        Text("Properties", t.TextDisabled, R(532, 306, 120, 22), "TextDisabled");

        // code editor
        var code = R(352, 296, 316, 140);
        var edBack = ThemeContrast.EditorBackground(t);
        Fill(edBack, code, "Window", 6);
        Box(t.Border, code, "Border", 6);
        var pal = SyntaxPalette.ForTheme(t);
        (string Text, TokenKind? Kind)[][] lines =
        [
            [("// Night Ranger, 1983", TokenKind.Comment)],
            [("public ", TokenKind.Keyword), ("class ", TokenKind.Keyword), ("Song", TokenKind.Type), (" {", TokenKind.Punctuation)],
            [
                ("  string ", TokenKind.Keyword),
                ("Title", TokenKind.Variable),
                (" = ", TokenKind.Operator),
                ("\"Motoring\"", TokenKind.String),
                (";", TokenKind.Punctuation)],
            [
                ("  int ", TokenKind.Keyword),
                ("Year", TokenKind.Variable),
                (" = ", TokenKind.Operator),
                ("1983", TokenKind.Number),
                (";", TokenKind.Punctuation)],
            [
                ("  if ", TokenKind.ControlKeyword),
                ("(", TokenKind.Punctuation),
                ("Play", TokenKind.Function),
                ("()) ", TokenKind.Punctuation),
                ("return ", TokenKind.ControlKeyword),
                ("true", TokenKind.Literal),
                (";", TokenKind.Punctuation)],
            [
                ("  [", TokenKind.Punctuation),
                ("Encore", TokenKind.Decorator),
                ("] ", TokenKind.Punctuation),
                ("Math", TokenKind.Builtin),
                (".Max(", TokenKind.Function),
                ("0", TokenKind.Number),
                (")", TokenKind.Punctuation)],
            [("}", TokenKind.Punctuation)],
        ];
        var mono = new Font("Consolas", Math.Max(4f, 8.5f * scale * 96f / DeviceDpi));
        try
        {
            for (int li = 0; li < lines.Length; li++)
            {
                float y = 302 + li * 18.5f;
                int x = R(362, 0, 0, 0).X;
                foreach (var (txt, kind) in lines[li])
                {
                    var c = kind is TokenKind k && !pal[k].IsEmpty ? pal[k] : t.Text;
                    var sz = TextRenderer.MeasureText(g, txt, mono, Size.Empty, TextFormatFlags.NoPadding);
                    var r = new Rectangle(x, R(0, y, 0, 18).Y, sz.Width, R(0, 0, 0, 18).Height);
                    TextRenderer.DrawText(
                        g,
                        txt,
                        mono,
                        r,
                        c,
                        TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                    if (kind is TokenKind kk && txt.Trim().Length > 0)
                    {
                        _hits.Add((r, "Syntax." + kk));
                    }

                    x += sz.Width;
                }
            }
        }
        finally
        {
            mono.Dispose();
        }

        // ---- status bar ----
        Grad(t.TitleBarBack, Color.Empty, R(0, H - 26, W, 26), "TitleBarBack");
        Text("Ready · 5 songs · 21:47", t.TitleBarText, R(10, H - 26, 400, 26), "TitleBarText", 8.5f);
        // window border
        using (var p = new Pen(t.FormBorder))
        {
            g.DrawRectangle(p, R(0, 0, W, H) with
            {
                Width = R(0, 0, W, H).Width - 1,
                Height = R(0, 0, W, H).Height - 1
            });
        }

        var outer = R(0, 0, W, H);
        _hits.Insert(0, (Rectangle.Inflate(outer, 3, 3), "FormBorder"));

        // highlight the hovered and the selected slot's regions
        void Outline(string key, Color c, float width, bool dashed)
        {
            using var p = new Pen(c, width) { DashStyle = dashed ? DashStyle.Dash : DashStyle.Solid };
            foreach (var (b, k) in _hits)
            {
                if (k == key && b.Width < outer.Width - 8)
                {
                    g.DrawRectangle(p, Rectangle.Inflate(b, 2, 2));
                }
            }
        }

        var mark = host.IsDark ? Color.White : Color.Black;
        if (_highlight != null)
        {
            Outline(_highlight, host.Accent, 2f, false);
        }

        if (_hotKey != null && _hotKey != _highlight)
        {
            Outline(_hotKey, mark, 1f, true);
        }

        foreach (var f in fonts.Values)
        {
            f.Dispose();
        }
    }
}
