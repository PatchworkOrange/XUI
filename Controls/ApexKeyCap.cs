using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Renders a keyboard shortcut as a row of keycaps, e.g. <c>Ctrl + Shift + S</c>. The text is split on
/// <see cref="Separator"/>; each token is drawn as a themed cap with a thin "+" between. Auto-sizes to its content.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Text), nameof(Shortcut), nameof(Separator), nameof(ShowPlus), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Shortcut))]
[Description("Renders a keyboard shortcut (e.g. Ctrl+Shift+S) as themed keycaps.")]
public class XKeyCap : XControl
{
    private string _shortcut = "Ctrl+S";
    private char _separator = '+';
    private bool _showPlus = true;

    public XKeyCap()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(96, 24);

    [Category("Appearance"), DefaultValue("Ctrl+S"), Localizable(true), Description("Shortcut text, split on Separator.")]
    public string Shortcut
    {
        get => _shortcut;
        set
        {
            _shortcut = value ?? "";
            AutoResize();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue('+'), Description("Character the shortcut is split on.")]
    public char Separator
    {
        get => _separator;
        set
        {
            _separator = value;
            AutoResize();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Draw a '+' between keycaps.")]
    public bool ShowPlus
    {
        get => _showPlus;
        set
        {
            _showPlus = value;
            AutoResize();
            Invalidate();
        }
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        AutoResize();
    }

    private string[] Tokens() =>
        _shortcut.Split(_separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private void AutoResize()
    {
        if (!IsHandleCreated && !DesignMode)
        {
            return;
        }

        using var g = CreateGraphics();
        int padX = S(8);
        int capH = S(20);
        int gap = S(6);
        int total = 0;
        var toks = Tokens();
        for (int i = 0; i < toks.Length; i++)
        {
            Size ts = TextRenderer.MeasureText(g, toks[i], Font, Size.Empty, TextFormatFlags.NoPadding);
            total += Math.Max(capH, ts.Width + padX * 2);
            if (i < toks.Length - 1)
            {
                total += gap;
                if (_showPlus)
                {
                    total += TextRenderer.MeasureText(g, "+", Font, Size.Empty, TextFormatFlags.NoPadding).Width + gap;
                }
            }
        }

        Height = capH + S(4);
        Width = Math.Max(capH, total) + S(2);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var toks = Tokens();
        if (toks.Length == 0)
        {
            return;
        }

        int padX = S(8);
        int gap = S(6);
        float capH = Height - S(4);
        float radius = S(5f);
        float x = S(1);
        float midY = Height / 2f;

        Color fill = Enabled ? Theme.SurfaceAlt.Or(Theme.Surface) : Theme.SurfaceAlt;
        Color border = Enabled ? Theme.Border : Theme.SurfaceAlt;
        Color fore = Enabled ? Theme.Text : Theme.TextDisabled;
        Color plus = Enabled ? Theme.TextMuted.Or(Theme.Text) : Theme.TextDisabled;

        for (int i = 0; i < toks.Length; i++)
        {
            Size ts = TextRenderer.MeasureText(g, toks[i], Font, Size.Empty, TextFormatFlags.NoPadding);
            float capW = Math.Max(capH, ts.Width + padX * 2);
            var r = new RectangleF(x, (Height - capH) / 2f, capW, capH);
            Painter.FillShape(g, fill, r, radius, CornerShape);
            Painter.DrawShape(g, border, S(1f), r, radius, CornerShape);
            // subtle bottom shade for a "key" feel
            using (var pen = new Pen(ColorUtil.WithAlpha(border, 120), 1f))
            {
                g.DrawLine(pen, r.X + radius, r.Bottom - S(1f), r.Right - radius, r.Bottom - S(1f));
            }

            TextRenderer.DrawText(g, toks[i], Font, Rectangle.Round(r), fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            x += capW;

            if (i < toks.Length - 1)
            {
                x += gap;
                if (_showPlus)
                {
                    Size ps = TextRenderer.MeasureText(g, "+", Font, Size.Empty, TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(g, "+", Font, new Rectangle((int)x, (int)(midY - ps.Height / 2f), ps.Width, ps.Height), plus,
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    x += ps.Width + gap;
                }
            }
        }
    }
}
