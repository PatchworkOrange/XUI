using System.Xml.Linq;

namespace XUI.Diagrams;

/// <summary>
/// A line between two shapes (or free points), with routing, arrowheads and a label.
/// </summary>
public sealed class DiagramConnector : DiagramItem
{
    private DiagramShape? _from;
    private DiagramShape? _to;
    private DiagramPort _fromPort = DiagramPort.Auto;
    private DiagramPort _toPort = DiagramPort.Auto;
    private PointF _fromPoint;
    private PointF _toPoint;
    private ConnectorRouting _routing = ConnectorRouting.Orthogonal;
    private ArrowStyle _start = ArrowStyle.None;
    private ArrowStyle _end = ArrowStyle.Filled;
    private bool _dashed;
    private float _width = 1.5f;

    public DiagramConnector()
    {
    }

    public DiagramConnector(DiagramShape from, DiagramShape to, string text = "")
    {
        _from = from;
        _to = to;
        Text = text;
    }

    public DiagramShape? From
    {
        get => _from;
        set
        {
            _from = value;
            Changed();
        }
    }

    public DiagramShape? To
    {
        get => _to;
        set
        {
            _to = value;
            Changed();
        }
    }

    public DiagramPort FromPort
    {
        get => _fromPort;
        set
        {
            _fromPort = value;
            Changed();
        }
    }

    public DiagramPort ToPort
    {
        get => _toPort;
        set
        {
            _toPort = value;
            Changed();
        }
    }

    /// <summary>
    /// The start when it isn't attached to a shape.
    /// </summary>
    public PointF FromPoint
    {
        get => _fromPoint;
        set
        {
            _fromPoint = value;
            Changed();
        }
    }

    public PointF ToPoint
    {
        get => _toPoint;
        set
        {
            _toPoint = value;
            Changed();
        }
    }

    public ConnectorRouting Routing
    {
        get => _routing;
        set
        {
            _routing = value;
            Changed();
        }
    }

    public ArrowStyle StartArrow
    {
        get => _start;
        set
        {
            _start = value;
            Changed();
        }
    }

    public ArrowStyle EndArrow
    {
        get => _end;
        set
        {
            _end = value;
            Changed();
        }
    }

    public bool Dashed
    {
        get => _dashed;
        set
        {
            _dashed = value;
            Changed();
        }
    }

    public float LineWidth
    {
        get => _width;
        set
        {
            _width = Math.Clamp(value, 0.5f, 8);
            Changed();
        }
    }

    /// <summary>
    /// The ports actually used (Auto picks the sides that face each other).
    /// </summary>
    public (DiagramPort From, DiagramPort To) ResolvedPorts()
    {
        var a = _from?.Center ?? _fromPoint;
        var b = _to?.Center ?? _toPoint;
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        bool horizontal = Math.Abs(dx) * ((_to?.Height ?? 1) + (_from?.Height ?? 1)) > Math.Abs(dy) * ((_to?.Width ?? 1) + (_from?.Width ?? 1));
        DiagramPort fp = horizontal ? (dx >= 0 ? DiagramPort.Right : DiagramPort.Left) : (dy >= 0 ? DiagramPort.Bottom : DiagramPort.Top);
        DiagramPort tp = horizontal ? (dx >= 0 ? DiagramPort.Left : DiagramPort.Right) : (dy >= 0 ? DiagramPort.Top : DiagramPort.Bottom);
        return (_fromPort == DiagramPort.Auto ? fp : _fromPort, _toPort == DiagramPort.Auto ? tp : _toPort);
    }

    /// <summary>
    /// The route in diagram units: the polyline (straight / orthogonal) or the 4 Bézier points (curved).
    /// </summary>
    public PointF[] Route()
    {
        var (fp, tp) = ResolvedPorts();
        var (s, ds) = _from != null ? _from.Port(fp) : (_fromPoint, Dir(_fromPoint, _to?.Center ?? _toPoint));
        var (e, de) = _to != null ? _to.Port(tp) : (_toPoint, Dir(_toPoint, _from?.Center ?? _fromPoint));
        return DiagramGeometry.Route(_routing, s, ds, e, de);
    }

    internal void CopyFrom(DiagramConnector c, Func<string?, DiagramShape?> resolve)
    {
        _from = resolve(c._from?.Id);
        _to = resolve(c._to?.Id);
        _fromPort = c._fromPort;
        _toPort = c._toPort;
        _fromPoint = c._fromPoint;
        _toPoint = c._toPoint;
        _routing = c._routing;
        _start = c._start;
        _end = c._end;
        _dashed = c._dashed;
        _width = c._width;
        SetTextQuiet(c.Text);
        SetStrokeQuiet(c.StrokeColor);
    }

    private static PointF Dir(PointF from, PointF to)
    {
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        return Math.Abs(dx) >= Math.Abs(dy) ? new PointF(Math.Sign(dx), 0) : new PointF(0, Math.Sign(dy));
    }
}
