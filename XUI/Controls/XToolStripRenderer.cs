using System.Drawing.Drawing2D;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Renders MenuStrip / ToolStrip / StatusStrip / ContextMenuStrip in the current theme.
/// </summary>
public class XToolStripRenderer : ToolStripProfessionalRenderer
{
    public XToolStripRenderer() : base(new XColorTable())
    {
        RoundedEdges = false;
    }

    private static XTheme T => ThemeManager.Current;

    /// <summary>
    /// How drop-down menus drawn by this renderer are outlined.
    /// </summary>
    public MenuBorderStyle DropDownBorder { get; set; } = MenuBorderStyle.Theme;

    /// <summary>
    /// The outline color when <see cref="DropDownBorder"/> is Custom.
    /// </summary>
    public Color DropDownBorderColor { get; set; } = Color.Empty;

    /// <summary>
    /// Outline width (1-4 pixels at 96 DPI).
    /// </summary>
    public int DropDownBorderWidth { get; set; } = 1;

    /// <summary>
    /// Corner shape used for menu/button hover and check highlights (Rounded, Cut, etc.).
    /// </summary>
    public CornerShape CornerShape { get; set; } = XUI.Theming.ThemeManager.DefaultShape;

    /// <summary>
    /// The color drop-down menus are outlined with right now (empty for None).
    /// </summary>
    public Color ResolveDropDownBorder() => DropDownBorder switch
    {
        MenuBorderStyle.Accent => T.Accent,
        MenuBorderStyle.Subtle => T.Border,
        MenuBorderStyle.Custom => DropDownBorderColor.IsEmpty ? T.MenuBorder : DropDownBorderColor,
        MenuBorderStyle.None => Color.Empty,
        _ => T.MenuBorder,
    };

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        var c = e.ToolStrip is ToolStripDropDown ? T.MenuBack : e.ToolStrip is StatusStrip ? T.TitleBarBack : e.ToolStrip.BackColor;
        // drop-downs WinForms makes for menu items aren't X strips: theme their native text / combo boxes here
        if (e.ToolStrip is ToolStripDropDown)
        {
            // hosted controls paint their rounded corners in the parent's BackColor
            if (e.ToolStrip.BackColor != c)
            {
                e.ToolStrip.BackColor = c;
            }

            foreach (ToolStripItem i in e.ToolStrip.Items)
            {
                if (i is ToolStripControlHost)
                {
                    StripTheming.StyleItem(i);
                }
            }
        }

        using var b = new SolidBrush(c);
        e.Graphics.FillRectangle(b, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripDropDown)
        {
            var c = ResolveDropDownBorder();
            if (c.IsEmpty || c.A == 0)
            {
                return;
            }

            int w = Math.Max(1, e.ToolStrip.LogicalToDeviceUnits(Math.Clamp(DropDownBorderWidth, 1, 4)));
            using var b = new SolidBrush(c);
            var r = new Rectangle(Point.Empty, e.ToolStrip.Size);
            e.Graphics.FillRectangle(b, 0, 0, r.Width, w);
            e.Graphics.FillRectangle(b, 0, r.Height - w, r.Width, w);
            e.Graphics.FillRectangle(b, 0, 0, w, r.Height);
            e.Graphics.FillRectangle(b, r.Width - w, 0, w, r.Height);
        }
        else if (e.ToolStrip is StatusStrip)
        {
            using var p = new Pen(T.Border);
            e.Graphics.DrawLine(p, 0, 0, e.ToolStrip.Width, 0);
        }
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        var item = e.Item;
        if (!item.Selected && !item.Pressed)
        {
            return;
        }

        if (!item.Enabled && item.IsOnDropDown)
        {
            return;
        }

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = item.IsOnDropDown
            ? new Rectangle(4, 1, item.Width - 8, item.Height - 2)
            : new Rectangle(1, 2, item.Width - 2, item.Height - 4);
        Painter.FillShape(g, item.Pressed && !item.IsOnDropDown ? T.SurfacePressed : T.MenuHover, r, 4, CornerShape);
    }

    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
    {
        var item = e.Item;
        bool check = item is ToolStripButton { Checked: true };
        if (!item.Selected && !item.Pressed && !check)
        {
            return;
        }

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(1, 1, item.Width - 2, item.Height - 2);
        var c = item.Pressed ? T.SurfacePressed : check ? ColorUtil.WithAlpha(T.Accent, 60) : T.MenuHover;
        Painter.FillShape(g, c, r, 4, CornerShape);
    }

    protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e) => OnRenderButtonBackground(e);

    protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e)
    {
        OnRenderButtonBackground(e);
        if (e.Item is ToolStripSplitButton sb)
        {
            DrawArrow(new ToolStripArrowRenderEventArgs(e.Graphics, sb, sb.DropDownButtonBounds, T.Text, ArrowDirection.Down));
        }
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        // status bars sit on the title-bar color, so they use its text color (else bright title bars get light text)
        var themeText = e.ToolStrip is StatusStrip ? T.TitleBarText : T.Text;
        bool inherited = e.Item.ForeColor == SystemColors.ControlText
            || e.Item.ForeColor.IsEmpty
            || e.ToolStrip != null && e.Item.ForeColor == e.ToolStrip.ForeColor;
        e.TextColor = !e.Item.Enabled ? T.TextDisabled : inherited ? themeText : e.Item.ForeColor;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        Painter.Chevron(e.Graphics, e.Item?.Enabled == false ? T.TextDisabled : T.TextMuted, e.ArrowRectangle, 7, e.Direction, 1.2f);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var p = new Pen(T.MenuSeparator);
        var r = e.Item.ContentRectangle;
        if (e.Vertical)
        {
            g(e).DrawLine(p, r.Width / 2, 4, r.Width / 2, r.Height - 4);
        }
        else
        {
            g(e).DrawLine(p, e.Item.IsOnDropDown ? 8 : 0, r.Height / 2, r.Width - (e.Item.IsOnDropDown ? 8 : 0), r.Height / 2);
        }

        static Graphics g(ToolStripSeparatorRenderEventArgs a) => a.Graphics;
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = Rectangle.Inflate(e.ImageRectangle, 2, 2);
        Painter.FillShape(g, ColorUtil.WithAlpha(T.Accent, 60), r, 3, CornerShape);
        if (e.Image == null)
        {
            using var pen = new Pen(T.Text, 1.6f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLines(
                pen,
                [
                    new PointF(r.X + r.Width * .28f, r.Y + r.Height * .52f),
                    new PointF(r.X + r.Width * .45f, r.Y + r.Height * .68f),
                    new PointF(r.X + r.Width * .74f, r.Y + r.Height * .34f)]);
        }
        else
        {
            g.DrawImage(e.Image, e.ImageRectangle);
        }
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
        using var b = new SolidBrush(T.MenuBack);
        e.Graphics.FillRectangle(b, e.AffectedBounds);
    }

    protected override void OnRenderGrip(ToolStripGripRenderEventArgs e)
    {
        using var b = new SolidBrush(T.TextMuted);
        var r = e.GripBounds;
        for (int y = r.Top + 4; y < r.Bottom - 4; y += 4)
        {
            e.Graphics.FillRectangle(b, r.Left + r.Width / 2 - 1, y, 2, 2);
        }
    }

    protected override void OnRenderStatusStripSizingGrip(ToolStripRenderEventArgs e)
    {
    }

    /// <summary>
    /// Themed overflow chevron (the default draws a light gradient block).
    /// </summary>
    protected override void OnRenderOverflowButtonBackground(ToolStripItemRenderEventArgs e)
    {
        var t = ThemeManager.Current;
        var r = new Rectangle(Point.Empty, e.Item.Size);
        var item = (ToolStripDropDownItem)e.Item;
        if (item.Pressed || item.DropDown.Visible)
        {
            using (var b = new SolidBrush(t.SurfacePressed))
            {
                e.Graphics.FillRectangle(b, r);
            }
        }
        else if (item.Selected)
        {
            using (var b = new SolidBrush(t.MenuHover))
            {
                e.Graphics.FillRectangle(b, r);
            }
        }

        float s = r.Width / 3f;
        Painter.Chevron(e.Graphics, t.TextMuted, new RectangleF(0, r.Height / 2f - s / 2, r.Width, s * 1.4f), s, ArrowDirection.Down, 1.3f);
    }
}
