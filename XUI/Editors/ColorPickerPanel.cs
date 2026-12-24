using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Editors;

/// <summary>
/// The color picker drop-down content.
/// </summary>
internal sealed class ColorPickerPanel : XControl
{
    private static readonly string[] ThemeBase = [
        "FFFFFF",
        "000000",
        "E7E6E6",
        "44546A",
        "4472C4",
        "ED7D31",
        "A5A5A5",
        "FFC000",
        "5B9BD5",
        "70AD47"];
    private static readonly string[] Standard = [
        "C00000",
        "FF0000",
        "FFC000",
        "FFFF00",
        "92D050",
        "00B050",
        "00B0F0",
        "0070C0",
        "002060",
        "7030A0"];
    private static readonly float[] Shades = [0.8f, 0.6f, 0.4f, -0.25f, -0.5f];

    private readonly bool _alpha;
    private readonly bool _allowEmpty;
    private float _h;
    private float _s;
    private float _v;
    private int _a;
    private readonly List<(Rectangle Bounds, Color Color)> _swatches = [];
    private Rectangle _svRect;
    private Rectangle _hueRect;
    private Rectangle _alphaRect;
    private Rectangle _previewRect;
    private Rectangle _noneRect;
    private Bitmap? _svBitmap;
    private float _svHue = -1;
    private int _drag; // 0 none, 1 sv, 2 hue, 3 alpha
    private int _hot = -1;
    private readonly XTextBox _hex;
    private readonly XButton _ok;
    private readonly Color _original;

    public event EventHandler<ColorPickedEventArgs>? Picked;

    public ColorPickerPanel(Color color, bool alpha, bool allowEmpty)
    {
        _alpha = alpha;
        _allowEmpty = allowEmpty;
        _original = color;
        var c = color.IsEmpty ? Color.White : color;
        (_h, _s, _v) = ToHsv(c);
        _a = c.A;
        AnimationDuration = 0;
        Size = new Size(S(282), S(alpha ? 486 : 462));
        _hex = new XTextBox();
        _ok = new XButton
        {
            Text = "OK",
            Style = ButtonStyle.Primary
        };
        _hex.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                ApplyHex();
                Picked?.Invoke(this, new ColorPickedEventArgs(Current, true));
                e.SuppressKeyPress = true;
            }
        };
        _hex.LostFocus += (_, _) => ApplyHex();
        _ok.Click += (_, _) =>
        {
            ApplyHex();
            Picked?.Invoke(this, new ColorPickedEventArgs(Current, true));
        };
        Controls.Add(_hex);
        Controls.Add(_ok);
        DoLayout();
        SyncHex();
    }

    private Color Current => FromHsv(_h, _s, _v, _alpha ? _a : 255);

    private void ApplyHex()
    {
        if (XColorPicker.TryParse(_hex.Text, out var c))
        {
            (_h, _s, _v) = ToHsv(c);
            _a = _alpha ? c.A : 255;
            Invalidate();
        }

        SyncHex();
    }

    private void SyncHex() => _hex.Text = XColorPicker.ToText(Current, _alpha, false);

    private void DoLayout()
    {
        _swatches.Clear();
        int pad = S(10);
        int cell = S(22);
        int gap = S(4);
        int y = pad + S(18);
        Color Hex(string h) => ColorUtil.Hex(h);
        for (int col = 0; col < 10; col++)
        {
            var b = Hex(ThemeBase[col]);
            _swatches.Add((new Rectangle(pad + col * (cell + gap), y, cell, cell), b));
            for (int r = 0; r < Shades.Length; r++)
            {
                float s = Shades[r];
                var sc = s > 0 ? ColorUtil.Lighten(b, s) : ColorUtil.Darken(b, -s);
                _swatches.Add((new Rectangle(pad + col * (cell + gap), y + cell + S(6) + r * (cell - S(4)), cell, cell - S(4)), sc));
            }
        }

        y += cell + S(6) + Shades.Length * (cell - S(4)) + S(24);
        for (int col = 0; col < 10; col++)
        {
            _swatches.Add((new Rectangle(pad + col * (cell + gap), y, cell, cell), Hex(Standard[col])));
        }

        y += cell;
        if (XColorPicker.Recent.Count > 0)
        {
            y += S(22);
            for (int i = 0; i < Math.Min(10, XColorPicker.Recent.Count); i++)
            {
                _swatches.Add((new Rectangle(pad + i * (cell + gap), y, cell, cell), XColorPicker.Recent[i]));
            }

            y += cell;
        }

        _noneRect = _allowEmpty ? new Rectangle(Width - pad - S(80), pad - S(2), S(80), S(18)) : Rectangle.Empty;
        y += S(26);
        _svRect = new Rectangle(pad, y, Width - pad * 2 - S(30), S(110));
        _hueRect = new Rectangle(_svRect.Right + S(10), y, S(20), _svRect.Height);
        y = _svRect.Bottom + S(8);
        if (_alpha)
        {
            _alphaRect = new Rectangle(pad, y, _svRect.Width, S(16));
            y += S(24);
        }

        _previewRect = new Rectangle(pad, y, S(44), S(30));
        _hex.SetBounds(_previewRect.Right + S(8), y - S(1), S(120), S(32));
        _ok.SetBounds(Width - pad - S(70), y - S(1), S(70), S(32));
        Height = y + S(32) + pad; // size to content
    }

    internal static void PaintSwatch(Graphics g, Rectangle r, Color c, float radius, XTheme t, CornerShape shape = XUI.Theming.ThemeManager.DefaultShape)
    {
        if (c.IsEmpty)
        {
            Painter.FillShape(g, t.Surface, r, radius, shape);
            using var p = new Pen(t.Danger, 1.5f);
            g.DrawLine(p, r.Left + 2, r.Bottom - 2, r.Right - 2, r.Top + 2);
        }
        else
        {
            if (c.A < 255)
            {
                var state = g.Save();
                using var clip = Painter.RoundRect(r, radius);
                g.SetClip(clip);
                int s = Math.Max(3, r.Width / 4);
                for (int y = r.Top; y < r.Bottom; y += s)
                {
                    for (int x = r.Left; x < r.Right; x += s)
                    {
                        using (var b = new SolidBrush(((x - r.Left) / s + (y - r.Top) / s) % 2 == 0 ? Color.White : Color.LightGray))
                        {
                            g.FillRectangle(b, x, y, s, s);
                        }
                    }
                }

                g.Restore(state);
            }

            Painter.FillShape(g, c, r, radius, shape);
        }

        Painter.DrawShape(g, ColorUtil.WithAlpha(t.Text, 60), 1f, r, radius, shape);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.MenuBack))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        using (var p = new Pen(t.MenuBorder))
        {
            g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        int pad = S(10);
        void Label(string s, int y) => TextRenderer.DrawText(g, s, Font, new Point(pad, y), t.TextMuted, TextFormatFlags.NoPadding);
        Label("Theme Colors", pad - S(2));
        Label("Standard Colors", _swatches[60].Bounds.Top - S(18));
        if (_swatches.Count > 70)
        {
            Label("Recent Colors", _swatches[70].Bounds.Top - S(18));
        }

        Label("Custom", _svRect.Top - S(16));
        if (!_noneRect.IsEmpty)
        {
            TextRenderer.DrawText(
                g,
                "No color",
                Font,
                _noneRect,
                _hot == -2 ? t.Accent : t.Text,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        for (int i = 0; i < _swatches.Count; i++)
        {
            var (r, c) = _swatches[i];
            PaintSwatch(g, r, c, S(2f), t, CornerShape);
            if (i == _hot)
            {
                Painter.DrawShape(g, t.Accent, S(2f), Rectangle.Inflate(r, S(2), S(2)), S(3f), CornerShape);
            }
            else if (c.ToArgb() == _original.ToArgb() && !_original.IsEmpty)
            {
                Painter.DrawShape(g, t.Text, S(1.5f), Rectangle.Inflate(r, S(1), S(1)), S(3f), CornerShape);
            }
        }

        // SV square
        if (_svBitmap == null || _svHue != _h || _svBitmap.Width != _svRect.Width)
        {
            _svBitmap?.Dispose();
            _svBitmap = RenderSv(_svRect.Size, _h);
            _svHue = _h;
        }

        g.DrawImage(_svBitmap, _svRect);
        float sx = _svRect.Left + _s * _svRect.Width;
        float sy = _svRect.Top + (1 - _v) * _svRect.Height;
        using (var ring = new Pen(_v > 0.5f && _s < 0.5f ? Color.Black : Color.White, S(2f)))
        {
            g.DrawEllipse(ring, sx - S(6f), sy - S(6f), S(12f), S(12f));
        }

        // hue bar
        using (var hb = new LinearGradientBrush(_hueRect, Color.Red, Color.Red, 90f))
        {
            var blend = new ColorBlend
            {
                Colors = [
                    FromHsv(0, 1, 1),
                    FromHsv(60, 1, 1),
                    FromHsv(120, 1, 1),
                    FromHsv(180, 1, 1),
                    FromHsv(240, 1, 1),
                    FromHsv(300, 1, 1),
                    FromHsv(360, 1, 1)],
                Positions = [0, 1 / 6f, 2 / 6f, 3 / 6f, 4 / 6f, 5 / 6f, 1],
            };
            hb.InterpolationColors = blend;
            g.FillRectangle(hb, _hueRect);
        }

        float hy = _hueRect.Top + _h / 360f * _hueRect.Height;
        using (var hp = new Pen(t.Text, S(2f)))
        {
            g.DrawRectangle(hp, _hueRect.Left - S(2), hy - S(2), _hueRect.Width + S(4), S(4));
        }

        if (_alpha)
        {
            PaintSwatch(g, _alphaRect, Color.FromArgb(0, 255, 255, 255), 0, t, CornerShape);
            using (var ab = new LinearGradientBrush(_alphaRect, Color.FromArgb(0, Current), Color.FromArgb(255, Current), 0f))
            {
                g.FillRectangle(ab, _alphaRect);
            }

            float ax = _alphaRect.Left + _a / 255f * _alphaRect.Width;
            using var ap = new Pen(t.Text, S(2f));
            g.DrawRectangle(ap, ax - S(2), _alphaRect.Top - S(2), S(4), _alphaRect.Height + S(4));
        }

        // preview: old | new
        var half = _previewRect with
        {
            Width = _previewRect.Width / 2
        };
        PaintSwatch(g, half, _original, 0, t, CornerShape);
        PaintSwatch(g, half with
        {
            X = half.Right
        }, Current, 0, t, CornerShape);
    }

    private static Bitmap RenderSv(Size size, float hue)
    {
        var bmp = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height), PixelFormat.Format32bppArgb);
        var bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        unsafe
        {
            for (int y = 0; y < bmp.Height; y++)
            {
                uint* row = (uint*)((byte*)bd.Scan0 + y * bd.Stride);
                float v = 1 - y / (float)Math.Max(1, bmp.Height - 1);
                for (int x = 0; x < bmp.Width; x++)
                {
                    row[x] = (uint)FromHsv(hue, x / (float)Math.Max(1, bmp.Width - 1), v).ToArgb();
                }
            }
        }

        bmp.UnlockBits(bd);
        return bmp;
    }

    private void Drag(Point p)
    {
        switch (_drag)
        {
            case 1:
                _s = Math.Clamp((p.X - _svRect.Left) / (float)_svRect.Width, 0, 1);
                _v = 1 - Math.Clamp((p.Y - _svRect.Top) / (float)_svRect.Height, 0, 1);
                break;
            case 2:
                _h = Math.Clamp((p.Y - _hueRect.Top) / (float)_hueRect.Height, 0, 1) * 360f;
                break;
            case 3:
                _a = (int)Math.Round(Math.Clamp((p.X - _alphaRect.Left) / (float)_alphaRect.Width, 0, 1) * 255);
                break;
        }

        SyncHex();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_noneRect.Contains(e.Location))
        {
            Picked?.Invoke(this, new ColorPickedEventArgs(Color.Empty, true));
            return;
        }

        int sw = _swatches.FindIndex(s => s.Bounds.Contains(e.Location));
        if (sw >= 0)
        {
            var c = _swatches[sw].Color;
            Picked?.Invoke(this, new ColorPickedEventArgs(_alpha ? c : Color.FromArgb(255, c), true));
            return;
        }

        _drag = _svRect.Contains(e.Location)
            ? 1
            : Rectangle.Inflate(_hueRect, S(4), 0).Contains(e.Location)
                ? 2
                : _alpha && Rectangle.Inflate(_alphaRect, 0, S(4)).Contains(e.Location) ? 3 : 0;
        if (_drag != 0)
        {
            Capture = true;
            Drag(e.Location);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag != 0)
        {
            Drag(e.Location);
            return;
        }

        int hot = _noneRect.Contains(e.Location) ? -2 : _swatches.FindIndex(s => s.Bounds.Contains(e.Location));
        Cursor = hot != -1 || _svRect.Contains(e.Location) || _hueRect.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
        if (hot != _hot)
        {
            _hot = hot;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _drag = 0;
        Capture = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _svBitmap?.Dispose();
        }

        base.Dispose(disposing);
    }

    internal static (float h, float s, float v) ToHsv(Color c)
    {
        float r = c.R / 255f;
        float g = c.G / 255f;
        float b = c.B / 255f;
        float max = Math.Max(r, Math.Max(g, b));
        float min = Math.Min(r, Math.Min(g, b));
        float d = max - min;
        float h = d == 0 ? 0 : max == r ? 60 * (((g - b) / d) % 6) : max == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4);
        if (h < 0)
        {
            h += 360;
        }

        return (h, max == 0 ? 0 : d / max, max);
    }

    internal static Color FromHsv(float h, float s, float v, int a = 255)
    {
        h = ((h % 360) + 360) % 360;
        float c = v * s;
        float x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        float m = v - c;
        var (r, g, b) = h switch
        {
            < 60 => (c, x, 0f),
            < 120 => (x, c, 0f),
            < 180 => (0f, c, x),
            < 240 => (0f, x, c),
            < 300 => (x, 0f, c),
            _ => (c, 0f, x),
        };
        return Color.FromArgb(a, (int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
    }
}
