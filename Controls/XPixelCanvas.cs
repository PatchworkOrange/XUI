using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Pixel-exact drawing canvas with undo history: pencil/eraser/fill/eyedropper/line/shapes,
/// integer zoom, checkerboard transparency, grid at high zoom, and an optional cursor hotspot
/// marker. The reusable editing surface behind icon/cursor editors.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Tool), nameof(Ink), nameof(BrushSize), nameof(Filled), nameof(Zoom), nameof(ShowGrid), nameof(ShowHotspot))]
[DefaultProperty(nameof(Tool))]
[Description("Pixel-exact drawing canvas with undo, zoom, checkerboard transparency and hotspot marker.")]
public class XPixelCanvas : XPanel
{
    private Bitmap? _bitmap;
    private readonly List<byte[]> _undo = [];
    private readonly List<byte[]> _redo = [];
    private bool _drawing;
    private Point _start;
    private Point _last;
    private Point _current;
    private int _zoom = 8;
    private long _undoBytes;
    private Point _hotspot = new(-1, -1);
    private bool _showGrid = true;

    public event EventHandler? Edited;
    public event EventHandler? SampledColor;
    public event EventHandler? ZoomChanged;
    public event EventHandler? HotspotChanged;
    public event EventHandler? PixelMoved;

    /// <summary>
    /// Pixel under the cursor (status-bar readouts); (-1,-1) when outside.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Point PixelPosition { get; private set; } = new(-1, -1);

    /// <summary>
    /// Converts a client point to bitmap pixel coordinates.
    /// </summary>
    public Point PointToPixel(Point clientPoint) => PixelAt(clientPoint);

    /// <summary>
    /// Runs a drawing action on the bitmap as one undoable step.
    /// </summary>
    public void ApplyAction(Action<Graphics> draw, bool replacePixels = false)
    {
        if (_bitmap is null || draw is null)
        {
            return;
        }

        Remember();
        using var g = Graphics.FromImage(_bitmap);
        if (replacePixels)
        {
            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        }

        draw(g);
        Invalidate();
        Edited?.Invoke(this, EventArgs.Empty);
    }

    [Category("Behavior"), DefaultValue(XPixelTool.Pencil), Description("Active drawing tool.")]
    public XPixelTool Tool { get; set; } = XPixelTool.Pencil;

    [Category("Appearance"), DefaultValue(typeof(Color), "Black"), Description("Drawing color (ignored by the eraser).")]
    public Color Ink { get; set; } = Color.Black;

    [Category("Behavior"), DefaultValue(1), Description("Brush size in pixels.")]
    public int BrushSize { get; set; } = 1;

    [Category("Behavior"), DefaultValue(false), Description("Draw filled shapes instead of outlines.")]
    public bool Filled
 { get; set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Bitmap? Bitmap => _bitmap;

    [Browsable(false)]
    public bool CanUndo => _undo.Count > 0;

    [Browsable(false)]
    public bool CanRedo => _redo.Count > 0;

    [Category("Behavior"), DefaultValue(8), Description("Integer zoom factor (1-32).")]
    public int Zoom
    {
        get => _zoom;
        set
        {
            int v = Math.Clamp(value, 1, 32);
            if (v == _zoom)
            {
                return;
            }

            _zoom = v;
            UpdateScroll();
            Invalidate();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Show the pixel grid at high zoom.")]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Draw the hotspot crosshair (cursor editing).")]
    public bool ShowHotspot
 { get; set; }

    private Bitmap? _ghostImage;
    private int _ghostOpacity = 35;

    /// <summary>
    /// Ghost image drawn under the edited bitmap (onion skinning); not owned/disposed by the canvas.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Bitmap? GhostImage
    {
        get => _ghostImage;
        set
        {
            _ghostImage = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(35), Description("Ghost (onion-skin) opacity 0-100.")]
    public int GhostOpacity
    {
        get => _ghostOpacity;
        set
        {
            _ghostOpacity = Math.Clamp(value, 0, 100);
            Invalidate();
        }
    }

    /// <summary>
    /// Hotspot pixel (cursor editing); (-1,-1) when unset.
    /// </summary>
    [Category("Behavior"), Description("Cursor hotspot pixel. (-1,-1) = none.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Point Hotspot
    {
        get => _hotspot;
        set
        {
            if (_hotspot == value)
            {
                return;
            }

            _hotspot = value;
            Invalidate();
            HotspotChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public XPixelCanvas()
    {
        AutoScroll = true;
        var back = ThemeManager.Current.SurfaceAlt;
        BackColor = back.IsEmpty ? Color.FromArgb(221, 223, 227) : back;
        BorderWidth = 0;
        CornerRadius = 0;
        Cursor = Cursors.Cross;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);
    }

    public void LoadBitmap(Bitmap source)
    {
        if (source.Width > 4096 || source.Height > 4096)
        {
            throw new NotSupportedException("Pixel editor supports canvases up to 4096×4096. Use an image viewer for larger assets.");
        }

        _bitmap?.Dispose();
        _bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(_bitmap))
        {
            g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height));
        }

        _undo.Clear();
        _redo.Clear();
        _undoBytes = 0;
        Zoom = Math.Max(1, Math.Min(16, 640 / Math.Max(source.Width, source.Height)));
        UpdateScroll();
        Invalidate();
    }

    public Bitmap Snapshot() => _bitmap is null ? throw new InvalidOperationException("No image loaded.") : (Bitmap)_bitmap.Clone();

    /// <summary>
    /// Zooms so the whole image fits the viewport.
    /// </summary>
    public void FitToView()
    {
        if (_bitmap is null)
        {
            return;
        }

        int z = Math.Max(1, Math.Min(ClientSize.Width / Math.Max(1, _bitmap.Width), ClientSize.Height / Math.Max(1, _bitmap.Height)));
        Zoom = Math.Clamp(z, 1, 32);
    }

    private void UpdateScroll()
    {
        AutoScrollMinSize = _bitmap is null ? Size.Empty : new Size(_bitmap.Width * Zoom + 32, _bitmap.Height * Zoom + 32);
    }

    private Point Origin => new(16 + AutoScrollPosition.X, 16 + AutoScrollPosition.Y);

    private Point PixelAt(Point p)
    {
        var origin = Origin;
        return new Point((int)Math.Floor((p.X - origin.X) / (double)Zoom), (int)Math.Floor((p.Y - origin.Y) / (double)Zoom));
    }

    private bool InBounds(Point p) => _bitmap is not null && p.X >= 0 && p.Y >= 0 && p.X < _bitmap.Width && p.Y < _bitmap.Height;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_bitmap is null)
        {
            return;
        }

        var origin = Origin;
        var g = e.Graphics;
        var rect = new Rectangle(origin, new Size(_bitmap.Width * Zoom, _bitmap.Height * Zoom));
        g.FillRectangle(Brushes.White, rect);
        using var checker = new SolidBrush(Color.FromArgb(222, 222, 222));
        int block = Math.Max(8, 8 * Zoom);
        var visible = Rectangle.Intersect(rect, e.ClipRectangle);
        int firstCol = Math.Max(0, (visible.Left - rect.Left) / block);
        int firstRow = Math.Max(0, (visible.Top - rect.Top) / block);
        int lastCol = Math.Min((rect.Width - 1) / block, Math.Max(0, (visible.Right - rect.Left) / block));
        int lastRow = Math.Min((rect.Height - 1) / block, Math.Max(0, (visible.Bottom - rect.Top) / block));
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int col = firstCol; col <= lastCol; col++)
            {
                if ((col + row) % 2 == 0)
                {
                    int x = col * block;
                    int y = row * block;
                    g.FillRectangle(checker, rect.X + x, rect.Y + y, Math.Min(block, rect.Width - x), Math.Min(block, rect.Height - y));
                }
            }
        }

        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        if (_ghostImage != null && _ghostOpacity > 0)
        {
            using var attrs = new ImageAttributes();
            float ga = _ghostOpacity / 100f;
            attrs.SetColorMatrix(new ColorMatrix(new float[][]
            {
                new float[] { 1, 0, 0, 0, 0 },
                new float[] { 0, 1, 0, 0, 0 },
                new float[] { 0, 0, 1, 0, 0 },
                new float[] { 0, 0, 0, ga, 0 },
                new float[] { 0, 0, 0, 0, 1 },
            }));
            g.DrawImage(_ghostImage, rect, 0, 0, _ghostImage.Width, _ghostImage.Height, GraphicsUnit.Pixel, attrs);
        }

        g.DrawImage(_bitmap, rect);
        if (_showGrid && Zoom >= 10)
        {
            using var grid = new Pen(Color.FromArgb(45, 0, 0, 0), 1f);
            for (int x = Math.Max(0, (visible.Left - rect.Left) / Zoom); x <= Math.Min(
                _bitmap.Width,
                (visible.Right - rect.Left) / Zoom + 1); x++)
            {
                g.DrawLine(grid, rect.X + x * Zoom, visible.Top, rect.X + x * Zoom, visible.Bottom);
            }

            for (int y = Math.Max(0, (visible.Top - rect.Top) / Zoom); y <= Math.Min(
                _bitmap.Height,
                (visible.Bottom - rect.Top) / Zoom + 1); y++)
            {
                g.DrawLine(grid, visible.Left, rect.Y + y * Zoom, visible.Right, rect.Y + y * Zoom);
            }
        }

        if (_drawing && Tool is XPixelTool.Line or XPixelTool.Rectangle or XPixelTool.Ellipse)
        {
            using var pen = new Pen(Color.RoyalBlue, 1) { DashStyle = DashStyle.Dash };
            Rectangle bounds = new(Math.Min(_start.X, _current.X) * Zoom + origin.X,
                Math.Min(_start.Y, _current.Y) * Zoom + origin.Y,
                Math.Abs(_current.X - _start.X) * Zoom + Zoom,
                Math.Abs(_current.Y - _start.Y) * Zoom + Zoom);
            if (Tool == XPixelTool.Line)
            {
                g.DrawLine(pen,
                                origin.X + _start.X * Zoom + Zoom / 2, origin.Y + _start.Y * Zoom + Zoom / 2,
                                origin.X + _current.X * Zoom + Zoom / 2, origin.Y + _current.Y * Zoom + Zoom / 2);
            }
            else if (Tool == XPixelTool.Rectangle)
            {
                g.DrawRectangle(pen, bounds);
            }
            else
            {
                g.DrawEllipse(pen, bounds);
            }
        }

        if (ShowHotspot && _hotspot.X >= 0 && _hotspot.X < _bitmap.Width && _hotspot.Y >= 0 && _hotspot.Y < _bitmap.Height)
        {
            var accent = ThemeManager.Current.Accent;
            if (accent.IsEmpty)
            {
                accent = Color.RoyalBlue;
            }

            using var pen = new Pen(accent, 1);
            int hx = rect.X + _hotspot.X * Zoom;
            int hy = rect.Y + _hotspot.Y * Zoom;
            g.DrawLine(pen, rect.Left, hy + Zoom / 2, rect.Right, hy + Zoom / 2);
            g.DrawLine(pen, hx + Zoom / 2, rect.Top, hx + Zoom / 2, rect.Bottom);
            g.DrawRectangle(pen, hx, hy, Math.Max(0, Zoom - 1), Math.Max(0, Zoom - 1));
        }

        using var edge = new Pen(Color.FromArgb(130, 60, 60, 60));
        g.DrawRectangle(edge, rect);
    }

    private static byte[] Encode(Bitmap b)
    {
        using var stream = new MemoryStream();
        b.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }

    private void Remember()
    {
        if (_bitmap is null)
        {
            return;
        }

        byte[] previous = Encode(_bitmap);
        _undo.Add(previous);
        _undoBytes += previous.Length;
        _redo.Clear();
        while (_undo.Count > 25 || _undoBytes > 80L * 1024 * 1024 && _undo.Count > 1)
        {
            _undoBytes -= _undo[0].Length;
            _undo.RemoveAt(0);
        }
    }

    private void Restore(byte[] data)
    {
        using var memory = new MemoryStream(data);
        using var image = Image.FromStream(memory);
        LoadBitmapPreserveHistory(image);
        Edited?.Invoke(this, EventArgs.Empty);
    }

    private void LoadBitmapPreserveHistory(Image image)
    {
        _bitmap?.Dispose();
        _bitmap = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(_bitmap))
        {
            g.DrawImage(image, 0, 0, image.Width, image.Height);
        }

        UpdateScroll();
        Invalidate();
    }

    public void Undo()
    {
        if (_bitmap is null || _undo.Count == 0)
        {
            return;
        }

        _redo.Add(Encode(_bitmap));
        var last = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _undoBytes -= last.Length;
        Restore(last);
    }

    public void Redo()
    {
        if (_bitmap is null || _redo.Count == 0)
        {
            return;
        }

        var previous = Encode(_bitmap);
        _undo.Add(previous);
        _undoBytes += previous.Length;
        var last = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        Restore(last);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || _bitmap is null)
        {
            return;
        }

        if (Tool == XPixelTool.None)
        {
            return;
        }

        var pixel = PixelAt(e.Location);
        if (!InBounds(pixel))
        {
            return;
        }

        if (Tool == XPixelTool.Eyedropper)
        {
            Ink = _bitmap!.GetPixel(pixel.X, pixel.Y);
            SampledColor?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (Tool == XPixelTool.Hotspot)
        {
            Hotspot = pixel;
            return;
        }

        Remember();
        _start = _last = _current = pixel;
        _drawing = true;
        Capture = true;
        if (Tool == XPixelTool.Fill)
        {
            Fill(pixel, Ink);
            Finish();
        }
        else if (Tool is XPixelTool.Pencil or XPixelTool.Eraser)
        {
            Stroke(pixel, pixel);
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hover = PixelAt(e.Location);
        if (hover != PixelPosition)
        {
            PixelPosition = InBounds(hover) ? hover : new Point(-1, -1);
            PixelMoved?.Invoke(this, EventArgs.Empty);
        }

        if (!_drawing || _bitmap is null)
        {
            return;
        }

        var p = PixelAt(e.Location);
        p.X = Math.Clamp(p.X, 0, _bitmap.Width - 1);
        p.Y = Math.Clamp(p.Y, 0, _bitmap.Height - 1);
        _current = p;
        if (Tool is XPixelTool.Pencil or XPixelTool.Eraser)
        {
            Stroke(_last, p);
            _last = p;
        }

        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (PixelPosition != new Point(-1, -1))
        {
            PixelPosition = new Point(-1, -1);
            PixelMoved?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Ctrl+wheel zooms around the cursor instead of scrolling.
    /// </summary>
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x020A && (ModifierKeys & Keys.Control) != 0 && _bitmap is not null)
        {
            int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
            var pos = PointToClient(Cursor.Position);
            var before = PixelAt(pos);
            Zoom = delta > 0 ? Zoom * 2 : Math.Max(1, Zoom / 2);
            var want = new Point(pos.X - before.X * Zoom, pos.Y - before.Y * Zoom);
            AutoScrollPosition = new Point(-(want.X - 16), -(want.Y - 16));
            m.Result = IntPtr.Zero;
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_drawing)
        {
            return;
        }

        if (_bitmap is not null && Tool is XPixelTool.Line or XPixelTool.Rectangle or XPixelTool.Ellipse)
        {
            DrawShape();
        }

        Finish();
    }

    private void Finish()
    {
        _drawing = false;
        Capture = false;
        Invalidate();
        Edited?.Invoke(this, EventArgs.Empty);
    }

    private void Stroke(Point a, Point b)
    {
        int dx = Math.Abs(b.X - a.X);
        int dy = Math.Abs(b.Y - a.Y);
        int sx = a.X < b.X ? 1 : -1;
        int sy = a.Y < b.Y ? 1 : -1;
        int error = dx - dy;
        while (true)
        {
            Dot(a.X, a.Y);
            if (a == b)
            {
                break;
            }

            int e2 = 2 * error;
            if (e2 > -dy)
            {
                error -= dy;
                a.X += sx;
            }

            if (e2 < dx)
            {
                error += dx;
                a.Y += sy;
            }
        }
    }

    private void Dot(int x, int y)
    {
        if (_bitmap is null)
        {
            return;
        }

        int radius = BrushSize / 2;
        var color = Tool == XPixelTool.Eraser ? Color.Transparent : Ink;
        for (int yy = y - radius; yy < y - radius + BrushSize; yy++)
        {
            for (int xx = x - radius; xx < x - radius + BrushSize; xx++)
            {
                if (xx >= 0 && yy >= 0 && xx < _bitmap.Width && yy < _bitmap.Height)
                {
                    _bitmap.SetPixel(xx, yy, color);
                }
            }
        }
    }

    private void Fill(Point start, Color color)
    {
        if (_bitmap is null)
        {
            return;
        }

        int old = _bitmap.GetPixel(start.X, start.Y).ToArgb();
        if (old == color.ToArgb())
        {
            return;
        }

        var pending = new Stack<Point>();
        pending.Push(start);
        while (pending.Count > 0)
        {
            Point p = pending.Pop();
            if (!InBounds(p) || _bitmap!.GetPixel(p.X, p.Y).ToArgb() != old)
            {
                continue;
            }

            int left = p.X;
            while (left > 0 && _bitmap.GetPixel(left - 1, p.Y).ToArgb() == old)
            {
                left--;
            }

            int right = p.X;
            while (right + 1 < _bitmap.Width && _bitmap.GetPixel(right + 1, p.Y).ToArgb() == old)
            {
                right++;
            }

            for (int x = left; x <= right; x++)
            {
                _bitmap.SetPixel(x, p.Y, color);
                if (p.Y > 0 && _bitmap.GetPixel(x, p.Y - 1).ToArgb() == old)
                {
                    pending.Push(new Point(x, p.Y - 1));
                }

                if (p.Y + 1 < _bitmap.Height && _bitmap.GetPixel(x, p.Y + 1).ToArgb() == old)
                {
                    pending.Push(new Point(x, p.Y + 1));
                }
            }
        }
    }

    private void DrawShape()
    {
        if (_bitmap is null)
        {
            return;
        }

        using var g = Graphics.FromImage(_bitmap);
        g.SmoothingMode = SmoothingMode.None;
        var x = Math.Min(_start.X, _current.X);
        var y = Math.Min(_start.Y, _current.Y);
        var w = Math.Abs(_current.X - _start.X) + 1;
        var h = Math.Abs(_current.Y - _start.Y) + 1;
        using var pen = new Pen(Ink, BrushSize);
        using var brush = new SolidBrush(Ink);
        switch (Tool)
        {
            case XPixelTool.Line:
                g.DrawLine(pen, _start, _current);
                break;
            case XPixelTool.Rectangle:
                if (Filled)
                {
                    g.FillRectangle(brush, x, y, w, h);
                }
                else
                {
                    g.DrawRectangle(pen, x, y, Math.Max(1, w - 1), Math.Max(1, h - 1));
                }

                break;
            case XPixelTool.Ellipse:
                if (Filled)
                {
                    g.FillEllipse(brush, x, y, w, h);
                }
                else
                {
                    g.DrawEllipse(pen, x, y, Math.Max(1, w - 1), Math.Max(1, h - 1));
                }

                break;
        }
    }

    public void Transform(RotateFlipType operation)
    {
        if (_bitmap is null)
        {
            return;
        }

        Remember();
        _bitmap.RotateFlip(operation);
        UpdateScroll();
        Invalidate();
        Edited?.Invoke(this, EventArgs.Empty);
    }

    public void ResizeImage(int width, int height)
    {
        if (_bitmap is null)
        {
            return;
        }

        if (width is < 1 or > 4096 || height is < 1 or > 4096)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        Remember();
        using var scaled = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(scaled))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(_bitmap, 0, 0, width, height);
        }

        LoadBitmapPreserveHistory(scaled);
        Edited?.Invoke(this, EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _bitmap?.Dispose();
        }

        base.Dispose(disposing);
    }
}
