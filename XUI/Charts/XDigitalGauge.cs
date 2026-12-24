using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// Seven-segment digital display (digits, A-F, minus, colon, decimal point, °, a few letters).
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Text))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Text), nameof(DigitCount), nameof(SegmentColor), nameof(Slant))]
[Description("Seven-segment digital display.")]
public partial class XDigitalGauge : XControl
{
    private int _digits = 6;
    private float _slant = 8;
    private float _thickness = 0.16f;
    private Color _on;
    private Color _off;

    public XDigitalGauge()
    {
        Text = "12:34";
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(240, 80);

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), DefaultValue("12:34"), System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(6), Description("Minimum number of digit cells (text is right-aligned; unlit cells show ghost segments).")]
    public int DigitCount
    {
        get => _digits;
        set
        {
            _digits = Math.Clamp(value, 1, 40);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(8f), Description("Italic slant in degrees.")]
    public float Slant
    {
        get => _slant;
        set
        {
            _slant = Math.Clamp(value, 0, 20);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(0.16f), Description("Segment thickness relative to digit width.")]
    public float SegmentThickness
    {
        get => _thickness;
        set
        {
            _thickness = Math.Clamp(value, 0.06f, 0.3f);
            Invalidate();
        }
    }

    [Category("Colors"), Description("Lit segment color. Empty = accent.")]
    public Color SegmentColor
    {
        get => _on;
        set
        {
            _on = value;
            Invalidate();
        }
    }

    [Category("Colors"), Description("Unlit segment color. Empty = a faint step of the lit color.")]
    public Color GhostColor
    {
        get => _off;
        set
        {
            _off = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeSegmentColor() => !_on.IsEmpty;
    private bool ShouldSerializeGhostColor() => !_off.IsEmpty;
    private void ResetSegmentColor() => SegmentColor = Color.Empty;
    private void ResetGhostColor() => GhostColor = Color.Empty;

    // segment bits: a b c d e f g
    private static int Mask(char ch) => char.ToUpperInvariant(ch) switch
    {
        '0' or 'O' or 'D' when ch is '0' or 'O' => 0b1111110,
        'D' => 0b0111101,
        '1' => 0b0110000,
        '2' => 0b1101101,
        '3' => 0b1111001,
        '4' => 0b0110011,
        '5' or 'S' => 0b1011011,
        '6' => 0b1011111,
        '7' => 0b1110000,
        '8' => 0b1111111,
        '9' => 0b1111011,
        'A' => 0b1110111,
        'B' => 0b0011111,
        'C' => 0b1001110,
        'E' => 0b1001111,
        'F' => 0b1000111,
        'H' => 0b0110111,
        'L' => 0b0001110,
        'P' => 0b1100111,
        'U' => 0b0111110,
        'R' => 0b0000101,
        'N' => 0b0010101,
        'T' => 0b0001111,
        'Y' => 0b0111011,
        '-' => 0b0000001,
        '_' => 0b0001000,
        '°' => 0b1100011,
        '=' => 0b0001001,
        _ => 0,
    };

    private List<Cell> Cells()
    {
        var cells = new List<Cell>();
        foreach (var ch in Text ?? "")
        {
            if (ch is '.' or ',')
            {
                if (cells.Count > 0 && !cells[^1].Colon)
                {
                    cells[^1] = cells[^1] with
                    {
                        Dot = true
                    };
                }
                else
                {
                    cells.Add(new Cell(0, true, false));
                }

                continue;
            }

            if (ch == ':')
            {
                cells.Add(new Cell(0, false, true));
                continue;
            }

            cells.Add(new Cell(Mask(ch), false, false));
        }

        int digits = cells.Count(c => !c.Colon);
        while (digits < _digits)
        {
            cells.Insert(0, new Cell(0, false, false));
            digits++;
        }

        return cells;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(ChartPalette.Surface(t)))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        var on = _on.Or(t.Accent);
        var off = _off.Or(ColorUtil.Blend(ChartPalette.Surface(t), on, t.IsDark ? 0.10f : 0.08f));
        var cells = Cells();
        int digitCells = cells.Count(c => !c.Colon);
        int colons = cells.Count(c => c.Colon);
        float pad = S(8f);
        float h = Height - pad * 2;
        float slantPx = (float)Math.Tan(_slant * Math.PI / 180) * h;
        // digit width from height (0.55 aspect), shrink to fit the width
        float dw = h * 0.55f;
        float gap = dw * 0.28f;
        float colonW = dw * 0.4f;
        float needed = digitCells * (dw + gap) + colons * colonW + slantPx;
        if (needed > Width - pad * 2)
        {
            float k = (Width - pad * 2) / needed;
            dw *= k;
            gap *= k;
            colonW *= k;
            slantPx *= k;
            h *= k;
        }

        float total = digitCells * (dw + gap) + colons * colonW;
        float x = Width - pad - total - slantPx / 2 + gap / 2;
        float top = (Height - h) / 2;
        float th = Math.Max(S(2f), dw * _thickness / 0.55f * 0.55f);
        foreach (var cell in cells)
        {
            if (cell.Colon)
            {
                float r = th * 0.55f;
                foreach (var fy in new[] { 0.32f, 0.68f })
                {
                    float cy = top + h * fy;
                    float cx = x + colonW / 2 + slantPx * (1 - fy) - slantPx / 2;
                    using var b = new SolidBrush(on);
                    g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
                }

                x += colonW;
                continue;
            }

            DrawDigit(g, x, top, dw, h, th, slantPx, cell.Mask, on, off);
            var dotColor = cell.Dot ? on : off;
            float dr = th * 0.55f;
            using (var b = new SolidBrush(dotColor))
            {
                g.FillEllipse(b, x + dw + gap * 0.18f - slantPx / 2 * 0, top + h - dr * 2, dr * 2, dr * 2);
            }

            x += dw + gap;
        }
    }

    private static void DrawDigit(Graphics g, float x, float y, float w, float h, float th, float slant, int mask, Color on, Color off)
    {
        // skew: points higher up shift right
        PointF P(float px, float py) => new(x + px + slant * (1 - py / h) - slant / 2, y + py);
        float hh = h / 2;
        float ht = th / 2;
        float inset = th * 0.08f;
        PolygonF H(float cy, float x0, float x1) => new([
            P(x0 + ht, cy),
            P(x0 + th, cy - ht),
            P(x1 - th, cy - ht),
            P(x1 - ht, cy),
            P(x1 - th, cy + ht),
            P(x0 + th, cy + ht)]);
        PolygonF V(float cx, float y0, float y1) => new([
            P(cx, y0 + ht),
            P(cx + ht, y0 + th),
            P(cx + ht, y1 - th),
            P(cx, y1 - ht),
            P(cx - ht, y1 - th),
            P(cx - ht, y0 + th)]);
        var segs = new[]
        {
            H(ht, inset, w - inset),                 // a
            V(w - ht, inset, hh - inset),            // b
            V(w - ht, hh + inset, h - inset),        // c
            H(h - ht, inset, w - inset),             // d
            V(ht, hh + inset, h - inset),            // e
            V(ht, inset, hh - inset),                // f
            H(hh, inset, w - inset),                 // g
        };
        for (int i = 0; i < 7; i++)
        {
            bool lit = (mask & (1 << (6 - i))) != 0;
            using var b = new SolidBrush(lit ? on : off);
            g.FillPolygon(b, segs[i].Points);
        }
    }
}
