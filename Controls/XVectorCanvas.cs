using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Vector;

namespace XUI.Controls;

/// <summary>
/// Interactive vector-drawing canvas: artboard with grid, zoom/pan, shape tools
/// (select/rect/ellipse/line/polygon/star/pencil/text), drag-to-create and
/// drag-to-move editing, and a dashed selection outline. Shapes are
/// <see cref="VecShape"/>s rendered via <see cref="ShapeRenderer"/>.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(ActiveTool), nameof(Zoom), nameof(ShowGrid), nameof(DefaultFill))]
[Description("Interactive vector drawing canvas with shape tools and zoom/pan.")]
public class XVectorCanvas : XControl
{
    private List<VecShape> _shapes = [];
    private VecShape? _selected;
    private VecShape? _draft;
    private VecPoint _draftStart;
    private VecShape? _dragShape;
    private VecPoint _dragStart;
    private List<VecPoint>? _dragOrigPoints;
    private bool _drawing;

    private VectorTool _tool = VectorTool.Select;
    private double _zoom = 1;
    private double _panX = 24;
    private double _panY = 24;
    private bool _showGrid = true;

    public XVectorCanvas()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
    }

    protected override Size DefaultSize => new(800, 600);

    // ---------------------------------------------------------------- properties

    public IReadOnlyList<VecShape> Shapes => _shapes;

    public void SetShapes(IEnumerable<VecShape> shapes)
    {
        _shapes = shapes.ToList();
        if (_selected != null && !_shapes.Contains(_selected))
        {
            SelectShape(null);
        }

        Invalidate();
    }

    [Category("Behavior"), DefaultValue(VectorTool.Select)]
    [Description("Active drawing tool.")]
    public VectorTool ActiveTool
    {
        get => _tool;
        set
        {
            _tool = value;
            _draft = null;
            _drawing = false;
            Cursor = value == VectorTool.Select ? Cursors.Default : Cursors.Cross;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(1.0)]
    [Description("Zoom factor (world units to screen pixels).")]
    public double Zoom
    {
        get => _zoom;
        set
        {
            _zoom = Math.Clamp(value, 0.05, 16);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(24.0)]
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

    [Category("Appearance"), DefaultValue(24.0)]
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

    [Category("Appearance"), DefaultValue(1200.0)]
    [Description("Artboard width in world units.")]
    public double ArtboardWidth { get; set; } = 1200;

    [Category("Appearance"), DefaultValue(800.0)]
    [Description("Artboard height in world units.")]
    public double ArtboardHeight { get; set; } = 800;

    [Category("Appearance"), DefaultValue(true)]
    [Description("Draw the alignment grid on the artboard.")]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(20.0)]
    [Description("Grid spacing in world units.")]
    public double GridSpacing { get; set; } = 20;

    [Category("Appearance"), DefaultValue(typeof(Color), "70, 130, 200")]
    [Description("Fill color applied to newly created shapes.")]
    public Color DefaultFill { get; set; } = Color.FromArgb(70, 130, 200);

    [Category("Appearance"), DefaultValue(typeof(Color), "0, 0, 0")]
    [Description("Stroke color applied to newly created shapes.")]
    public Color DefaultStroke { get; set; } = Color.Black;

    [Category("Appearance"), DefaultValue(2.0)]
    [Description("Stroke width applied to newly created shapes.")]
    public double DefaultStrokeWidth { get; set; } = 2;

    [Category("Behavior"), DefaultValue(0)]
    [Description("Layer index assigned to newly created shapes.")]
    public int DefaultLayerIndex
 { get; set; }

    [Browsable(false)]
    public VecShape? SelectedShape => _selected;

    public event Action<VecShape?>? SelectionChanged;
    public event Action<VecShape>? ShapeAdded;
    public event EventHandler? ShapesChanged;

    /// <summary>
    /// Raised when the Text tool is clicked; the host supplies the text.
    /// </summary>
    public event Action<VecPoint>? TextRequested;

    public event Action<VecPoint>? PointerMoved;

    // ---------------------------------------------------------------- view transforms

    public VecPoint ScreenToWorld(Point screen) =>
        new((screen.X - _panX) / _zoom, (screen.Y - _panY) / _zoom);

    public PointF WorldToScreen(VecPoint world) =>
        new((float)(world.X * _zoom + _panX), (float)(world.Y * _zoom + _panY));

    public void FitToContent()
    {
        if (_shapes.Count == 0)
        {
            Zoom = 1;
            PanX = 24;
            PanY = 24;
            return;
        }

        double minX = double.MaxValue;
        double minY = double.MaxValue;
        double maxX = double.MinValue;
        double maxY = double.MinValue;
        foreach (var shape in _shapes)
        {
            var (x, y, w, h) = ShapeGeometry.BoundsOf(shape);
            minX = Math.Min(minX, x);
            minY = Math.Min(minY, y);
            maxX = Math.Max(maxX, x + w);
            maxY = Math.Max(maxY, y + h);
        }

        double contentW = Math.Max(1, maxX - minX);
        double contentH = Math.Max(1, maxY - minY);
        double zoom = Math.Min(Width / contentW, Height / contentH) * 0.9;
        Zoom = Math.Clamp(zoom, 0.05, 16);
        PanX = (Width - contentW * _zoom) / 2 - minX * _zoom;
        PanY = (Height - contentH * _zoom) / 2 - minY * _zoom;
        Invalidate();
    }

    public void SelectShape(VecShape? shape)
    {
        if (ReferenceEquals(_selected, shape))
        {
            return;
        }

        _selected = shape;
        SelectionChanged?.Invoke(shape);
        Invalidate();
    }

    // ---------------------------------------------------------------- painting

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        using (var bg = new SolidBrush(Theme.Window))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var state = g.Save();
        try
        {
            g.TranslateTransform((float)_panX, (float)_panY);
            g.ScaleTransform((float)_zoom, (float)_zoom);

            var artboard = new RectangleF(0, 0, (float)ArtboardWidth, (float)ArtboardHeight);
            using (var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
            {
                g.FillRectangle(shadow, artboard.X + 3, artboard.Y + 4, artboard.Width, artboard.Height);
            }

            using (var white = new SolidBrush(Color.White))
            {
                g.FillRectangle(white, artboard);
            }

            using (var borderPen = new Pen(Theme.Border, (float)(1 / _zoom)))
            {
                g.DrawRectangle(borderPen, artboard.X, artboard.Y, artboard.Width, artboard.Height);
            }

            if (_showGrid && GridSpacing > 0)
            {
                using var gridPen = new Pen(Color.FromArgb(45, Theme.Border));
                for (double x = GridSpacing; x < ArtboardWidth; x += GridSpacing)
                {
                    g.DrawLine(gridPen, (float)x, 0, (float)x, (float)ArtboardHeight);
                }

                for (double y = GridSpacing; y < ArtboardHeight; y += GridSpacing)
                {
                    g.DrawLine(gridPen, 0, (float)y, (float)ArtboardWidth, (float)y);
                }
            }

            foreach (var shape in _shapes)
            {
                ShapeRenderer.Draw(g, shape);
            }

            if (_draft != null)
            {
                ShapeRenderer.Draw(g, _draft);
            }

            if (_selected != null && _shapes.Contains(_selected))
            {
                DrawSelection(g, _selected);
            }
        }
        finally
        {
            g.Restore(state);
        }
    }

    private void DrawSelection(Graphics g, VecShape shape)
    {
        var (x, y, w, h) = ShapeGeometry.BoundsOf(shape);
        double pad = 6 / _zoom;
        var rect = new RectangleF((float)(x - pad), (float)(y - pad), (float)(w + pad * 2), (float)(h + pad * 2));
        using var pen = new Pen(Theme.Accent, (float)(1.5 / _zoom)) { DashStyle = DashStyle.Dash };
        g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);

        float handle = (float)(7 / _zoom);
        using var brush = new SolidBrush(Theme.Surface);
        using var handlePen = new Pen(Theme.Accent, (float)(1.2 / _zoom));
        foreach (var (hx, hy) in new[]
        {
            (rect.Left, rect.Top), (rect.Right, rect.Top),
            (rect.Left, rect.Bottom), (rect.Right, rect.Bottom),
            (rect.Left + rect.Width / 2, rect.Top), (rect.Left + rect.Width / 2, rect.Bottom),
            (rect.Left, rect.Top + rect.Height / 2), (rect.Right, rect.Top + rect.Height / 2),
        })
        {
            var hr = new RectangleF(hx - handle / 2, hy - handle / 2, handle, handle);
            g.FillRectangle(brush, hr);
            g.DrawRectangle(handlePen, hr.X, hr.Y, hr.Width, hr.Height);
        }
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

        var world = ScreenToWorld(e.Location);

        switch (_tool)
        {
            case VectorTool.Select:
                {
                    var hit = TopmostHit(world);
                    SelectShape(hit);
                    if (hit != null)
                    {
                        _dragShape = hit;
                        _dragStart = world;
                        _dragOrigPoints = new List<VecPoint>(hit.Points);
                    }
                    else
                    {
                        _dragShape = null;
                    }

                    break;
                }

            case VectorTool.Rectangle:
                _draft = ShapeGeometry.CreateRectangle(world, world);
                _draftStart = world;
                _drawing = true;
                break;
            case VectorTool.Ellipse:
                _draft = ShapeGeometry.CreateEllipse(world, world);
                _draftStart = world;
                _drawing = true;
                break;
            case VectorTool.Line:
                _draft = ShapeGeometry.CreateLine(world, world);
                _draftStart = world;
                _drawing = true;
                break;
            case VectorTool.Polygon:
                _draft = ShapeGeometry.CreatePolygon(world, 0, sides: 6);
                _draftStart = world;
                _drawing = true;
                break;
            case VectorTool.Star:
                _draft = ShapeGeometry.CreateStar(world, 0);
                _draftStart = world;
                _drawing = true;
                break;
            case VectorTool.Pencil:
                _draft = new VecShape
                {
                    Kind = ShapeKind.Path,
                    Name = "Path",
                    Closed = false,
                    Points = [world],
                };
                _drawing = true;
                break;
            case VectorTool.Text:
                TextRequested?.Invoke(world);
                break;
        }

        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var world = ScreenToWorld(e.Location);
        PointerMoved?.Invoke(world);

        if (_tool == VectorTool.Select && _dragShape != null && _dragOrigPoints != null)
        {
            double dx = world.X - _dragStart.X;
            double dy = world.Y - _dragStart.Y;
            for (int i = 0; i < _dragOrigPoints.Count && i < _dragShape.Points.Count; i++)
            {
                _dragShape.Points[i] = new VecPoint(_dragOrigPoints[i].X + dx, _dragOrigPoints[i].Y + dy);
            }

            Invalidate();
            return;
        }

        if (!_drawing || _draft == null)
        {
            return;
        }

        switch (_tool)
        {
            case VectorTool.Rectangle:
            case VectorTool.Ellipse:
            case VectorTool.Line:
                if (_draft.Points.Count >= 2)
                {
                    _draft.Points[1] = world;
                }

                break;
            case VectorTool.Polygon:
                {
                    double radius = Distance(_draftStart, world);
                    var fresh = ShapeGeometry.CreatePolygon(_draftStart, radius, sides: 6);
                    _draft.Points = fresh.Points;
                    break;
                }

            case VectorTool.Star:
                {
                    double radius = Distance(_draftStart, world);
                    var fresh = ShapeGeometry.CreateStar(_draftStart, radius);
                    _draft.Points = fresh.Points;
                    break;
                }

            case VectorTool.Pencil:
                {
                    var last = _draft.Points[^1];
                    if (Distance(last, world) > 2 / _zoom)
                    {
                        _draft.Points.Add(world);
                    }

                    break;
                }
        }

        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_tool == VectorTool.Select && _dragShape != null)
        {
            _dragShape = null;
            _dragOrigPoints = null;
            ShapesChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
            return;
        }

        if (!_drawing || _draft == null)
        {
            return;
        }

        _drawing = false;
        var finished = _draft;
        _draft = null;

        if (!IsMeaningful(finished))
        {
            Invalidate();
            return;
        }

        finished.Fill = DefaultFill;
        finished.Stroke = DefaultStroke;
        finished.StrokeWidth = DefaultStrokeWidth;
        finished.LayerIndex = DefaultLayerIndex;
        _shapes.Add(finished);
        SelectShape(finished);
        ShapeAdded?.Invoke(finished);
        ShapesChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape)
        {
            if (_dragShape != null && _dragOrigPoints != null)
            {
                _dragShape.Points = new List<VecPoint>(_dragOrigPoints);
            }

            _dragShape = null;
            _dragOrigPoints = null;
            _draft = null;
            _drawing = false;
            Invalidate();
        }
    }

    private bool IsMeaningful(VecShape shape)
    {
        var (_, _, w, h) = ShapeGeometry.BoundsOf(shape);
        return shape.Kind switch
        {
            ShapeKind.Path => shape.Points.Count >= 2,
            ShapeKind.Line => w + h > 1,
            _ => w > 1 && h > 1,
        };
    }

    private VecShape? TopmostHit(VecPoint world)
    {
        double tolerance = 6 / _zoom;
        for (int i = _shapes.Count - 1; i >= 0; i--)
        {
            if (ShapeGeometry.HitTest(_shapes[i], world, tolerance))
            {
                return _shapes[i];
            }
        }

        return null;
    }

    private static double Distance(VecPoint a, VecPoint b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
