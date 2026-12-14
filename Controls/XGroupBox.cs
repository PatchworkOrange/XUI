using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XPanelDesigner))]
[Description("Themed group box with a styled header.")]
public class XGroupBox : XPanel
{
    private int _headerHeight = 30;
    private GroupHeaderStyle _headerStyle = GroupHeaderStyle.Line;
    private Color _headerBack;
    private Color _headerFore;
    private Color _accentLine;
    private Font? _headerFont;
    private bool _showAccent;

    public XGroupBox()
    {
        Text = "Group";
    }

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Category("Appearance"), Localizable(true)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            Invalidate();
        }
    }

    [Category("Header"), DefaultValue(30)]
    public int HeaderHeight
    {
        get => _headerHeight;
        set
        {
            _headerHeight = Math.Max(0, value);
            PerformLayout();
            Invalidate();
        }
    }

    [Category("Header"), DefaultValue(GroupHeaderStyle.Line)]
    public GroupHeaderStyle HeaderStyle
    {
        get => _headerStyle;
        set
        {
            _headerStyle = value;
            Invalidate();
        }
    }

    [Category("Header"), DefaultValue(false), Description("Draws an accent stripe at the left of the header.")]
    public bool ShowAccentStripe
    {
        get => _showAccent;
        set
        {
            _showAccent = value;
            Invalidate();
        }
    }

    [Category("Header")]
    public Color HeaderBackColor
    {
        get => _headerBack;
        set
        {
            _headerBack = value;
            Invalidate();
        }
    }

    [Category("Header")]
    public Color HeaderForeColor
    {
        get => _headerFore;
        set
        {
            _headerFore = value;
            Invalidate();
        }
    }

    [Category("Header")]
    public Color AccentStripeColor
    {
        get => _accentLine;
        set
        {
            _accentLine = value;
            Invalidate();
        }
    }

    [Category("Header"), DefaultValue(null)]
    public Font? HeaderFont
    {
        get => _headerFont;
        set
        {
            _headerFont = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeHeaderBackColor() => !_headerBack.IsEmpty;
    private bool ShouldSerializeHeaderForeColor() => !_headerFore.IsEmpty;
    private bool ShouldSerializeAccentStripeColor() => !_accentLine.IsEmpty;
    private void ResetHeaderBackColor() => HeaderBackColor = Color.Empty;
    private void ResetHeaderForeColor() => HeaderForeColor = Color.Empty;
    private void ResetAccentStripeColor() => AccentStripeColor = Color.Empty;

    public override Rectangle DisplayRectangle
    {
        get
        {
            var r = base.DisplayRectangle;
            int h = S(_headerHeight);
            return new Rectangle(r.X, r.Y + h, r.Width, Math.Max(0, r.Height - h));
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var t = ThemeManager.Current;
        int h = S(_headerHeight);
        if (h == 0)
        {
            return;
        }

        var hr = new Rectangle(0, 0, Width, h);
        float radius = S((float)CornerRadius);
        if (_headerStyle == GroupHeaderStyle.Filled)
        {
            var state = g.Save();
            using var clip = ShapePath.Create(new RectangleF(0, 0, Width, Height), radius, CornerShape);
            g.SetClip(clip);
            using (var b = new SolidBrush(_headerBack.Or(t.SurfaceAlt)))
            {
                g.FillRectangle(b, hr);
            }

            g.Restore(state);
        }

        if (_headerStyle != GroupHeaderStyle.TextOnly)
        {
            using var p = new Pen(BorderColor.Or(t.Border));
            g.DrawLine(p, S(1), h - 1, Width - S(1), h - 1);
        }

        int x = S(12);
        if (_showAccent)
        {
            Painter.FillShape(g, _accentLine.Or(t.Accent), new RectangleF(S(8f), h * 0.25f, S(3f), h * 0.5f), S(1.5f), CornerShape.Rounded);
            x += S(6);
        }

        var font = _headerFont ?? new Font(Font, FontStyle.Bold);
        TextRenderer.DrawText(g, Text, font, Rectangle.FromLTRB(x, 0, Width - S(8), h), _headerFore.Or(t.Text),
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        if (_headerFont == null)
        {
            font.Dispose();
        }
    }
}
