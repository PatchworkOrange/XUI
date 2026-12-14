using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A user avatar: shows a picture when <see cref="Image"/> is set, otherwise initials derived from <see cref="Text"/>
/// on an auto-coloured background. Supports circle/rounded/square shapes and an optional presence dot.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Text), nameof(Image), nameof(Shape), nameof(Status), nameof(Background), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Text))]
[Description("User avatar: picture or auto-coloured initials, with an optional presence dot.")]
public class XAvatar : XControl
{
    private static readonly Color[] Palette =
    {
        Color.FromArgb(0x4F,0x8A,0xF7), Color.FromArgb(0x7C,0x5C,0xFC), Color.FromArgb(0xE0,0x57,0x9B),
        Color.FromArgb(0xEF,0x6C,0x4B), Color.FromArgb(0xF2,0xA8,0x2E), Color.FromArgb(0x2E,0xB8,0x72),
        Color.FromArgb(0x16,0xB7,0xC7), Color.FromArgb(0x6E,0x8A,0x3A), Color.FromArgb(0xA8,0x55,0x32),
    };

    private Image? _image;
    private AvatarShape _shape = AvatarShape.Circle;
    private AvatarStatus _status = AvatarStatus.None;
    private Color _background = Color.Empty;

    public XAvatar()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(48, 48);

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always)]
    [Category("Appearance"), Localizable(true), Description("Name or initials. First letters of the first and last words are shown when no image is set.")]
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Description("Picture to display. When set, it replaces the initials.")]
    public Image? Image
    {
        get => _image;
        set
        {
            _image = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(AvatarShape.Circle)]
    public AvatarShape Shape
    {
        get => _shape;
        set
        {
            _shape = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(AvatarStatus.None), Description("Presence dot shown at the lower-right.")]
    public AvatarStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Description("Background for the initials. Empty = auto colour derived from the text.")]
    public Color Background
    {
        get => _background;
        set
        {
            _background = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeBackground() => !_background.IsEmpty;

    private void ResetBackground()
    {
        _background = Color.Empty;
        Invalidate();
    }

    private string Initials()
    {
        string t = (Text ?? "").Trim();
        if (t.Length == 0)
        {
            return "";
        }

        string[] parts = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return parts[0].Length == 1 ? parts[0].ToUpperInvariant() : parts[0][..2].ToUpperInvariant();
        }

        return (char.ToUpperInvariant(parts[0][0]).ToString() + char.ToUpperInvariant(parts[^1][0])).ToString();
    }

    private Color AutoColor()
    {
        if (!_background.IsEmpty)
        {
            return _background;
        }

        string t = Text ?? "";
        int h = 0;
        foreach (char c in t)
        {
            h = (h * 31 + c) & 0x7FFFFFFF;
        }

        return t.Length == 0 ? Theme.SurfaceAlt : Palette[h % Palette.Length];
    }

    private float Radius(RectangleF r) => _shape switch
    {
        AvatarShape.Circle => Math.Min(r.Width, r.Height) / 2f,
        AvatarShape.Rounded => S(8f),
        _ => 0f,
    };

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        float side = Math.Min(Width, Height);
        var r = new RectangleF((Width - side) / 2f, (Height - side) / 2f, side, side);
        r.Inflate(-0.5f, -0.5f);
        float radius = Radius(r);

        using (var clip = Painter.RoundRect(r, radius))
        {
            if (_image is not null)
            {
                var save = g.Save();
                g.SetClip(clip);
                var dst = CoverRect(_image.Size, r);
                Painter.DrawImage(g, _image, Rectangle.Round(dst), Enabled);
                g.Restore(save);
            }
            else
            {
                Color back = Enabled ? AutoColor() : Theme.SurfaceAlt;
                Painter.FillShape(g, back, r, radius, CornerShape);
                string ini = Initials();
                if (ini.Length > 0)
                {
                    Color fore = Enabled ? (ColorUtil.Luminance(AutoColor()) > 0.6 ? Color.Black : Color.White) : Theme.TextDisabled;
                    using var f = new Font(Font.FontFamily, Math.Max(8f, side * 0.4f), FontStyle.Bold, GraphicsUnit.Pixel);
                    TextRenderer.DrawText(g, ini, f, Rectangle.Round(r), fore,
                        TextFormatFlags.HorizontalCenter
                            | TextFormatFlags.VerticalCenter
                            | TextFormatFlags.SingleLine
                            | TextFormatFlags.NoPadding);
                }
            }
        }

        if (_status != AvatarStatus.None)
        {
            float d = Math.Max(S(8f), side * 0.26f);
            float sx = r.Right - d;
            float sy = r.Bottom - d;
            Color dotRing = Theme.Window.Or(BackColor);
            using var ring = new SolidBrush(dotRing);
            g.FillEllipse(ring, sx - S(2f), sy - S(2f), d + S(4f), d + S(4f));
            using var dot = new SolidBrush(StatusColor());
            g.FillEllipse(dot, sx, sy, d, d);
        }
    }

    private Color StatusColor() => _status switch
    {
        AvatarStatus.Online => Theme.Success,
        AvatarStatus.Away => Theme.Warning,
        AvatarStatus.Busy => Theme.Danger,
        AvatarStatus.Offline => Theme.TextDisabled,
        _ => Color.Transparent,
    };

    private static RectangleF CoverRect(Size img, RectangleF dst)
    {
        if (img.Width <= 0 || img.Height <= 0)
        {
            return dst;
        }

        float scale = Math.Max(dst.Width / img.Width, dst.Height / img.Height);
        float w = img.Width * scale;
        float h = img.Height * scale;
        return new RectangleF(dst.X + (dst.Width - w) / 2f, dst.Y + (dst.Height - h) / 2f, w, h);
    }
}
