using System.ComponentModel;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A classic flat, themed group box: a thin rounded border around its contents with the caption set into the top edge
/// of the border (the familiar Delphi-style look), as opposed to <see cref="XGroupBox"/>'s header bar. It hosts
/// child controls and follows the active theme. Inherits the panel's border, corner radius and fill.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Text))]
[Description("Classic flat themed group box: a bordered frame with the caption notched into the top edge.")]
public class XFlatGroupBox : XPanel
{
    private Color _captionColor;
    private Font? _captionFont;

    public XFlatGroupBox()
    {
        Text = "Group";
        Padding = new Padding(10);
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
            PerformLayout();
        }
    }

    [Category("Appearance"), Description("Caption text color. Empty = theme text color.")]
    public Color CaptionColor
    {
        get => _captionColor;
        set
        {
            _captionColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeCaptionColor() => !_captionColor.IsEmpty;
    private void ResetCaptionColor() => CaptionColor = Color.Empty;

    [Category("Appearance"), DefaultValue(null), Description("Caption font. Empty = control font (bold).")]
    public Font? CaptionFont
    {
        get => _captionFont;
        set
        {
            _captionFont = value;
            Invalidate();
            PerformLayout();
        }
    }

    private Font CapFont => _captionFont ?? new Font(Font, FontStyle.Bold);
    private int CaptionHeight => string.IsNullOrEmpty(Text) ? 0 : Font.Height + S(2);

    public override Rectangle DisplayRectangle
    {
        get
        {
            var r = base.DisplayRectangle;
            int top = CaptionHeight;
            return new Rectangle(r.X, r.Y + top, r.Width, Math.Max(0, r.Height - top));
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (string.IsNullOrEmpty(Text))
        {
            return;
        }

        var g = e.Graphics;
        var t = ThemeManager.Current;
        var font = CapFont;
        var size = TextRenderer.MeasureText(g, Text, font);
        int tx = S(12);
        int pad = S(4);
        int capH = CaptionHeight;
        // erase the top border behind the caption so the text "notches" into the frame
        using (var bg = new SolidBrush(EffectiveFill))
        {
            g.FillRectangle(bg, tx - pad, 0, size.Width + pad * 2, capH);
        }

        TextRenderer.DrawText(g, Text, font, new Point(tx, Math.Max(0, (capH - size.Height) / 2)),
            _captionColor.Or(t.Text), TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        if (_captionFont == null)
        {
            font.Dispose();
        }
    }
}
