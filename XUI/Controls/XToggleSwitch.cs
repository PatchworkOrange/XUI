using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// On/off switch.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(CheckedChanged)), DefaultProperty(nameof(Checked))]
[Designer("XUI.Design.XCheckControlDesigner, XUI")]
[Description("Animated on/off toggle switch.")]
public class XToggleSwitch : XCheckControlBase
{
    private string _onText = "On";
    private string _offText = "Off";
    private bool _showStateText = true;
    private Color _trackOn;
    private Color _trackOff;
    private Color _thumbOn;
    private Color _thumbOff;

    public XToggleSwitch()
    {
        Text = "";
        BoxSize = 20;
        CheckProgress.Easing = Easing.EaseOutCubic;
    }

    [Category("Appearance"), DefaultValue("On"), Localizable(true)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string OnText
    {
        get => _onText;
        set
        {
            _onText = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("Off"), Localizable(true)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string OffText
    {
        get => _offText;
        set
        {
            _offText = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Shows OnText/OffText when Text is empty.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool ShowStateText
    {
        get => _showStateText;
        set
        {
            _showStateText = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TrackOnColor
    {
        get => _trackOn;
        set
        {
            _trackOn = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TrackOffColor
    {
        get => _trackOff;
        set
        {
            _trackOff = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color ThumbOnColor
    {
        get => _thumbOn;
        set
        {
            _thumbOn = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color ThumbOffColor
    {
        get => _thumbOff;
        set
        {
            _thumbOff = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeTrackOnColor() => !_trackOn.IsEmpty;
    private bool ShouldSerializeTrackOffColor() => !_trackOff.IsEmpty;
    private bool ShouldSerializeThumbOnColor() => !_thumbOn.IsEmpty;
    private bool ShouldSerializeThumbOffColor() => !_thumbOff.IsEmpty;
    private void ResetTrackOnColor() => TrackOnColor = Color.Empty;
    private void ResetTrackOffColor() => TrackOffColor = Color.Empty;
    private void ResetThumbOnColor() => ThumbOnColor = Color.Empty;
    private void ResetThumbOffColor() => ThumbOffColor = Color.Empty;

    private string DisplayText => !string.IsNullOrEmpty(Text) ? Text : _showStateText ? (Checked ? _onText : _offText) : "";

    public override Size GetPreferredSize(Size proposedSize)
    {
        int h = S(BoxSize);
        int w = h * 2;
        var txt = !string.IsNullOrEmpty(Text) ? Text : _showStateText ? (_onText.Length >= _offText.Length ? _onText : _offText) : "";
        var ts = TextRenderer.MeasureText(txt, Font, Size.Empty, TextFormatFlags.SingleLine);
        return new Size(
            w + (txt.Length > 0 ? S(TextSpacing) + ts.Width : 0) + Padding.Horizontal + 2,
            Math.Max(h, ts.Height) + Padding.Vertical + S(4));
    }

    protected override void OnClick(EventArgs e)
    {
        Checked = !Checked;
        base.OnClick(e);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        float p = Math.Clamp(CheckProgress.Value, 0, 1);
        float hv = HoverProgress.Value;
        int h = S(BoxSize);
        int w = h * 2;
        var c = Rectangle.FromLTRB(Padding.Left, Padding.Top, Width - Padding.Right, Height - Padding.Bottom);
        int x = CheckAlign == CheckPosition.Left ? c.Left + 1 : c.Right - w - 1;
        var track = new RectangleF(x, c.Top + (c.Height - h) / 2f, w, h);

        var on = Enabled ? _trackOn.Or(CheckedFill) : t.TextDisabled;
        var off = _trackOff.Or(BoxFill(State, hv));
        Painter.FillShape(g, ColorUtil.Blend(off, on, p), track, h / 2f, CornerShape);
        if (p < 1)
        {
            Painter.DrawShape(g, ColorUtil.WithAlpha(BoxBorder(State, hv), (int)(255 * (1 - p))), S(1.2f), track, h / 2f, CornerShape);
        }

        float knob = h * (0.55f + 0.1f * hv) + (IsPressed ? S(3f) : 0);
        float minX = track.X + h / 2f;
        float maxX = track.Right - h / 2f;
        float cx = minX + (maxX - minX) * p;
        var thumbColor = ColorUtil.Blend(_thumbOff.Or(BoxBorder(State, hv)), _thumbOn.Or(MarkColor), p);
        var kr = new RectangleF(cx - knob / 2, track.Y + (h - h * (0.55f + 0.1f * hv)) / 2, knob, h * (0.55f + 0.1f * hv));
        Painter.FillShape(g, thumbColor, kr, kr.Height / 2, CornerShape);

        var text = DisplayText;
        if (text.Length == 0)
        {
            return;
        }

        var tr = CheckAlign == CheckPosition.Left
            ? Rectangle.FromLTRB(x + w + S(TextSpacing), c.Top, c.Right, c.Bottom)
            : Rectangle.FromLTRB(c.Left, c.Top, x - S(TextSpacing), c.Bottom);
        TextRenderer.DrawText(g, text, Font, tr, Enabled ? ForeColor.Or(t.Text) : t.TextDisabled,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}
