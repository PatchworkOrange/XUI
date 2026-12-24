using System.Collections.ObjectModel;
using System.ComponentModel;
using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;

namespace XUI.Diagrams;

/// <summary>
/// The shape palette for an <see cref="XDiagram"/>: drag a tile onto the diagram (or click it to add one in the
/// middle of the view). Uses the built-in basic and flowchart shapes, or your own <see cref="Templates"/>.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Diagram), nameof(TileSize), nameof(ShowCaptions), nameof(Templates))]
[DefaultProperty(nameof(Diagram))]
[Description("Shape palette to drag shapes onto an XDiagram.")]
public class XDiagramToolbox : XControl
{
    private readonly Collection<ShapeTemplate> _templates = [];
    private readonly List<ShapeTemplate> _defaults = ShapeTemplate.Defaults();

    private readonly XScrollBar _bar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private int _tile = 64;
    private int _scroll;
    private int _hot = -1;
    private bool _captions = true;
    private XDiagram? _diagram;
    private readonly List<(Rectangle Bounds, ShapeTemplate Template)> _tiles = [];
    private int _contentH;
    private Point _press;
    private ShapeTemplate? _pressed;

    public XDiagramToolbox()
    {
        SetStyle(ControlStyles.Selectable, false);
        AnimationDuration = 0;
        _bar.Scroll += (_, _) =>
        {
            _scroll = _bar.Value;
            Invalidate();
        };
        Controls.Add(_bar);
    }

    protected override Size DefaultSize => new(170, 400);

    [Category("Behavior"), DefaultValue(null), Description("Clicking a tile adds the shape to this diagram.")]
    public XDiagram? Diagram
    {
        get => _diagram;
        set => _diagram = value;
    }

    /// <summary>
    /// Your own shapes; when empty the built-in basic and flowchart shapes are shown.
    /// </summary>
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content), MergableProperty(false)]
    public Collection<ShapeTemplate> Templates => _templates;

    [Browsable(false)]
    public IReadOnlyList<ShapeTemplate> ShownTemplates => _templates.Count > 0 ? _templates : _defaults;

    [Category("Layout"), DefaultValue(64)]
    public int TileSize
    {
        get => _tile;
        set
        {
            _tile = Math.Clamp(value, 32, 160);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowCaptions
    {
        get => _captions;
        set
        {
            _captions = value;
            Invalidate();
        }
    }

    private int HeaderH => Font.Height + S(10);

    private void LayoutTiles()
    {
        _tiles.Clear();
        int tw = S(_tile);
        int th = tw + (_captions ? Font.Height : 0);
        int gap = S(6);
        int x0 = S(8);
        int y = S(6) - _scroll;
        int width = Width - (_bar.Visible ? S(12) : 0) - x0;
        int cols = Math.Max(1, (width + gap) / (tw + gap));
        foreach (var group in ShownTemplates.GroupBy(t => t.Group))
        {
            y += HeaderH;
            int i = 0;
            foreach (var t in group)
            {
                _tiles.Add((new Rectangle(x0 + i % cols * (tw + gap), y + i / cols * (th + gap), tw, th), t));
                i++;
            }

            y += (i + cols - 1) / cols * (th + gap) + S(4);
        }

        _contentH = y + _scroll;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateBar();
    }

    private void UpdateBar()
    {
        LayoutTiles();
        bool need = _contentH > Height;
        _bar.Visible = need;
        if (need)
        {
            _bar.SetBounds(Width - S(12), 0, S(12), Height);
            _bar.Maximum = _contentH;
            _bar.LargeChange = Math.Max(1, Height);
            _bar.SmallChange = S(40);
        }

        _scroll = need ? Math.Clamp(_scroll, 0, Math.Max(0, _contentH - Height)) : 0;
        if (need)
        {
            _bar.Value = _scroll;
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.Surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        LayoutTiles();
        string? group = null;
        var canvas = new ChartCanvas(g, DeviceDpi);
        var r = new DiagramRenderer(t, Font, 1, PointF.Empty) { Canvas = t.Surface };
        for (int i = 0; i < _tiles.Count; i++)
        {
            var (rc, tp) = _tiles[i];
            if (tp.Group != group)
            {
                group = tp.Group;
                TextRenderer.DrawText(
                    g,
                    group,
                    Font,
                    new Rectangle(S(8), rc.Top - HeaderH, Width - S(16), HeaderH),
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            if (rc.Bottom < 0 || rc.Top > Height)
            {
                continue;
            }

            if (i == _hot)
            {
                Painter.FillShape(g, t.SurfaceHover, rc, S(6), CornerShape);
            }

            int box = S(_tile) - S(14);
            float k = Math.Min(box / tp.Width, box / tp.Height);
            var shape = new DiagramShape(tp.Kind, "", 0, 0, tp.Width, tp.Height)
            {
                ColorSlot = tp.ColorSlot,
                Glyph = tp.Glyph
            };
            r.Scale = k;
            r.Offset = new PointF(rc.Left + (rc.Width - tp.Width * k) / 2, rc.Top + S(7) + (box - tp.Height * k) / 2);
            if (tp.Kind == DiagramShapeKind.Text)
            {
                TextRenderer.DrawText(
                    g,
                    "Aa",
                    Font,
                    new Rectangle(rc.Left, rc.Top, rc.Width, S(_tile)),
                    t.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            else
            {
                r.DrawShape(canvas, shape);
            }

            if (_captions)
            {
                TextRenderer.DrawText(
                    g,
                    tp.Name,
                    Font,
                    new Rectangle(rc.Left - S(4), rc.Top + S(_tile) - S(2), rc.Width + S(8), Font.Height),
                    t.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        r.Dispose();
    }

    private int TileAt(Point p) => _tiles.FindIndex(x => x.Bounds.Contains(p));

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_pressed != null
            && e.Button == MouseButtons.Left
            && (Math.Abs(e.X - _press.X) > SystemInformation.DragSize.Width
                || Math.Abs(e.Y - _press.Y) > SystemInformation.DragSize.Height))
        {
            var t = _pressed;
            _pressed = null;
            DoDragDrop(new DataObject(XDiagram.DragFormat, t), DragDropEffects.Copy);
            return;
        }

        int h = TileAt(e.Location);
        if (h != _hot)
        {
            _hot = h;
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int i = TileAt(e.Location);
        if (i >= 0 && e.Button == MouseButtons.Left)
        {
            _pressed = _tiles[i].Template;
            _press = e.Location;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_pressed is { } t && _diagram is { ReadOnly: false } d && TileAt(e.Location) >= 0)
        {
            // click: add it in the middle of the diagram's view
            var center = d.ToDiagram(new Point(d.Width / 2, d.Height / 2));
            d.AddFromTemplate(t, center);
            d.Focus();
        }

        _pressed = null;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_bar.Visible)
        {
            return;
        }

        _scroll = Math.Clamp(_scroll - Math.Sign(e.Delta) * S(48), 0, Math.Max(0, _contentH - Height));
        _bar.Value = _scroll;
        Invalidate();
    }
}
