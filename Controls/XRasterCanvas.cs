using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Imaging;

namespace XUI.Controls;

/// <summary>
/// Layered raster painting canvas: composites <see cref="RasterLayer"/>s with
/// blend modes, and provides brush/pencil/eraser/fill/eyedropper/shape/text/move
/// tools with zoom + pan. Painting happens live on the active layer's bitmap;
/// the composite is refreshed as strokes progress.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(ActiveTool), nameof(BrushSize), nameof(BrushColor), nameof(ShowGrid))]
[Description("Layered raster painting canvas with brush tools and zoom/pan.")]
public class XRasterCanvas : XControl
{
    private IReadOnlyList<RasterLayer> _layers = [];
    private Bitmap? _composite;
    private bool _needsComposite = true;
    private long _lastCompositeTick;
    private RasterTool _tool = RasterTool.Brush;
    private double _zoom = 1;
    private double _panX = 16;
    private double _panY = 16;
    private bool _showGrid = true;

    private bool _stroking;
    private bool _shaping;
    private PointF _lastPoint;
    private PointF _shapeStart;
    private PointF _shapeCurrent;
    private PointF _moveStartWorld;
    private int _moveStartOffsetX;
    private int _moveStartOffsetY;
    private readonly List<(PointF A, PointF B)> _liveSegments = [];

    public XRasterCanvas()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Cross;
    }

    protected override Size DefaultSize => new(900, 650);

    // ---------------------------------------------------------------- properties

    public IReadOnlyList<RasterLayer> Layers => _layers;

    public void SetLayers(IReadOnlyList<RasterLayer> layers)
    {
        _layers = layers;
        if (ActiveLayerIndex >= _layers.Count)
        {
            ActiveLayerIndex = Math.Max(0, _layers.Count - 1);
        }

        _needsComposite = true;
        Invalidate();
    }

    [Category("Behavior"), DefaultValue(0)]
    [Description("Index of the layer painting applies to.")]
    public int ActiveLayerIndex
 { get; set; }

    [Browsable(false)]
    public RasterLayer? ActiveLayer =>
        ActiveLayerIndex >= 0 && ActiveLayerIndex < _layers.Count ? _layers[ActiveLayerIndex] : null;

    [Category("Behavior"), DefaultValue(RasterTool.Brush)]
    [Description("Active painting tool.")]
    public RasterTool ActiveTool
    {
        get => _tool;
        set
        {
            _tool = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(12.0)]
    [Description("Brush diameter in document pixels.")]
    public double BrushSize { get; set; } = 12;

    [Category("Appearance"), DefaultValue(typeof(Color), "0, 0, 0")]
    [Description("Paint color for brush applications and shape fills.")]
    public Color BrushColor { get; set; } = Color.Black;

    [Category("Appearance"), DefaultValue(1.0)]
    [Description("Brush opacity 0..1 (layer opacity applies on top when compositing).")]
    public double BrushOpacity { get; set; } = 1;

    [Category("Appearance"), DefaultValue(28.0)]
    [Description("Text tool font size in points.")]
    public double TextSize { get; set; } = 28;

    [Category("Appearance"), DefaultValue(1.0)]
    [Description("Zoom factor.")]
    public double Zoom
    {
        get => _zoom;
        set
        {
            _zoom = Math.Clamp(value, 0.05, 16);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(16.0)]
    [Description("Screen-space pan offset X.")]
    public double PanX
    {
        get => _panX;
        set
        {
            _panX = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(16.0)]
    [Description("Screen-space pan offset Y.")]
    public double PanY
    {
        get => _panY;
        set
        {
            _panY = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    [Description("Draw the alignment grid over the document.")]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Raised after a stroke/shape/fill is committed to a layer.
    /// </summary>
    public event EventHandler? StrokeCommitted;

    /// <summary>
    /// Raised when the Eyedropper tool picks a color from the composite.
    /// </summary>
    public event Action<Color>? EyedropperPicked;

    /// <summary>
    /// Raised when the Text tool is clicked; the host supplies the text.
    /// </summary>
    public event Action<PointF>? TextRequested;

    public event Action<PointF>? PointerMoved;

    // ---------------------------------------------------------------- view helpers

    public (int Width, int Height) DocumentSize =>
        _layers.Count > 0 ? (_layers[0].Image.Width, _layers[0].Image.Height) : (0, 0);

    public PointF ScreenToWorld(Point screen) =>
        new((float)((screen.X - _panX) / _zoom), (float)((screen.Y - _panY) / _zoom));

    public void FitToDocument()
    {
        var (w, h) = DocumentSize;
        if (w == 0 || h == 0)
        {
            return;
        }

        double zoom = Math.Min(Width / (double)w, Height / (double)h) * 0.95;
        Zoom = Math.Clamp(zoom, 0.05, 16);
        PanX = (Width - w * _zoom) / 2;
        PanY = (Height - h * _zoom) / 2;
        Invalidate();
    }

    public void RefreshComposite()
    {
        _needsComposite = true;
        Invalidate();
    }

    private Bitmap? EnsureComposite()
    {
        if (_layers.Count == 0)
        {
            return null;
        }

        long now = Environment.TickCount64;
        bool stroking = _stroking && _tool is RasterTool.Eraser;
        if (_needsComposite && (!stroking || now - _lastCompositeTick > 50))
        {
            _composite?.Dispose();
            _composite = Compositor.Render(_layers);
            _needsComposite = false;
            _lastCompositeTick = now;
        }

        return _composite;
    }

    // ---------------------------------------------------------------- painting

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        using (var bg = new SolidBrush(Theme.Window))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var composite = EnsureComposite();
        if (composite == null)
        {
            return;
        }

        var state = g.Save();
        try
        {
            g.TranslateTransform((float)_panX, (float)_panY);
            g.ScaleTransform((float)_zoom, (float)_zoom);
            var docRect = new RectangleF(0, 0, composite.Width, composite.Height);

            // Checkerboard behind the document so transparency reads clearly.
            DrawCheckerboard(g, docRect);

            g.DrawImage(composite, 0, 0);

            // Live stroke preview (brush applications already landed on the layer;
            // redraw segment stamps to avoid alpha doubling during the drag).
            if (_tool is RasterTool.Brush or RasterTool.Pencil)
            {
                DrawLiveStamps(g);
            }

            if (_shaping)
            {
                DrawShapeDraft(g);
            }

            if (_showGrid)
            {
                using var pen = new Pen(Color.FromArgb(35, Theme.Border), (float)(1 / _zoom));
                int step = 20;
                for (int x = step; x < composite.Width; x += step)
                {
                    g.DrawLine(pen, x, 0, x, composite.Height);
                }

                for (int y = step; y < composite.Height; y += step)
                {
                    g.DrawLine(pen, 0, y, composite.Width, y);
                }
            }

            using var border = new Pen(Theme.Border, (float)(1 / _zoom));
            g.DrawRectangle(border, docRect.X, docRect.Y, docRect.Width, docRect.Height);
        }
        finally
        {
            g.Restore(state);
        }
    }

    private static void DrawCheckerboard(Graphics g, RectangleF rect)
    {
        const int cell = 16;
        using var light = new SolidBrush(Color.White);
        using var dark = new SolidBrush(Color.FromArgb(210, 210, 215));
        g.FillRectangle(light, rect);
        for (int y = 0; y < rect.Height / cell + 1; y++)
        {
            for (int x = 0; x < rect.Width / cell + 1; x++)
            {
                if ((x + y) % 2 == 0)
                {
                    continue;
                }

                g.FillRectangle(dark, rect.X + x * cell, rect.Y + y * cell, cell, cell);
            }
        }
    }

    private void DrawLiveStamps(Graphics g)
    {
        float size = _tool == RasterTool.Pencil ? Math.Max(1, (float)BrushSize / 4) : (float)BrushSize;
        using var brush = new SolidBrush(WithBrushAlpha(BrushColor));
        foreach (var (a, b) in _liveSegments)
        {
            float length = (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
            int steps = Math.Max(1, (int)(length / Math.Max(1, size / 2)));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0 : i / (float)steps;
                float x = a.X + (b.X - a.X) * t;
                float y = a.Y + (b.Y - a.Y) * t;
                g.FillEllipse(brush, x - size / 2, y - size / 2, size, size);
            }
        }
    }

    private void DrawShapeDraft(Graphics g)
    {
        using var brush = new SolidBrush(WithBrushAlpha(BrushColor));
        using var pen = new Pen(WithBrushAlpha(BrushColor), Math.Max(1, (float)BrushSize / 4));
        var rect = NormalizedRect(_shapeStart, _shapeCurrent);
        switch (_tool)
        {
            case RasterTool.Rectangle:
                g.FillRectangle(brush, rect);
                break;
            case RasterTool.Ellipse:
                g.FillEllipse(brush, rect);
                break;
            case RasterTool.Line:
                g.DrawLine(pen, _shapeStart, _shapeCurrent);
                break;
        }
    }

    private static RectangleF NormalizedRect(PointF a, PointF b) =>
        new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));

    private Color WithBrushAlpha(Color color)
    {
        int alpha = (int)Math.Clamp(Math.Round(color.A * Math.Clamp(BrushOpacity, 0, 1)), 0, 255);
        return Color.FromArgb(alpha, color.R, color.G, color.B);
    }

    // ---------------------------------------------------------------- interaction

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var layer = ActiveLayer;
        if (layer == null)
        {
            return;
        }

        var world = ScreenToWorld(e.Location);
        var layerPoint = ToLayerPoint(layer, world);

        switch (_tool)
        {
            case RasterTool.Brush:
            case RasterTool.Pencil:
            case RasterTool.Eraser:
                _stroking = true;
                _shaping = false;
                _liveSegments.Clear();
                _lastPoint = layerPoint;
                PaintStamp(layer, layerPoint, world);
                Invalidate();
                break;
            case RasterTool.Fill:
                FloodFill.Fill(layer.Image, (int)layerPoint.X, (int)layerPoint.Y,
                    WithBrushAlpha(BrushColor));
                _needsComposite = true;
                StrokeCommitted?.Invoke(this, EventArgs.Empty);
                Invalidate();
                break;
            case RasterTool.Eyedropper:
                {
                    var composite = EnsureComposite();
                    int x = Math.Clamp((int)world.X, 0, Math.Max(0, (composite?.Width ?? 1) - 1));
                    int y = Math.Clamp((int)world.Y, 0, Math.Max(0, (composite?.Height ?? 1) - 1));
                    if (composite != null)
                    {
                        EyedropperPicked?.Invoke(composite.GetPixel(x, y));
                    }

                    break;
                }

            case RasterTool.Rectangle:
            case RasterTool.Ellipse:
            case RasterTool.Line:
                _shaping = true;
                _shapeStart = layerPoint;
                _shapeCurrent = layerPoint;
                break;
            case RasterTool.Text:
                TextRequested?.Invoke(layerPoint);
                break;
            case RasterTool.Move:
                _stroking = true;
                _moveStartWorld = world;
                _moveStartOffsetX = layer.OffsetX;
                _moveStartOffsetY = layer.OffsetY;
                break;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var world = ScreenToWorld(e.Location);
        PointerMoved?.Invoke(world);
        var layer = ActiveLayer;
        if (layer == null)
        {
            return;
        }

        var layerPoint = ToLayerPoint(layer, world);

        if (_tool == RasterTool.Move && _stroking)
        {
            layer.OffsetX = _moveStartOffsetX + (int)Math.Round(world.X - _moveStartWorld.X);
            layer.OffsetY = _moveStartOffsetY + (int)Math.Round(world.Y - _moveStartWorld.Y);
            _needsComposite = true;
            Invalidate();
            return;
        }

        if (_shaping)
        {
            _shapeCurrent = layerPoint;
            Invalidate();
            return;
        }

        if (!_stroking || _tool is not (RasterTool.Brush or RasterTool.Pencil or RasterTool.Eraser))
        {
            return;
        }

        PaintSegment(layer, _lastPoint, layerPoint, world);
        _lastPoint = layerPoint;
        _needsComposite = true;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_shaping)
        {
            _shaping = false;
            var layer = ActiveLayer;
            if (layer != null)
            {
                CommitShape(layer);
                _needsComposite = true;
                StrokeCommitted?.Invoke(this, EventArgs.Empty);
            }

            Invalidate();
            return;
        }

        if (_stroking)
        {
            _stroking = false;
            _liveSegments.Clear();
            _needsComposite = true;
            StrokeCommitted?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    private void CommitShape(RasterLayer layer)
    {
        using var g = Graphics.FromImage(layer.Image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(WithBrushAlpha(BrushColor));
        using var pen = new Pen(WithBrushAlpha(BrushColor), Math.Max(1, (float)BrushSize / 4));
        var rect = NormalizedRect(_shapeStart, _shapeCurrent);
        switch (_tool)
        {
            case RasterTool.Rectangle:
                if (rect.Width > 0 && rect.Height > 0)
                {
                    g.FillRectangle(brush, rect);
                }

                break;
            case RasterTool.Ellipse:
                if (rect.Width > 0 && rect.Height > 0)
                {
                    g.FillEllipse(brush, rect);
                }

                break;
            case RasterTool.Line:
                g.DrawLine(pen, _shapeStart, _shapeCurrent);
                break;
        }
    }

    private PointF ToLayerPoint(RasterLayer layer, PointF world) =>
        new(world.X - layer.OffsetX, world.Y - layer.OffsetY);

    private void PaintStamp(RasterLayer layer, PointF layerPoint, PointF world)
    {
        float size = EffectiveSize();
        using var g = Graphics.FromImage(layer.Image);
        g.SmoothingMode = _tool == RasterTool.Pencil ? SmoothingMode.None : SmoothingMode.AntiAlias;
        if (_tool == RasterTool.Eraser)
        {
            // SourceCopy + transparent fill erases pixels to alpha 0.
            g.CompositingMode = CompositingMode.SourceCopy;
            using var eraseBrush = new SolidBrush(Color.Transparent);
            g.FillEllipse(eraseBrush, layerPoint.X - size / 2, layerPoint.Y - size / 2, size, size);
        }
        else
        {
            using var brush = new SolidBrush(WithBrushAlpha(BrushColor));
            if (_tool == RasterTool.Pencil)
            {
                g.FillRectangle(brush, layerPoint.X - size / 2, layerPoint.Y - size / 2, size, size);
            }
            else
            {
                g.FillEllipse(brush, layerPoint.X - size / 2, layerPoint.Y - size / 2, size, size);
            }

            _liveSegments.Add((world, world));
        }

        _needsComposite = true;
    }

    private void PaintSegment(RasterLayer layer, PointF fromLayer, PointF toLayer, PointF worldTo)
    {
        float size = EffectiveSize();
        using var g = Graphics.FromImage(layer.Image);
        g.SmoothingMode = _tool == RasterTool.Pencil ? SmoothingMode.None : SmoothingMode.AntiAlias;
        float length = (float)Math.Sqrt(
            (toLayer.X - fromLayer.X) * (toLayer.X - fromLayer.X)
            + (toLayer.Y - fromLayer.Y) * (toLayer.Y - fromLayer.Y));
        int steps = Math.Max(1, (int)(length / Math.Max(1, size / 2)));
        var worldFrom = new PointF(worldTo.X - (toLayer.X - fromLayer.X), worldTo.Y - (toLayer.Y - fromLayer.Y));

        for (int i = 0; i <= steps; i++)
        {
            float t = steps == 0 ? 0 : i / (float)steps;
            var p = new PointF(
                fromLayer.X + (toLayer.X - fromLayer.X) * t,
                fromLayer.Y + (toLayer.Y - fromLayer.Y) * t);
            if (_tool == RasterTool.Eraser)
            {
                var state = g.Save();
                g.CompositingMode = CompositingMode.SourceCopy;
                using var eraseBrush = new SolidBrush(Color.Transparent);
                g.FillEllipse(eraseBrush, p.X - size / 2, p.Y - size / 2, size, size);
                g.Restore(state);
            }
            else if (_tool == RasterTool.Pencil)
            {
                using var brush = new SolidBrush(WithBrushAlpha(BrushColor));
                g.FillRectangle(brush, p.X - size / 2, p.Y - size / 2, size, size);
            }
            else
            {
                using var brush = new SolidBrush(WithBrushAlpha(BrushColor));
                g.FillEllipse(brush, p.X - size / 2, p.Y - size / 2, size, size);
            }

            var wp = new PointF(
                worldFrom.X + (worldTo.X - worldFrom.X) * t,
                worldFrom.Y + (worldTo.Y - worldFrom.Y) * t);
            if (_tool != RasterTool.Eraser)
            {
                _liveSegments.Add((wp, wp));
            }
        }
    }

    private float EffectiveSize() => _tool switch
    {
        RasterTool.Pencil => Math.Max(1f, (float)BrushSize / 4),
        _ => Math.Max(1f, (float)BrushSize),
    };

    /// <summary>
    /// Commits text onto the active layer (called by hosts after a Text prompt).
    /// </summary>
    public void StampText(string text, PointF layerPoint)
    {
        var layer = ActiveLayer;
        if (layer == null || string.IsNullOrEmpty(text))
        {
            return;
        }

        using var g = Graphics.FromImage(layer.Image);
        using var font = new Font("Segoe UI", Math.Max(1, (float)TextSize));
        using var brush = new SolidBrush(WithBrushAlpha(BrushColor));
        g.DrawString(text, font, brush, layerPoint);
        _needsComposite = true;
        StrokeCommitted?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }
}
