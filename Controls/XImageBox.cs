using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using XUI.Drawing;
using XUI.Imaging;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Image viewer: every format XImageLoader decodes (incl. WebP/HEIC/AVIF/TGA/QOI), correct alpha on a
/// checkerboard, fit/fill/zoom/tile, wheel-zoom at the cursor, drag to pan, pixel grid at high zoom,
/// animated GIF playback (no timers), multi-page TIFF / multi-size ICO frames, rotate/flip, file drop,
/// copy and save.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Image)), DefaultEvent(nameof(ImageChanged))]
[Designer(typeof(XUI.Design.XImageBoxDesigner))]
[Docking(DockingBehavior.Ask)]
[Description("Image viewer with alpha checkerboard, zoom/pan, animation and every common image format.")]
public class XImageBox : XControl
{
    private Image? _image;
    private XImageFile? _file;
    private bool _ownsImage;
    private int _frameIndex;
    private ImageBoxSizeMode _sizeMode = ImageBoxSizeMode.Zoom;
    private ImageBoxBackground _background = ImageBoxBackground.Checkerboard;
    private ImageInterpolation _interpolation = ImageInterpolation.Auto;
    private float _zoom = 1f;
    private float _minZoom = 0.02f;
    private float _maxZoom = 64f;
    private PointF _pan;
    private bool _allowZoom = true;
    private bool _allowPan = true;
    private bool _fitUpscale;
    private bool _showPixelGrid = true;
    private bool _animate = true;
    private bool _allowDrop = true;
    private bool _showInfo;
    private int _borderWidth;
    private int _checkerSize = 8;
    private Color _checker1;
    private Color _checker2;
    private Color _solid;
    private Color _border;
    private Color _gridColor;
    private string _placeholder = "No image";

    private int[]? _delays;
    private long _animStart;
    private int _animFrame = -1;
    private Point _dragStart;
    private PointF _panStart;
    private bool _panning;
    private TextureBrush? _checkerBrush;

    public XImageBox()
    {
        SetStyle(ControlStyles.Selectable, true);
        base.AllowDrop = true;
    }

    protected override Size DefaultSize => new(320, 240);

    public event EventHandler? ImageChanged;
    public event EventHandler? ZoomChanged;

    /// <summary>
    /// Raised when a dropped/loaded file fails to decode.
    /// </summary>
    public event EventHandler<ThreadExceptionEventArgs>? LoadFailed;

    #region Properties

    [Category("Appearance"), DefaultValue(null), Description("The image to show. Animated GIFs play automatically.")]
    public Image? Image
    {
        get => _image;
        set => SetImage(value, null, owns: false);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XImageFile? ImageFile => _file;

    [Browsable(false)]
    public string? FileName
 { get; private set; }

    [Category("Behavior"), DefaultValue(ImageBoxSizeMode.Zoom)]
    public ImageBoxSizeMode SizeMode
    {
        get => _sizeMode;
        set
        {
            _sizeMode = value;
            _pan = PointF.Empty;
            Invalidate();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Appearance"), DefaultValue(ImageBoxBackground.Checkerboard), Description("Background drawn behind transparent pixels.")]
    public ImageBoxBackground BackgroundStyle
    {
        get => _background;
        set
        {
            _background = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(ImageInterpolation.Auto), Description("Auto = smooth when shrinking, crisp pixels when zoomed in 3x or more.")]
    public ImageInterpolation Interpolation
    {
        get => _interpolation;
        set
        {
            _interpolation = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(1f), Description("Zoom factor in Custom mode (1 = 100%).")]
    public float ZoomFactor
    {
        get => _sizeMode == ImageBoxSizeMode.Custom ? _zoom : EffectiveScale().X;
        set
        {
            _zoom = Math.Clamp(value, _minZoom, _maxZoom);
            _sizeMode = ImageBoxSizeMode.Custom;
            ClampPan();
            Invalidate();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Behavior"), DefaultValue(0.02f)]
    public float MinZoom
    {
        get => _minZoom;
        set => _minZoom = Math.Max(0.001f, value);
    }

    [Category("Behavior"), DefaultValue(64f)]
    public float MaxZoom
    {
        get => _maxZoom;
        set => _maxZoom = Math.Max(_minZoom, value);
    }

    [Category("Behavior"), DefaultValue(true), Description("Ctrl/plain mouse wheel zooms at the cursor; double-click toggles fit / 100%.")]
    public bool AllowZoom
    {
        get => _allowZoom;
        set => _allowZoom = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("Drag to pan when the image is larger than the view.")]
    public bool AllowPan
    {
        get => _allowPan;
        set => _allowPan = value;
    }

    [Category("Behavior"), DefaultValue(false), Description("In Zoom mode, enlarge images smaller than the view.")]
    public bool FitUpscale
    {
        get => _fitUpscale;
        set
        {
            _fitUpscale = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Play animated images.")]
    public bool Animate
    {
        get => _animate;
        set
        {
            _animate = value;
            _animStart = Stopwatch.GetTimestamp();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Accept image files dropped from Explorer.")]
    public bool AllowFileDrop
    {
        get => _allowDrop;
        set
        {
            _allowDrop = value;
            base.AllowDrop = value;
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Draw a pixel grid at 8x zoom and above.")]
    public bool ShowPixelGrid
    {
        get => _showPixelGrid;
        set
        {
            _showPixelGrid = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Overlay size, format and zoom in the corner.")]
    public bool ShowImageInfo
    {
        get => _showInfo;
        set
        {
            _showInfo = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0), Description("Page / icon size / frame to show for multi-frame images.")]
    public int FrameIndex
    {
        get => _frameIndex;
        set
        {
            if (_file == null || _file.IsAnimated)
            {
                _frameIndex = 0;
                return;
            }

            _frameIndex = Math.Clamp(value, 0, _file.Frames.Count - 1);
            _image = _file.Frames[_frameIndex];
            Invalidate();
            ImageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Browsable(false)]
    public int FrameCount => _file?.IsAnimated == true ? 1 : _file?.Frames.Count ?? (_image != null ? 1 : 0);

    [Category("Appearance"), DefaultValue(0)]
    public override int CornerRadius
    {
        get => base.CornerRadius;
        set => base.CornerRadius = value;
    }

    [Category("Appearance"), DefaultValue(0)]
    public int BorderWidth
    {
        get => _borderWidth;
        set
        {
            _borderWidth = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(8)]
    public int CheckerSize
    {
        get => _checkerSize;
        set
        {
            _checkerSize = Math.Clamp(value, 2, 64);
            ResetChecker();
        }
    }

    [Category("Appearance"), DefaultValue("No image"), Localizable(true)]
    public string PlaceholderText
    {
        get => _placeholder;
        set
        {
            _placeholder = value ?? "";
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color CheckerColor1
    {
        get => _checker1;
        set
        {
            _checker1 = value;
            ResetChecker();
        }
    }

    [Category("Colors")]
    public Color CheckerColor2
    {
        get => _checker2;
        set
        {
            _checker2 = value;
            ResetChecker();
        }
    }

    [Category("Colors"), Description("Background when BackgroundStyle = Solid.")]
    public Color SolidBackColor
    {
        get => _solid;
        set
        {
            _solid = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color BorderColor
    {
        get => _border;
        set
        {
            _border = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color PixelGridColor
    {
        get => _gridColor;
        set
        {
            _gridColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeCheckerColor1() => !_checker1.IsEmpty;
    private bool ShouldSerializeCheckerColor2() => !_checker2.IsEmpty;
    private bool ShouldSerializeSolidBackColor() => !_solid.IsEmpty;
    private bool ShouldSerializeBorderColor() => !_border.IsEmpty;
    private bool ShouldSerializePixelGridColor() => !_gridColor.IsEmpty;
    private void ResetCheckerColor1() => CheckerColor1 = Color.Empty;
    private void ResetCheckerColor2() => CheckerColor2 = Color.Empty;
    private void ResetSolidBackColor() => SolidBackColor = Color.Empty;
    private void ResetBorderColor() => BorderColor = Color.Empty;
    private void ResetPixelGridColor() => PixelGridColor = Color.Empty;

    #endregion

    #region Loading

    /// <summary>
    /// Loads any supported image file. Throws on failure.
    /// </summary>
    public void LoadFile(string path)
    {
        var file = XImageLoader.Load(path);
        FileName = path;
        SetFile(file);
    }

    public void LoadStream(Stream stream, string? extensionHint = null) => SetFile(XImageLoader.Load(stream, extensionHint));
    public void LoadBytes(byte[] data, string? extensionHint = null) => SetFile(XImageLoader.Load(data, extensionHint));

    private void SetFile(XImageFile file)
    {
        var old = _file;
        bool ownsOld = _ownsImage;
        _file = file;
        _frameIndex = file.PreferredFrame;
        SetImage(file.Frames[_frameIndex], file.FrameDelays, owns: true, keepFile: true);
        if (ownsOld)
        {
            old?.Dispose();
        }
    }

    private void SetImage(Image? image, int[]? delays, bool owns, bool keepFile = false)
    {
        if (!keepFile)
        {
            if (_ownsImage)
            {
                _file?.Dispose();
            }

            _file = null;
            FileName = null;
        }

        _image = image;
        _ownsImage = owns;
        _delays = delays ?? DetectGifDelays(image);
        _animStart = Stopwatch.GetTimestamp();
        _animFrame = -1;
        _pan = PointF.Empty;
        if (_sizeMode == ImageBoxSizeMode.Custom)
        {
            _zoom = 1f;
        }

        Invalidate();
        ImageChanged?.Invoke(this, EventArgs.Empty);
    }

    private static int[]? DetectGifDelays(Image? img)
    {
        if (img == null || !img.FrameDimensionsList.Contains(FrameDimension.Time.Guid))
        {
            return null;
        }

        int n = img.GetFrameCount(FrameDimension.Time);
        if (n <= 1)
        {
            return null;
        }

        var d = new int[n];
        byte[]? raw = null;
        try
        {
            raw = img.GetPropertyItem(0x5100)?.Value;
        }
        catch (ArgumentException)
        {
        }

        for (int i = 0; i < n; i++)
        {
            int cs = raw != null && raw.Length >= (i + 1) * 4 ? BitConverter.ToInt32(raw, i * 4) : 10;
            d[i] = cs <= 1 ? 100 : cs * 10;
        }

        return d;
    }

    public void Clear() => SetImage(null, null, owns: false);

    #endregion

    #region Commands

    public void ZoomToFit() => SizeMode = ImageBoxSizeMode.Zoom;

    public void ActualSize()
    {
        _zoom = 1;
        _pan = PointF.Empty;
        SizeMode = ImageBoxSizeMode.Custom;
    }

    public void ZoomIn() => ZoomAt(1.25f, new Point(Width / 2, Height / 2));
    public void ZoomOut() => ZoomAt(0.8f, new Point(Width / 2, Height / 2));

    public void RotateFlip(RotateFlipType type)
    {
        if (_image == null || _delays != null)
        {
            return;
        }

        if (!_ownsImage)
        {
            _image = new Bitmap(_image);
            _ownsImage = true;
            _file = null;
        }

        _image.RotateFlip(type);
        Invalidate();
        ImageChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Copies the current frame to the clipboard (bitmap + PNG, so alpha survives in apps that read PNG).
    /// </summary>
    public void CopyToClipboard()
    {
        if (_image == null)
        {
            return;
        }

        using var bmp = new Bitmap(_image);
        using var png = new MemoryStream();
        bmp.Save(png, ImageFormat.Png);
        var data = new DataObject();
        data.SetData(DataFormats.Bitmap, true, bmp);
        data.SetData("PNG", false, png);
        Clipboard.SetDataObject(data, true);
    }

    /// <summary>
    /// Saves the current frame. Format from extension: png, jpg, bmp, gif, tif.
    /// </summary>
    public void SaveAs(string path)
    {
        if (_image == null)
        {
            throw new InvalidOperationException("No image.");
        }

        var fmt = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => ImageFormat.Jpeg,
            ".bmp" => ImageFormat.Bmp,
            ".gif" => ImageFormat.Gif,
            ".tif" or ".tiff" => ImageFormat.Tiff,
            _ => ImageFormat.Png,
        };
        using var bmp = new Bitmap(_image);
        bmp.Save(path, fmt);
    }

    #endregion

    #region Geometry

    private Size ImageSize => _image?.Size ?? Size.Empty;

    private PointF EffectiveScale()
    {
        var sz = ImageSize;
        if (sz.IsEmpty)
        {
            return new PointF(1, 1);
        }

        var view = ViewRect;
        float fx = view.Width / (float)sz.Width;
        float fy = view.Height / (float)sz.Height;
        return _sizeMode switch
        {
            ImageBoxSizeMode.Stretch => new PointF(fx, fy),
            ImageBoxSizeMode.Zoom => new PointF(
                _fitUpscale ? Math.Min(fx, fy) : Math.Min(1, Math.Min(fx, fy)),
                _fitUpscale ? Math.Min(fx, fy) : Math.Min(1, Math.Min(fx, fy))),
            ImageBoxSizeMode.Fill => new PointF(Math.Max(fx, fy), Math.Max(fx, fy)),
            ImageBoxSizeMode.Custom => new PointF(_zoom, _zoom),
            _ => new PointF(1, 1),
        };
    }

    private Rectangle ViewRect
    {
        get
        {
            int b = S(_borderWidth);
            return Rectangle.FromLTRB(b + Padding.Left, b + Padding.Top, Width - b - Padding.Right, Height - b - Padding.Bottom);
        }
    }

    private RectangleF ImageRect()
    {
        var sz = ImageSize;
        var view = ViewRect;
        var sc = EffectiveScale();
        float w = sz.Width * sc.X;
        float h = sz.Height * sc.Y;
        return _sizeMode switch
        {
            ImageBoxSizeMode.Normal => new RectangleF(view.Left, view.Top, w, h),
            ImageBoxSizeMode.Custom => new RectangleF(
                view.Left + (view.Width - w) / 2 + _pan.X,
                view.Top + (view.Height - h) / 2 + _pan.Y,
                w,
                h),
            _ => new RectangleF(view.Left + (view.Width - w) / 2, view.Top + (view.Height - h) / 2, w, h),
        };
    }

    /// <summary>
    /// Converts a control point to image pixel coordinates (may be outside the image).
    /// </summary>
    public PointF ClientToImage(Point p)
    {
        var r = ImageRect();
        var sz = ImageSize;
        if (r.Width <= 0 || r.Height <= 0)
        {
            return PointF.Empty;
        }

        return new PointF((p.X - r.X) * sz.Width / r.Width, (p.Y - r.Y) * sz.Height / r.Height);
    }

    private void ZoomAt(float factor, Point at)
    {
        if (_image == null)
        {
            return;
        }

        float oldZoom = ZoomFactor;
        var before = ClientToImage(at);
        _zoom = Math.Clamp(oldZoom * factor, _minZoom, _maxZoom);
        _sizeMode = ImageBoxSizeMode.Custom;
        // keep the image point under the cursor fixed
        var r = ImageRect();
        var sz = ImageSize;
        float nx = r.X + before.X * r.Width / sz.Width;
        float ny = r.Y + before.Y * r.Height / sz.Height;
        _pan.X += at.X - nx;
        _pan.Y += at.Y - ny;
        ClampPan();
        Invalidate();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ClampPan()
    {
        var view = ViewRect;
        var sz = ImageSize;
        float w = sz.Width * _zoom;
        float h = sz.Height * _zoom;
        float mx = Math.Max(0, (w - view.Width) / 2);
        float my = Math.Max(0, (h - view.Height) / 2);
        _pan = new PointF(Math.Clamp(_pan.X, -mx, mx), Math.Clamp(_pan.Y, -my, my));
    }

    #endregion

    #region Painting

    private void ResetChecker()
    {
        _checkerBrush?.Dispose();
        _checkerBrush = null;
        Invalidate();
    }

    protected override void OnThemeChanged()
    {
        ResetChecker();
        base.OnThemeChanged();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ResetChecker();
    }

    private TextureBrush CheckerBrush()
    {
        if (_checkerBrush != null)
        {
            return _checkerBrush;
        }

        var t = Theme;
        int s = Math.Max(2, S(_checkerSize));
        var c1 = _checker1.Or(t.IsDark ? Color.FromArgb(0x2B, 0x2B, 0x2B) : Color.White);
        var c2 = _checker2.Or(t.IsDark ? Color.FromArgb(0x3A, 0x3A, 0x3A) : Color.FromArgb(0xE6, 0xE6, 0xE6));
        var bmp = new Bitmap(s * 2, s * 2);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(c1);
            using var b = new SolidBrush(c2);
            g.FillRectangle(b, s, 0, s, s);
            g.FillRectangle(b, 0, s, s, s);
        }

        return _checkerBrush = new TextureBrush(bmp) { WrapMode = WrapMode.Tile };
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var view = ViewRect;
        float radius = S((float)CornerRadius);

        using (var pb = new SolidBrush(BackColor))
        {
            g.FillRectangle(pb, ClientRectangle);
        }

        var state = g.Save();
        if (radius > 0)
        {
            using var clip = Painter.RoundRect(new RectangleF(0, 0, Width, Height), radius);
            g.SetClip(clip, CombineMode.Intersect);
        }

        if (_image == null)
        {
            using (var b = new SolidBrush(_solid.Or(t.SurfaceAlt)))
            {
                g.FillRectangle(b, ClientRectangle);
            }

            TextRenderer.DrawText(
                g,
                _placeholder,
                Font,
                view,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            g.Restore(state);
            PaintBorder(g, radius);
            return;
        }

        bool animating = AdvanceAnimation();
        var ir = ImageRect();
        var sc = EffectiveScale();

        // background behind alpha
        if (_background == ImageBoxBackground.Solid)
        {
            using (var b = new SolidBrush(_solid.Or(t.Window)))
            {
                g.FillRectangle(b, view);
            }
        }

        if (_background == ImageBoxBackground.Checkerboard)
        {
            var area = _sizeMode == ImageBoxSizeMode.Tile ? view : Rectangle.Intersect(view, Rectangle.Round(ir));
            var brush = CheckerBrush();
            brush.ResetTransform();
            brush.TranslateTransform(area.X, area.Y);
            g.FillRectangle(brush, area);
        }

        g.SetClip(view, CombineMode.Intersect);
        g.InterpolationMode = _interpolation switch
        {
            ImageInterpolation.NearestNeighbor => InterpolationMode.NearestNeighbor,
            ImageInterpolation.Bilinear => InterpolationMode.Bilinear,
            ImageInterpolation.HighQualityBicubic => InterpolationMode.HighQualityBicubic,
            _ => sc.X >= 3 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic,
        };
        g.PixelOffsetMode = g.InterpolationMode == InterpolationMode.NearestNeighbor ? PixelOffsetMode.Half : PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;

        if (_sizeMode == ImageBoxSizeMode.Tile)
        {
            using var tb = new TextureBrush(_image, WrapMode.Tile);
            tb.TranslateTransform(view.X, view.Y);
            g.FillRectangle(tb, view);
        }
        else
        {
            using var attrs = new ImageAttributes();
            attrs.SetWrapMode(WrapMode.TileFlipXY); // avoids half-transparent edge bleed when scaling
            var dest = ir;
            g.DrawImage(_image, Rectangle.Round(dest), 0, 0, _image.Width, _image.Height, GraphicsUnit.Pixel, attrs);
        }

        if (_showPixelGrid && sc.X >= 8 && _sizeMode != ImageBoxSizeMode.Tile)
        {
            PaintGrid(g, ir, sc.X, view);
        }

        g.Restore(state);

        if (_showInfo)
        {
            PaintInfo(g, sc.X);
        }

        PaintBorder(g, radius);

        if (animating)
        {
            // Keep the vsync-paced loop alive cheaply: a 1px invalidate until the next frame is due.
            FramePacer.EndFrame();
            Invalidate(new Rectangle(0, 0, 1, 1));
        }
    }

    private bool AdvanceAnimation()
    {
        if (_delays == null || !_animate || _image == null || DesignMode)
        {
            return false;
        }

        long total = _delays.Sum();
        if (total <= 0)
        {
            return false;
        }

        long t = (long)Stopwatch.GetElapsedTime(_animStart).TotalMilliseconds % total;
        int frame = 0;
        while (frame < _delays.Length - 1 && t >= _delays[frame])
        {
            t -= _delays[frame];
            frame++;
        }

        if (frame != _animFrame)
        {
            _animFrame = frame;
            _image.SelectActiveFrame(FrameDimension.Time, frame);
            if (_animFrame != -1)
            {
                Invalidate(); // full repaint for the new frame
            }
        }

        return Visible;
    }

    private void PaintGrid(Graphics g, RectangleF ir, float scale, Rectangle view)
    {
        using var pen = new Pen(_gridColor.Or(ColorUtil.WithAlpha(Theme.Text, 40)));
        g.SmoothingMode = SmoothingMode.None;
        float x0 = Math.Max(ir.Left, view.Left);
        float x1 = Math.Min(ir.Right, view.Right);
        float y0 = Math.Max(ir.Top, view.Top);
        float y1 = Math.Min(ir.Bottom, view.Bottom);
        for (float x = ir.Left + (float)Math.Ceiling((x0 - ir.Left) / scale) * scale; x <= x1; x += scale)
        {
            g.DrawLine(pen, x, y0, x, y1);
        }

        for (float y = ir.Top + (float)Math.Ceiling((y0 - ir.Top) / scale) * scale; y <= y1; y += scale)
        {
            g.DrawLine(pen, x0, y, x1, y);
        }
    }

    private void PaintInfo(Graphics g, float scale)
    {
        var t = Theme;
        string fmt = _file?.Format ?? "Image";
        string pages = FrameCount > 1 ? $" · {_frameIndex + 1}/{FrameCount}" : _delays != null ? $" · {_delays.Length} frames" : "";
        string text = $"{ImageSize.Width}×{ImageSize.Height} · {fmt}{pages} · {scale * 100:0}%";
        var sz = TextRenderer.MeasureText(g, text, Font);
        var r = new Rectangle(Width - sz.Width - S(14), Height - sz.Height - S(10), sz.Width + S(8), sz.Height + S(2));
        Painter.FillShape(g, ColorUtil.WithAlpha(t.MenuBack, 220), r, S(4f), CornerShape);
        TextRenderer.DrawText(g, text, Font, r, t.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void PaintBorder(Graphics g, float radius)
    {
        if (_borderWidth > 0)
        {
            Painter.DrawShape(
                g,
                _border.Or(Theme.Border),
                S((float)_borderWidth),
                new RectangleF(0, 0, Width, Height),
                radius,
                CornerShape);
        }
    }

    #endregion

    #region Input

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_allowZoom || _image == null)
        {
            return;
        }

        ZoomAt(e.Delta > 0 ? 1.2f : 1 / 1.2f, e.Location);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (!_allowZoom || _image == null || e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_sizeMode == ImageBoxSizeMode.Custom && Math.Abs(_zoom - 1) < 0.001f)
        {
            ZoomToFit();
        }
        else
        {
            _zoom = 1;
            ZoomAt(1, e.Location);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (!_allowPan || e.Button is not (MouseButtons.Left or MouseButtons.Middle) || _image == null)
        {
            return;
        }

        var ir = ImageRect();
        if (ir.Width <= ViewRect.Width && ir.Height <= ViewRect.Height)
        {
            return;
        }

        if (_sizeMode != ImageBoxSizeMode.Custom)
        {
            _zoom = EffectiveScale().X;
            _sizeMode = ImageBoxSizeMode.Custom;
        }

        _panning = true;
        _dragStart = e.Location;
        _panStart = _pan;
        Cursor = Cursors.SizeAll;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_panning)
        {
            return;
        }

        _pan = new PointF(_panStart.X + e.X - _dragStart.X, _panStart.Y + e.Y - _dragStart.Y);
        ClampPan();
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_panning)
        {
            _panning = false;
            Cursor = Cursors.Default;
        }
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyData)
        {
            case Keys.Control | Keys.C:
                CopyToClipboard();
                break;
            case Keys.Oemplus or Keys.Add or (Keys.Control | Keys.Oemplus):
                ZoomIn();
                break;
            case Keys.OemMinus or Keys.Subtract or (Keys.Control | Keys.OemMinus):
                ZoomOut();
                break;
            case Keys.D0 or Keys.NumPad0 or (Keys.Control | Keys.D0):
                ZoomToFit();
                break;
            case Keys.D1 or Keys.NumPad1:
                ActualSize();
                break;
            case Keys.PageDown or Keys.Right when FrameCount > 1:
                FrameIndex = (_frameIndex + 1) % FrameCount;
                break;
            case Keys.PageUp or Keys.Left when FrameCount > 1:
                FrameIndex = (_frameIndex - 1 + FrameCount) % FrameCount;
                break;
        }
    }

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        if (_allowDrop && e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
        {
            e.Effect = DragDropEffects.Copy;
        }
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        if (!_allowDrop || e.Data?.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } files)
        {
            return;
        }

        try
        {
            LoadFile(files[0]);
        }
        catch (Exception ex) when (ex is IOException
            or NotSupportedException
            or InvalidDataException
            or ArgumentException
            or System.Runtime.InteropServices.COMException)
        {
            if (LoadFailed != null)
            {
                LoadFailed(this, new ThreadExceptionEventArgs(ex));
            }
            else
            {
                Forms.XMessageBox.Show(FindForm(), ex.Message, "Cannot open image", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_sizeMode == ImageBoxSizeMode.Custom)
        {
            ClampPan();
        }
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_ownsImage)
            {
                if (_file != null)
                {
                    _file.Dispose();
                }
                else
                {
                    _image?.Dispose();
                }
            }

            _checkerBrush?.Dispose();
        }

        base.Dispose(disposing);
    }
}
