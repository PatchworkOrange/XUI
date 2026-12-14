using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace XUI.Controls;

/// <summary>
/// An HSV color picker: an outer hue ring plus an inner saturation/value square. Fully themed, timer-free, and
/// reusable anywhere a color needs to be chosen (paint tools, property editors, theming). Raises
/// <see cref="ColorChanged"/> as the user drags.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Color), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Color)), DefaultEvent(nameof(ColorChanged))]
[Description("HSV color wheel: hue ring + saturation/value square.")]
public partial class XColorWheel : XControl
{
    private float _hue;         // 0..360
    private float _sat = 1f;    // 0..1
    private float _val = 1f;    // 0..1
    private Bitmap? _svCache;
    private float _svCacheHue = -1;
    private int _svCacheSize = -1;
    private Drag _drag;

    public XColorWheel()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        Size = new Size(220, 220);
    }

    protected override Size DefaultSize => new(220, 220);

    public event EventHandler? ColorChanged;

    [Category("Appearance"), Description("The currently selected color.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Color Color
    {
        get => FromHsv(_hue, _sat, _val);
        set
        {
            ToHsv(value, out _hue, out _sat, out _val);
            InvalidateSv();
            Invalidate();
            ColorChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Browsable(false)]
    public float Hue => _hue;

    [Browsable(false)]
    public float Saturation => _sat;

    [Browsable(false)]
    public float Value => _val;

    private int RingThickness => S(22);

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int size = Math.Min(Width, Height);
        var center = new PointF(size / 2f, size / 2f);
        float outer = size / 2f - S(2);
        float inner = outer - RingThickness;

        // hue ring (drawn as colored wedges)
        using (var clip = new GraphicsPath())
        {
            clip.AddEllipse(center.X - outer, center.Y - outer, outer * 2, outer * 2);
            clip.AddEllipse(center.X - inner, center.Y - inner, inner * 2, inner * 2);
            var old = g.Clip;
            g.SetClip(clip);
            for (int a = 0; a < 360; a += 2)
            {
                using var b = new SolidBrush(FromHsv(a, 1f, 1f));
                g.FillPie(b, center.X - outer, center.Y - outer, outer * 2, outer * 2, a - 90, 2.5f);
            }

            g.Clip = old;
        }

        // hue marker
        double rad = (_hue - 90) * Math.PI / 180.0;
        float mr = (outer + inner) / 2f;
        var hp = new PointF(center.X + (float)Math.Cos(rad) * mr, center.Y + (float)Math.Sin(rad) * mr);
        using (var pen = new Pen(Color.GetBrightness() > 0.5 ? System.Drawing.Color.Black : System.Drawing.Color.White, S(2)))
        {
            g.DrawEllipse(pen, hp.X - S(7), hp.Y - S(7), S(14), S(14));
        }

        // inner SV square
        float sq = inner * 1.414f - S(6); // inscribed square side
        var sr = new RectangleF(center.X - sq / 2, center.Y - sq / 2, sq, sq);
        EnsureSv((int)sq);
        if (_svCache != null)
        {
            g.DrawImage(_svCache, sr);
        }

        using (var pen = new Pen(Theme.Border))
        {
            g.DrawRectangle(pen, sr.X, sr.Y, sr.Width, sr.Height);
        }

        // SV marker
        var mp = new PointF(sr.X + _sat * sr.Width, sr.Y + (1 - _val) * sr.Height);
        using (var pen = new Pen(_val > 0.5 ? System.Drawing.Color.Black : System.Drawing.Color.White, S(2)))
        {
            g.DrawEllipse(pen, mp.X - S(5), mp.Y - S(5), S(10), S(10));
        }
    }

    private void EnsureSv(int size)
    {
        if (size <= 0)
        {
            return;
        }

        if (_svCache != null && _svCacheHue == _hue && _svCacheSize == size)
        {
            return;
        }

        _svCache?.Dispose();
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        unsafe
        {
            byte* scan0 = (byte*)data.Scan0;
            for (int y = 0; y < size; y++)
            {
                float v = 1f - y / (float)(size - 1);
                byte* row = scan0 + y * data.Stride;
                for (int x = 0; x < size; x++)
                {
                    float s = x / (float)(size - 1);
                    var c = FromHsv(_hue, s, v);
                    int i = x * 4;
                    row[i] = c.B;
                    row[i + 1] = c.G;
                    row[i + 2] = c.R;
                    row[i + 3] = 255;
                }
            }
        }

        bmp.UnlockBits(data);
        _svCache = bmp;
        _svCacheHue = _hue;
        _svCacheSize = size;
    }

    private void InvalidateSv()
    {
        _svCacheHue = -1;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        int size = Math.Min(Width, Height);
        var center = new PointF(size / 2f, size / 2f);
        float outer = size / 2f - S(2);
        float inner = outer - RingThickness;
        float dist = (float)Math.Sqrt(Math.Pow(e.X - center.X, 2) + Math.Pow(e.Y - center.Y, 2));
        if (dist <= outer + S(4) && dist >= inner - S(4))
        {
            _drag = Drag.Ring;
            SetHue(e.Location, center);
        }
        else
        {
            _drag = Drag.Square;
            SetSv(e.Location, center, inner);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag == Drag.None)
        {
            return;
        }

        int size = Math.Min(Width, Height);
        var center = new PointF(size / 2f, size / 2f);
        float outer = size / 2f - S(2);
        float inner = outer - RingThickness;
        if (_drag == Drag.Ring)
        {
            SetHue(e.Location, center);
        }
        else
        {
            SetSv(e.Location, center, inner);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _drag = Drag.None;
    }

    private void SetHue(Point p, PointF center)
    {
        double ang = Math.Atan2(p.Y - center.Y, p.X - center.X) * 180.0 / Math.PI + 90;
        _hue = (float)((ang % 360 + 360) % 360);
        InvalidateSv();
        Invalidate();
        ColorChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SetSv(Point p, PointF center, float inner)
    {
        float sq = inner * 1.414f - S(6);
        var sr = new RectangleF(center.X - sq / 2, center.Y - sq / 2, sq, sq);
        _sat = Math.Clamp((p.X - sr.X) / sr.Width, 0, 1);
        _val = Math.Clamp(1 - (p.Y - sr.Y) / sr.Height, 0, 1);
        Invalidate();
        ColorChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _svCache?.Dispose();
        }

        base.Dispose(disposing);
    }

    // ── HSV helpers ──
    internal static Color FromHsv(float h, float s, float v)
    {
        h = (h % 360 + 360) % 360;
        float c = v * s;
        float x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        float m = v - c;
        float r = 0;
        float g = 0;
        float b = 0;
        switch ((int)(h / 60))
        {
            case 0:
                r = c;
                g = x;
                break;
            case 1:
                r = x;
                g = c;
                break;
            case 2:
                g = c;
                b = x;
                break;
            case 3:
                g = x;
                b = c;
                break;
            case 4:
                r = x;
                b = c;
                break;
            default:
                r = c;
                b = x;
                break;
        }

        return Color.FromArgb(255, (int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
    }

    internal static void ToHsv(Color color, out float h, out float s, out float v)
    {
        float r = color.R / 255f;
        float g = color.G / 255f;
        float b = color.B / 255f;
        float max = Math.Max(r, Math.Max(g, b));
        float min = Math.Min(r, Math.Min(g, b));
        float d = max - min;
        v = max;
        s = max <= 0 ? 0 : d / max;
        if (d <= 0)
        {
            h = 0;
            return;
        }

        if (max == r)
        {
            h = 60 * (((g - b) / d) % 6);
        }
        else if (max == g)
        {
            h = 60 * ((b - r) / d + 2);
        }
        else
        {
            h = 60 * ((r - g) / d + 4);
        }

        h = (h % 360 + 360) % 360;
    }
}
