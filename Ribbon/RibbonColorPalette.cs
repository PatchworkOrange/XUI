using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Ribbon;

internal sealed class RibbonColorPalette : XControl
{
    private readonly XRibbonColorItem _item;

    private readonly List<(Rectangle Bounds, Color Color, string Name)> _cells = new List<(Rectangle, Color, string)>();

    private Rectangle _auto;

    private Rectangle _more;

    private int _hot = -2;

    internal static readonly Color[] Standard = new Color[10]
    {
        Color.FromArgb(192, 0, 0),
        Color.FromArgb(255, 0, 0),
        Color.FromArgb(255, 192, 0),
        Color.FromArgb(255, 255, 0),
        Color.FromArgb(146, 208, 80),
        Color.FromArgb(0, 176, 80),
        Color.FromArgb(0, 176, 240),
        Color.FromArgb(0, 112, 192),
        Color.FromArgb(0, 32, 96),
        Color.FromArgb(112, 48, 160)
    };

    private readonly int _themeTop;

    private readonly int _standardTop;

    internal IReadOnlyList<Color> Colors => _cells.Select(((Rectangle Bounds, Color Color, string Name) c) => c.Color).ToList();

    public event EventHandler<Color>? Picked;

    public RibbonColorPalette(XRibbonColorItem item, Font font)
    {
        _item = item;
        Font = font;
        SetStyle(ControlStyles.Selectable, value: false);
        int num = S(20);
        int num2 = S(4);
        int num3 = S(10);
        int num4 = 10;
        int num5 = num3;
        if (item.ShowAutomatic)
        {
            _auto = new Rectangle(num3, num5, num4 * (num + num2) - num2, S(28));
            num5 = _auto.Bottom + S(8);
        }

        Color[] array = (from i in Enumerable.Range(0, 8)
                         select ChartPalette.Series(i, dark: false)).Concat(new Color[2]
        {
            Color.White,
            Color.Black
        }).ToArray();
        num5 += Font.Height + S(4);
        int num6 = num5;
        for (int num7 = 0; num7 < 4; num7++)
        {
            for (int num8 = 0; num8 < num4; num8++)
            {
                Color color = array[num8];
                if (1 == 0)
                {
                }

                Color color2 = num7 switch
                {
                    0 => color,
                    1 => ColorUtil.Blend(color, Color.White, 0.6f),
                    2 => ColorUtil.Blend(color, Color.White, 0.3f),
                    _ => ColorUtil.Blend(color, Color.Black, 0.35f),
                };
                if (1 == 0)
                {
                }

                Color item2 = color2;
                _cells.Add((new Rectangle(num3 + num8 * (num + num2), num5, num, num), item2, $"#{item2.R:X2}{item2.G:X2}{item2.B:X2}"));
            }

            num5 += num + ((num7 == 0) ? (num2 * 2) : (num2 / 2));
        }

        num5 += S(8) + Font.Height + S(4);
        _standardTop = num5 - Font.Height - S(4);
        _themeTop = num6 - Font.Height - S(4);
        for (int num9 = 0; num9 < num4; num9++)
        {
            _cells.Add((new Rectangle(
                num3 + num9 * (num + num2),
                num5,
                num,
                num), Standard[num9], $"#{Standard[num9].R:X2}{Standard[num9].G:X2}{Standard[num9].B:X2}"));
        }

        num5 += num + S(10);
        _more = new Rectangle(num3, num5, num4 * (num + num2) - num2, S(28));
        Size = new Size(num3 * 2 + num4 * (num + num2) - num2, _more.Bottom + num3);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(theme.MenuBack))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        using (Pen pen = new Pen(theme.MenuBorder))
        {
            graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        if (!_auto.IsEmpty)
        {
            if (_hot == -1)
            {
                Painter.FillShape(graphics, theme.MenuHover, _auto, S(4), CornerShape);
            }

            Rectangle rect = new Rectangle(_auto.Left + S(6), _auto.Top + S(6), S(16), S(16));
            using (Pen pen2 = new Pen(theme.Text))
            {
                graphics.DrawRectangle(pen2, rect);
            }

            using (Pen pen3 = new Pen(theme.Danger, S(1.5f)))
            {
                graphics.DrawLine(pen3, rect.Left, rect.Bottom, rect.Right, rect.Top);
            }

            TextRenderer.DrawText(
                graphics,
                _item.AutomaticText,
                Font,
                Rectangle.FromLTRB(rect.Right + S(8), _auto.Top, _auto.Right, _auto.Bottom),
                theme.Text,
                TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
        }

        TextRenderer.DrawText(graphics, "Theme colors", Font, new Point(S(10), _themeTop), theme.TextMuted);
        TextRenderer.DrawText(graphics, "Standard colors", Font, new Point(S(10), _standardTop), theme.TextMuted);
        for (int i = 0; i < _cells.Count; i++)
        {
            var (rect2, color, _) = _cells[i];
            using (SolidBrush brush2 = new SolidBrush(color))
            {
                graphics.FillRectangle(brush2, rect2);
            }

            bool flag = color.ToArgb() == _item.SelectedColor.ToArgb();
            using Pen pen4 = new Pen(
                ((i == _hot) | flag) ? theme.Accent : ColorUtil.Blend(theme.MenuBack, theme.Text, 0.25f),
                (!((i == _hot) | flag)) ? 1 : S(2));
            graphics.DrawRectangle(pen4, rect2.X, rect2.Y, rect2.Width - 1, rect2.Height - 1);
        }

        if (_hot == -3)
        {
            Painter.FillShape(graphics, theme.MenuHover, _more, S(4), CornerShape);
        }

        TextRenderer.DrawText(
            graphics,
            "More colors…",
            Font,
            Rectangle.FromLTRB(_more.Left + S(30), _more.Top, _more.Right, _more.Bottom),
            theme.Text,
            TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
        GlyphPainter.Draw(graphics, "E790", new Rectangle(_more.Left + S(4), _more.Top, S(22), _more.Height), theme.Text, S(14));
    }

    private int HitIndex(Point p)
    {
        int result;
        if (_auto.Contains(p))
        {
            result = -1;
        }
        else
        {
            result = (_more.Contains(p)
                ? (-3)
                : _cells.FindIndex(((Rectangle Bounds, Color Color, string Name) c) => Rectangle
                    .Inflate(c.Bounds, S(2), S(2))
                    .Contains(p)));
        }

        return result;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int num = HitIndex(e.Location);
        if (num != _hot)
        {
            _hot = num;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int num = HitIndex(e.Location);
        if (num == -1)
        {
            Picked?.Invoke(this, Color.Empty);
        }
        else if (num >= 0)
        {
            Picked?.Invoke(this, _cells[num].Color);
        }
        else
        {
            if (num != -3)
            {
                return;
            }

            using ColorDialog colorDialog = new ColorDialog
            {
                Color = (_item.SelectedColor.IsEmpty ? Color.Black : _item.SelectedColor),
                FullOpen = true
            };
            Form owner = FindForm();
            Picked?.Invoke(this, Color.Transparent);
            if (colorDialog.ShowDialog(owner) == DialogResult.OK)
            {
                _item.SelectedColor = colorDialog.Color;
                _item.PerformClick();
            }
        }
    }
}
