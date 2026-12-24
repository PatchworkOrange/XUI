using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Xml.Linq;

namespace XUI.Diagrams;

/// <summary>
/// A node: a flowchart or basic shape with text, colors and an optional icon.
/// </summary>
public sealed class DiagramShape : DiagramItem
{
    private DiagramShapeKind _kind;
    private RectangleF _bounds = new(0, 0, 120, 60);
    private int _slot = -1;
    private Color _fill = Color.Empty;
    private Color _textColor = Color.Empty;
    private float _fontSize;
    private bool _bold;
    private string _glyph = "";

    public DiagramShape()
    {
    }

    public DiagramShape(DiagramShapeKind kind, string text, float x, float y, float width = 120, float height = 60)
    {
        _kind = kind;
        Text = text;
        _bounds = new RectangleF(x, y, width, height);
    }

    public DiagramShapeKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Changed();
        }
    }

    /// <summary>
    /// Position and size in diagram units (logical pixels at 100 %).
    /// </summary>
    public RectangleF Bounds
    {
        get => _bounds;
        set
        {
            _bounds = new RectangleF(value.X, value.Y, Math.Max(10, value.Width), Math.Max(10, value.Height));
            Changed();
        }
    }

    public float X
    {
        get => _bounds.X;
        set => Bounds = _bounds with { X = value };
    }

    public float Y
    {
        get => _bounds.Y;
        set => Bounds = _bounds with { Y = value };
    }

    public float Width
    {
        get => _bounds.Width;
        set => Bounds = _bounds with { Width = value };
    }

    public float Height
    {
        get => _bounds.Height;
        set => Bounds = _bounds with { Height = value };
    }

    /// <summary>
    /// Chart palette slot 0–7 for the fill (-1 = the theme surface).
    /// </summary>
    public int ColorSlot
    {
        get => _slot;
        set
        {
            _slot = Math.Clamp(value, -1, 7);
            Changed();
        }
    }

    /// <summary>
    /// Explicit fill (wins over ColorSlot).
    /// </summary>
    public Color FillColor
    {
        get => _fill;
        set
        {
            _fill = value;
            Changed();
        }
    }

    public Color TextColor
    {
        get => _textColor;
        set
        {
            _textColor = value;
            Changed();
        }
    }

    /// <summary>
    /// Points; 0 = the diagram's font size.
    /// </summary>
    public float FontSize
    {
        get => _fontSize;
        set
        {
            _fontSize = Math.Max(0, value);
            Changed();
        }
    }

    public bool Bold
    {
        get => _bold;
        set
        {
            _bold = value;
            Changed();
        }
    }

    /// <summary>
    /// Segoe Fluent Icons glyph drawn above the text ("E8A5"); empty = none.
    /// </summary>
    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            Changed();
        }
    }

    [Browsable(false)]
    public PointF Center => new(_bounds.X + _bounds.Width / 2, _bounds.Y + _bounds.Height / 2);

    /// <summary>
    /// The outline in diagram units.
    /// </summary>
    public GraphicsPath CreatePath() => DiagramGeometry.ShapePath(_kind, _bounds);

    /// <summary>
    /// A connection point in diagram units, and the direction a line leaves it.
    /// </summary>
    public (PointF Point, PointF Direction) Port(DiagramPort port)
    {
        var b = _bounds;
        return port switch
        {
            DiagramPort.Top => (new PointF(b.X + b.Width / 2, b.Y + (_kind == DiagramShapeKind.Triangle ? 0 : 0)), new PointF(0, -1)),
            DiagramPort.Right => (new PointF(
                b.Right - (_kind == DiagramShapeKind.Triangle ? b.Width / 4 : _kind == DiagramShapeKind.Parallelogram ? b.Width * 0.1f : 0),
                b.Y + b.Height / 2), new PointF(1, 0)),
            DiagramPort.Bottom => (new PointF(
                b.X + b.Width / 2,
                b.Bottom - (_kind == DiagramShapeKind.Document ? b.Height * 0.06f : 0)), new PointF(0, 1)),
            _ => (new PointF(
                b.X + (_kind == DiagramShapeKind.Triangle ? b.Width / 4 : _kind == DiagramShapeKind.Parallelogram ? b.Width * 0.1f : 0),
                b.Y + b.Height / 2), new PointF(-1, 0)),
        };
    }

    internal DiagramShape CloneShape() => (DiagramShape)MemberwiseClone();

    internal void CopyFrom(DiagramShape s)
    {
        _kind = s._kind;
        _bounds = s._bounds;
        _slot = s._slot;
        _fill = s._fill;
        _textColor = s._textColor;
        _fontSize = s._fontSize;
        _bold = s._bold;
        _glyph = s._glyph;
        SetTextQuiet(s.Text);
        SetStrokeQuiet(s.StrokeColor);
    }
}
