using System.ComponentModel;
using XUI.Charts;
using XUI.Controls;
using XUI.Theming;

namespace XUI.Diagrams;

/// <summary>
/// Diagram editor: flowchart and basic shapes with text and icons, connectors (straight, orthogonal, curved) that
/// stay attached as shapes move, arrowheads and labels, snap to grid and alignment guides, resize handles, in-place
/// text editing, copy / paste, align and distribute, undo / redo, zoom and pan, tree layout, XML save / load and
/// PNG / SVG / PDF export. Pair it with an <see cref="XDiagramToolbox"/> to drag new shapes in. In the designer,
/// the smart tag's <b>Edit diagram…</b> draws the diagram itself.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XDiagramDesigner, XUI")]
[Design.SmartTag(nameof(ShowGrid), nameof(SnapToGrid), nameof(GridSize), nameof(ShowAlignmentGuides), nameof(Zoom), nameof(DefaultRouting), nameof(DefaultEndArrow), nameof(ReadOnly))]
[DefaultEvent(nameof(SelectionChanged)), DefaultProperty(nameof(DiagramData))]
[Description("Diagram editor: shapes, connectors, snapping, undo, layout and export.")]
public partial class XDiagram : XControl
{
    private readonly XScrollBar _vbar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private readonly XScrollBar _hbar = new()
    {
        Orientation = Orientation.Horizontal,
        Visible = false
    };

    private float _zoom = 1f;
    private float _scrollX;
    private float _scrollY; // device pixels: diagram point (0,0) appears at (-scrollX, -scrollY)
    private int _update;
    private bool _changedWhileUpdating;
    private int _nextShape = 1;
    private int _nextConnector = 1;
    private int _gridSize = 20;
    private bool _showGrid = true;
    private bool _snap = true;
    private bool _guides = true;
    private bool _readOnly;
    private ConnectorRouting _defaultRouting = ConnectorRouting.Orthogonal;
    private ArrowStyle _defaultEnd = ArrowStyle.Filled;
    private Color _canvas;
    private Color _gridColor;
    private string _diagramData = "";

    public XDiagram()
    {
        Shapes = new DiagramItemCollection<DiagramShape>(this);
        Connectors = new DiagramItemCollection<DiagramConnector>(this);
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
        AllowDrop = true;
        _vbar.Scroll += (_, _) =>
        {
            _scrollY = _vbar.Value;
            EndInlineEdit(true);
            Invalidate();
        };
        _hbar.Scroll += (_, _) =>
        {
            _scrollX = _hbar.Value;
            EndInlineEdit(true);
            Invalidate();
        };
        Controls.Add(_vbar);
        Controls.Add(_hbar);
    }

    protected override Size DefaultSize => new(600, 400);

    #region Events

    public event EventHandler? SelectionChanged;

    /// <summary>
    /// Raised after any change to the diagram (items added, removed, moved or edited).
    /// </summary>
    public event EventHandler? DiagramChanged;

    public event EventHandler<DiagramItemEventArgs>? ItemDoubleClick;

    /// <summary>
    /// Before a connector is created by dragging between shapes; set Cancel to refuse it.
    /// </summary>
    public event EventHandler<DiagramConnectingEventArgs>? Connecting;

    public event EventHandler<DiagramItemEventArgs>? ItemAdded;
    public event EventHandler? ZoomChanged;

    #endregion

    #region Items

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DiagramItemCollection<DiagramShape> Shapes { get; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DiagramItemCollection<DiagramConnector> Connectors { get; }

    /// <summary>
    /// The diagram as XML (smart tag: Edit diagram…). Setting it replaces everything.
    /// </summary>
    [Category("Data"), Browsable(false), EditorBrowsable(EditorBrowsableState.Advanced), Localizable(true), DefaultValue("")]
    public string DiagramData
    {
        get => _diagramData;
        set
        {
            _diagramData = value ?? "";
            LoadXml(_diagramData, clearUndo: true);
        }
    }

    /// <summary>
    /// The current diagram as XML.
    /// </summary>
    public string SaveXml() => DiagramXml.Save(Shapes, Connectors);

    /// <summary>
    /// Replaces the diagram with XML from <see cref="SaveXml"/>.
    /// </summary>
    public void LoadXml(string xml) => LoadXml(xml, clearUndo: true);

    private void LoadXml(string xml, bool clearUndo)
    {
        EndInlineEdit(true);
        BeginUpdate();
        Shapes.Clear();
        Connectors.Clear();
        _selection.Clear();
        if (!string.IsNullOrWhiteSpace(xml))
        {
            var (shapes, conns) = DiagramXml.Load(xml);
            Shapes.AddRange(shapes);
            Connectors.AddRange(conns);
        }

        EndUpdate();
        if (clearUndo)
        {
            ClearUndo();
        }

        UpdateScrollBars();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public DiagramShape AddShape(DiagramShapeKind kind, string text, float x, float y, float width = 120, float height = 60)
    {
        var s = new DiagramShape(kind, text, x, y, width, height);
        Shapes.Add(s);
        return s;
    }

    public DiagramConnector Connect(DiagramShape from, DiagramShape to, string text = "")
    {
        var c = new DiagramConnector(from, to, text)
        {
            Routing = _defaultRouting,
            EndArrow = _defaultEnd
        };
        Connectors.Add(c);
        return c;
    }

    public DiagramShape? FindShape(string id) => Shapes.FirstOrDefault(s => s.Id == id);

    /// <summary>
    /// Connectors that start or end at a shape.
    /// </summary>
    public IEnumerable<DiagramConnector> ConnectorsOf(DiagramShape s) => Connectors.Where(c => c.From == s || c.To == s);

    public void BeginUpdate() => _update++;

    public void EndUpdate()
    {
        if (_update > 0 && --_update == 0 && _changedWhileUpdating)
        {
            _changedWhileUpdating = false;
            RaiseChanged();
        }
    }

    internal void Attach(DiagramItem item)
    {
        item.Owner = this;
        if (item is DiagramShape s)
        {
            if (s.Id.Length == 0 || Shapes.Any(x => x != s && x.Id == s.Id))
            {
                s.Id = NextId("s", ref _nextShape, id => Shapes.Any(x => x.Id == id));
            }
        }
        else if (item.Id.Length == 0 || Connectors.Any(x => x != item && x.Id == item.Id))
        {
            item.Id = NextId("c", ref _nextConnector, id => Connectors.Any(x => x.Id == id));
        }

        if (_update == 0)
        {
            ItemAdded?.Invoke(this, new DiagramItemEventArgs(item));
        }
    }

    private static string NextId(string prefix, ref int next, Func<string, bool> taken)
    {
        string id;
        do
        {
            id = prefix + next++;
        }
        while (taken(id));
        return id;
    }

    internal void Detach(DiagramItem item)
    {
        item.Owner = null;
        _selection.Remove(item);
        if (item is DiagramShape s)
        {
            foreach (var c in Connectors.Where(c => c.From == s || c.To == s).ToList())
            {
                // keep the connector, loose at the point it was attached to
                if (c.From == s)
                {
                    var p = c.Route()[0];
                    c.From = null;
                    c.FromPoint = p;
                }

                if (c.To == s)
                {
                    var p = c.Route()[^1];
                    c.To = null;
                    c.ToPoint = p;
                }
            }
        }
    }

    internal void OnItemChanged(DiagramItem item) => RaiseChanged();
    internal void OnStructureChanged() => RaiseChanged();

    private void RaiseChanged()
    {
        if (_update > 0)
        {
            _changedWhileUpdating = true;
            return;
        }

        UpdateScrollBars();
        Invalidate();
        DiagramChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion

    #region Properties

    [Category("Behavior"), DefaultValue(20), Description("Grid spacing in diagram units.")]
    public int GridSize
    {
        get => _gridSize;
        set
        {
            _gridSize = Math.Clamp(value, 2, 200);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowGrid
    {
        get => _showGrid;
        set
        {
            _showGrid = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Moving and resizing snap to the grid (hold Alt to move freely).")]
    public bool SnapToGrid
    {
        get => _snap;
        set => _snap = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("While moving, line edges and centers up with other shapes and show guides.")]
    public bool ShowAlignmentGuides
    {
        get => _guides;
        set => _guides = value;
    }

    [Category("Behavior"), DefaultValue(false), Description("View only: selection and zoom still work.")]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            EndInlineEdit(true);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(ConnectorRouting.Orthogonal), Description("Routing for connectors drawn by dragging.")]
    public ConnectorRouting DefaultRouting
    {
        get => _defaultRouting;
        set => _defaultRouting = value;
    }

    [Category("Behavior"), DefaultValue(ArrowStyle.Filled), Description("End arrow for connectors drawn by dragging.")]
    public ArrowStyle DefaultEndArrow
    {
        get => _defaultEnd;
        set => _defaultEnd = value;
    }

    [Category("Appearance"), DefaultValue(1f), Description("1 = 100 %. Ctrl+wheel zooms at the mouse.")]
    public float Zoom
    {
        get => _zoom;
        set => SetZoom(value, new Point(Width / 2, Height / 2));
    }

    [Category("Appearance"), Description("Canvas background (empty = theme).")]
    public Color CanvasColor
    {
        get => _canvas;
        set
        {
            _canvas = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeCanvasColor() => !_canvas.IsEmpty;
    private void ResetCanvasColor() => CanvasColor = Color.Empty;

    [Category("Appearance"), Description("Grid dots (empty = theme).")]
    public Color GridColor
    {
        get => _gridColor;
        set
        {
            _gridColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeGridColor() => !_gridColor.IsEmpty;
    private void ResetGridColor() => GridColor = Color.Empty;

    internal Color Canvas => _canvas.IsEmpty ? Theme.Surface : _canvas;
    private Color GridDots => _gridColor.IsEmpty ? ColorUtil.Blend(Canvas, Theme.Text, Theme.IsDark ? 0.18f : 0.16f) : _gridColor;

    #endregion

    #region Coordinates and scrolling

    private float Z => _zoom * DeviceDpi / 96f;

    private int BarW => S(12);
    private Rectangle View => new(0, 0, Width - (_vbar.Visible ? BarW : 0), Height - (_hbar.Visible ? BarW : 0));

    /// <summary>
    /// Diagram units → client pixels.
    /// </summary>
    public PointF ToClient(PointF d) => new(d.X * Z - _scrollX, d.Y * Z - _scrollY);

    /// <summary>
    /// Client pixels → diagram units.
    /// </summary>
    public PointF ToDiagram(Point p) => new((p.X + _scrollX) / Z, (p.Y + _scrollY) / Z);

    public RectangleF ToClient(RectangleF d) => new(d.X * Z - _scrollX, d.Y * Z - _scrollY, d.Width * Z, d.Height * Z);

    /// <summary>
    /// Everything in the diagram (diagram units).
    /// </summary>
    public RectangleF ContentBounds()
    {
        RectangleF? r = null;
        foreach (var s in Shapes)
        {
            r = r is { } a ? RectangleF.Union(a, s.Bounds) : s.Bounds;
        }

        foreach (var c in Connectors)
        {
            foreach (var p in c.Route())
            {
                var pr = new RectangleF(p.X, p.Y, 0.1f, 0.1f);
                r = r is { } a ? RectangleF.Union(a, pr) : pr;
            }
        }

        return r ?? RectangleF.Empty;
    }

    private void SetZoom(float value, Point anchor)
    {
        value = Math.Clamp(value, 0.1f, 4f);
        if (Math.Abs(value - _zoom) < 0.0001f)
        {
            return;
        }

        var d = ToDiagram(anchor);
        _zoom = value;
        _scrollX = d.X * Z - anchor.X;
        _scrollY = d.Y * Z - anchor.Y;
        EndInlineEdit(true);
        UpdateScrollBars();
        Invalidate();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Zooms and scrolls so the whole diagram fits.
    /// </summary>
    public void ZoomToFit()
    {
        EndInlineEdit(true);
        var c = ContentBounds();
        if (c.IsEmpty)
        {
            _zoom = 1;
            _scrollX = _scrollY = 0;
            UpdateScrollBars();
            Invalidate();
            return;
        }

        float k = DeviceDpi / 96f;
        float margin = S(30);
        _zoom = Math.Clamp(Math.Min((Width - 2 * margin) / (c.Width * k), (Height - 2 * margin) / (c.Height * k)), 0.1f, 2f);
        _scrollX = c.X * Z - (Width - c.Width * Z) / 2;
        _scrollY = c.Y * Z - (Height - c.Height * Z) / 2;
        UpdateScrollBars();
        Invalidate();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Scrolls so a shape is in view.
    /// </summary>
    public void ScrollIntoView(DiagramShape s)
    {
        var r = ToClient(s.Bounds);
        var v = View;
        if (r.Left < 0)
        {
            _scrollX += r.Left - S(20);
        }
        else if (r.Right > v.Width)
        {
            _scrollX += r.Right - v.Width + S(20);
        }

        if (r.Top < 0)
        {
            _scrollY += r.Top - S(20);
        }
        else if (r.Bottom > v.Height)
        {
            _scrollY += r.Bottom - v.Height + S(20);
        }

        UpdateScrollBars();
        Invalidate();
    }

    private void UpdateScrollBars()
    {
        if (!IsHandleCreated && Width == 0)
        {
            return;
        }

        var c = ContentBounds();
        float margin = S(80);
        // the scroll range covers the content and the current view, so panning past the edge never jumps
        float minX = Math.Min(c.Left * Z - margin, _scrollX);
        float maxX = Math.Max(c.Right * Z + margin, _scrollX + Width);
        float minY = Math.Min(c.Top * Z - margin, _scrollY);
        float maxY = Math.Max(c.Bottom * Z + margin, _scrollY + Height);
        bool needH = maxX - minX > Width + 1;
        bool needV = maxY - minY > Height + 1;
        _hbar.Visible = needH;
        _vbar.Visible = needV;
        if (needV)
        {
            _vbar.SetBounds(Width - BarW, 0, BarW, Height - (needH ? BarW : 0));
            _vbar.Minimum = (int)minY;
            _vbar.Maximum = (int)maxY;
            _vbar.LargeChange = Math.Max(1, View.Height);
            _vbar.SmallChange = S(40);
            _vbar.Value = (int)Math.Clamp(_scrollY, minY, Math.Max(minY, maxY - View.Height));
        }

        if (needH)
        {
            _hbar.SetBounds(0, Height - BarW, Width - (needV ? BarW : 0), BarW);
            _hbar.Minimum = (int)minX;
            _hbar.Maximum = (int)maxX;
            _hbar.LargeChange = Math.Max(1, View.Width);
            _hbar.SmallChange = S(40);
            _hbar.Value = (int)Math.Clamp(_scrollX, minX, Math.Max(minX, maxX - View.Width));
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateScrollBars();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateScrollBars();
    }

    #endregion

    #region Painting

    internal DiagramRenderer CreateRenderer(Graphics? g, float scale, PointF offset)
    {
        var r = new DiagramRenderer(Theme, Font, scale, offset) { Canvas = Canvas };
        return r;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(Canvas))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        var view = View;
        g.SetClip(view);
        if (_showGrid)
        {
            PaintGrid(g, view);
        }

        var canvas = new ChartCanvas(g, DeviceDpi);
        var r = CreateRenderer(g, Z, new PointF(-_scrollX, -_scrollY));
        r.Selected = _selection;
        r.Hot = _drag == DragMode.None ? _hot : null;
        r.Editing = _editItem;
        r.Render(canvas, Shapes, Connectors);
        r.Dispose();
        PaintOverlay(g, t);
        g.ResetClip();
        if (_vbar.Visible && _hbar.Visible)
        {
            using (var cb = new SolidBrush(t.Surface))
            {
                g.FillRectangle(cb, Width - BarW, Height - BarW, BarW, BarW);
            }
        }
    }

    private void PaintGrid(Graphics g, Rectangle view)
    {
        float step = _gridSize * Z;
        if (step < 5)
        {
            return;
        }

        var tl = ToDiagram(Point.Empty);
        float x0 = (float)Math.Floor(tl.X / _gridSize) * _gridSize;
        float y0 = (float)Math.Floor(tl.Y / _gridSize) * _gridSize;
        int major = 5;
        using var dot = new SolidBrush(GridDots);
        using var majorDot = new SolidBrush(ColorUtil.Blend(GridDots, Theme.Text, 0.25f));
        float size = Math.Max(1.2f, S(1.6f));
        for (float y = y0; ToClient(new PointF(0, y)).Y < view.Bottom; y += _gridSize)
        {
            for (float x = x0; ToClient(new PointF(x, 0)).X < view.Right; x += _gridSize)
            {
                var p = ToClient(new PointF(x, y));
                bool isMajor = Math.Abs(Math.Round(x / _gridSize) % major) < 0.5 && Math.Abs(Math.Round(y / _gridSize) % major) < 0.5;
                g.FillRectangle(isMajor ? majorDot : dot, p.X - size / 2, p.Y - size / 2, size, size);
            }
        }
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            EndInlineEdit(true);
        }

        base.Dispose(disposing);
    }
}
