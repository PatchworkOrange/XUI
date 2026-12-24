using System.ComponentModel;
using XUI.Theming;

namespace XUI.Controls;

[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Text), nameof(Orientation), nameof(LineThickness), nameof(LineColor))]
[Description("Divider line with optional centered caption.")]
public class XSeparator : XControl
{
    private Orientation _orientation = Orientation.Horizontal;
    private int _thickness = 1;
    private Color _color;

    public XSeparator()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }

    protected override Size DefaultSize => new(200, 16);

    [Category("Appearance"), DefaultValue(Orientation.Horizontal)]
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            _orientation = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(1)]
    public int LineThickness
    {
        get => _thickness;
        set
        {
            _thickness = Math.Max(1, value);
            Invalidate();
        }
    }

    [Category("Appearance")]
    public Color LineColor
    {
        get => _color;
        set
        {
            _color = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeLineColor() => !_color.IsEmpty;
    private void ResetLineColor() => LineColor = Color.Empty;

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible), Localizable(true)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set => base.Text = value;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var c = _color.Or(Theme.Border);
        float th = S((float)_thickness);
        using var pen = new Pen(c, th);
        if (_orientation == Orientation.Vertical)
        {
            g.DrawLine(pen, Width / 2f, 0, Width / 2f, Height);
            return;
        }

        float y = Height / 2f;
        if (string.IsNullOrEmpty(Text))
        {
            g.DrawLine(pen, 0, y, Width, y);
            return;
        }

        var ts = TextRenderer.MeasureText(g, Text, Font);
        int tx = (Width - ts.Width) / 2;
        g.DrawLine(pen, 0, y, tx - S(6), y);
        g.DrawLine(pen, tx + ts.Width + S(6), y, Width, y);
        TextRenderer.DrawText(g, Text, Font, new Point(tx, (Height - ts.Height) / 2), Theme.TextMuted);
    }
}
