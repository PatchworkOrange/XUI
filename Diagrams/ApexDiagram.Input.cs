using System.ComponentModel;
using XUI.Charts;
using XUI.Controls;
using XUI.Theming;

namespace XUI.Diagrams;

public partial class XDiagram
{
    internal const string DragFormat = "XUI.DiagramShapeKind";

    #region Selection

    private readonly HashSet<DiagramItem> _selection = [];

    private DiagramItem? _hot;

    /// <summary>
    /// The selected shapes and connectors.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyCollection<DiagramItem> SelectedItems => _selection;

    [Browsable(false)]
    public IEnumerable<DiagramShape> SelectedShapes => Shapes.Where(_selection.Contains);

    [Browsable(false)]
    public IEnumerable<DiagramConnector> SelectedConnectors => Connectors.Where(_selection.Contains);

    public void Select(DiagramItem? item, bool add = false)
    {
        if (!add)
        {
            _selection.Clear();
        }

        if (item != null)
        {
            if (add && _selection.Contains(item))
            {
                _selection.Remove(item);
            }
            else
            {
                _selection.Add(item);
            }
        }

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SelectAll()
    {
        _selection.Clear();
        foreach (var s in Shapes)
        {
            _selection.Add(s);
        }

        foreach (var c in Connectors)
        {
            _selection.Add(c);
        }

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ClearSelection() => Select(null);

    #endregion
    #region Undo
    private readonly List<UndoStep> _undo = [];

    private readonly List<UndoStep> _redo = [];

    public event EventHandler? UndoStackChanged;

    [Browsable(false)]
    public bool CanUndo => _undo.Count > 0;

    [Browsable(false)]
    public bool CanRedo => _redo.Count > 0;

    [Browsable(false)]
    public string UndoText => _undo.Count > 0 ? _undo[^1].Label : "";

    public void ClearUndo()
    {
        _undo.Clear();
        _redo.Clear();
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    private string[] SelIds() => _selection.Select(i => (i is DiagramShape ? "s:" : "c:") + i.Id).ToArray();

    /// <summary>
    /// Runs a change as one undo step (snapshots of the diagram before and after).
    /// </summary>
    public void Record(string label, Action change)
    {
        string before = SaveXml();
        var sel = SelIds();
        BeginUpdate();
        try
        {
            change();
        }
        finally
        {
            EndUpdate();
        }

        Push(label, before, sel);
    }

    private void Push(string label, string before, string[] selBefore)
    {
        string after = SaveXml();
        if (after == before)
        {
            return;
        }

        _undo.Add(new UndoStep(label, before, after, selBefore, SelIds()));
        if (_undo.Count > 200)
        {
            _undo.RemoveAt(0);
        }

        _redo.Clear();
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Puts a snapshot back into the existing items (matched by Id), so references your code holds stay valid; items
    /// that come back from a deletion are recreated.
    /// </summary>
    private void RestoreSnapshot(string xml)
    {
        var (shapes, conns) = DiagramXml.Load(xml);
        BeginUpdate();
        _selection.Clear();
        var oldShapes = Shapes.ToDictionary(x => x.Id);
        var oldConns = Connectors.ToDictionary(x => x.Id);
        var keepShapes = new List<DiagramShape>();
        foreach (var n in shapes)
        {
            if (oldShapes.TryGetValue(n.Id, out var o))
            {
                o.CopyFrom(n);
                keepShapes.Add(o);
            }
            else
            {
                keepShapes.Add(n);
            }
        }

        var byId = keepShapes.ToDictionary(x => x.Id);
        var keepConns = new List<DiagramConnector>();
        foreach (var n in conns)
        {
            var target = oldConns.TryGetValue(n.Id, out var o) ? o : n;
            target.CopyFrom(n, id => id == null ? null : byId.GetValueOrDefault(id));
            keepConns.Add(target);
        }

        // rebuild the collections in snapshot order without detaching survivors
        foreach (var gone in Connectors.Where(x => !keepConns.Contains(x)).ToList())
        {
            Connectors.Remove(gone);
        }

        foreach (var gone in Shapes.Where(x => !keepShapes.Contains(x)).ToList())
        {
            gone.Owner = null;
            Shapes.RemoveQuiet(gone);
        }

        Shapes.ReplaceAll(keepShapes);
        Connectors.ReplaceAll(keepConns);
        EndUpdate();
        UpdateScrollBars();
    }

    public bool Undo() => Step(_undo, _redo, before: true);
    public bool Redo() => Step(_redo, _undo, before: false);

    private bool Step(List<UndoStep> from, List<UndoStep> to, bool before)
    {
        if (from.Count == 0)
        {
            return false;
        }

        EndInlineEdit(false);
        var s = from[^1];
        from.RemoveAt(from.Count - 1);
        to.Add(s);
        RestoreSnapshot(before ? s.Before : s.After);
        foreach (var id in before ? s.SelBefore : s.SelAfter)
        {
            DiagramItem? item = id.StartsWith("s:")
                ? Shapes.FirstOrDefault(x => x.Id == id[2..])
                : Connectors.FirstOrDefault(x => x.Id == id[2..]);
            if (item != null)
            {
                _selection.Add(item);
            }
        }

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    #endregion

    #region Commands

    /// <summary>
    /// Deletes the selection (and connectors attached to deleted shapes).
    /// </summary>
    public void DeleteSelection()
    {
        if (_readOnly || _selection.Count == 0)
        {
            return;
        }

        Record("Delete", () =>
        {
            var shapes = SelectedShapes.ToList();
            foreach (var c in Connectors.Where(c => _selection.Contains(c) || shapes.Contains(c.From!) || shapes.Contains(c.To!)).ToList())
            {
                Connectors.Remove(c);
            }

            foreach (var s in shapes)
            {
                Shapes.Remove(s);
            }

            _selection.Clear();
        });
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private string? _clipboard;

    public void Copy()
    {
        var shapes = SelectedShapes.ToList();
        if (shapes.Count == 0)
        {
            return;
        }

        var conns = Connectors.Where(c => c.From != null && c.To != null && shapes.Contains(c.From) && shapes.Contains(c.To)).ToList();
        _clipboard = DiagramXml.Save(shapes, conns);
        try
        {
            var d = new DataObject();
            d.SetData(DragFormat + ".Xml", _clipboard);
            d.SetText(string.Join(Environment.NewLine, shapes.Select(s => s.Text).Where(t => t.Length > 0)));
            Clipboard.SetDataObject(d);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
        }
    }

    public void Cut()
    {
        if (_readOnly)
        {
            return;
        }

        Copy();
        DeleteSelection();
    }

    /// <summary>
    /// Pastes copied shapes (offset, so they don't land on the originals) and selects them.
    /// </summary>
    public void Paste()
    {
        if (_readOnly)
        {
            return;
        }

        string? xml = _clipboard;
        try
        {
            if (Clipboard.TryGetData<string>(DragFormat + ".Xml", out var s) && !string.IsNullOrEmpty(s))
            {
                xml = s;
            }
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
        }

        if (string.IsNullOrEmpty(xml))
        {
            return;
        }

        PasteXml(xml, _gridSize);
    }

    /// <summary>
    /// Copies and pastes in one step.
    /// </summary>
    public void Duplicate()
    {
        if (_readOnly || !SelectedShapes.Any())
        {
            return;
        }

        var shapes = SelectedShapes.ToList();
        PasteXml(
            DiagramXml.Save(
                shapes,
                Connectors.Where(c => c.From != null && c.To != null && shapes.Contains(c.From) && shapes.Contains(c.To))),
            _gridSize);
    }

    private void PasteXml(string xml, float offset)
    {
        var (shapes, conns) = DiagramXml.Load(xml);
        Record("Paste", () =>
        {
            foreach (var s in shapes)
            {
                s.Id = "";
                s.Bounds = new RectangleF(s.X + offset, s.Y + offset, s.Width, s.Height);
            }

            foreach (var c in conns)
            {
                c.Id = "";
                c.FromPoint = new PointF(c.FromPoint.X + offset, c.FromPoint.Y + offset);
                c.ToPoint = new PointF(c.ToPoint.X + offset, c.ToPoint.Y + offset);
            }

            Shapes.AddRange(shapes);
            Connectors.AddRange(conns);
            _selection.Clear();
            foreach (var s in shapes)
            {
                _selection.Add(s);
            }

            foreach (var c in conns)
            {
                _selection.Add(c);
            }
        });
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void BringSelectionToFront()
    {
        if (_readOnly)
        {
            return;
        }

        Record("Bring to front", () =>
        {
            foreach (var s in SelectedShapes.ToList())
            {
                Shapes.MoveTo(s, true);
            }
        });
    }

    public void SendSelectionToBack()
    {
        if (_readOnly)
        {
            return;
        }

        Record("Send to back", () =>
        {
            foreach (var s in SelectedShapes.Reverse().ToList())
            {
                Shapes.MoveTo(s, false);
            }
        });
    }

    /// <summary>
    /// Lines the selected shapes up with the first one selected… or with the selection's edge.
    /// </summary>
    public void Align(DiagramAlignment a)
    {
        var shapes = SelectedShapes.ToList();
        if (_readOnly || shapes.Count < 2)
        {
            return;
        }

        var u = shapes.Select(s => s.Bounds).Aggregate(RectangleF.Union);
        Record("Align", () =>
        {
            foreach (var s in shapes)
            {
                var b = s.Bounds;
                s.Bounds = a switch
                {
                    DiagramAlignment.Left => b with { X = u.Left },
                    DiagramAlignment.Right => b with { X = u.Right - b.Width },
                    DiagramAlignment.Center => b with { X = u.Left + (u.Width - b.Width) / 2 },
                    DiagramAlignment.Top => b with { Y = u.Top },
                    DiagramAlignment.Bottom => b with { Y = u.Bottom - b.Height },
                    _ => b with { Y = u.Top + (u.Height - b.Height) / 2 },
                };
            }
        });
    }

    /// <summary>
    /// Spaces three or more selected shapes evenly (horizontally or vertically).
    /// </summary>
    public void Distribute(bool horizontal)
    {
        var shapes = SelectedShapes.OrderBy(s => horizontal ? s.Center.X : s.Center.Y).ToList();
        if (_readOnly || shapes.Count < 3)
        {
            return;
        }

        float first = horizontal ? shapes[0].Center.X : shapes[0].Center.Y;
        float last = horizontal ? shapes[^1].Center.X : shapes[^1].Center.Y;
        Record("Distribute", () =>
        {
            for (int i = 1; i < shapes.Count - 1; i++)
            {
                float c = first + (last - first) * i / (shapes.Count - 1);
                var b = shapes[i].Bounds;
                shapes[i].Bounds = horizontal ? b with
                {
                    X = c - b.Width / 2
                } : b with
                {
                    Y = c - b.Height / 2
                };
            }
        });
    }

    /// <summary>
    /// Changes an item's text as one undo step.
    /// </summary>
    public void SetText(DiagramItem item, string text)
    {
        if (item.Text != text)
        {
            Record("Edit text", () => item.Text = text);
        }
    }

    #endregion
    #region Mouse
    private DragMode _drag;

    private Point _down;
    private PointF _downD;
    private string _dragBefore = "";
    private string[] _dragSel = [];
    private Dictionary<DiagramShape, RectangleF> _start = [];
    private int _handle;
    private DiagramShape? _connectFrom;
    private DiagramShape? _connectTarget;
    private DiagramPort _connectFromPort;
    private DiagramPort _connectTargetPort;
    private DiagramConnector? _endConnector;
    private bool _endIsStart;
    private bool _moved;
    private bool _space;
    private Rectangle _marquee;
    private readonly List<(PointF A, PointF B)> _guideLines = [];
    private PointF _scrollStart;

    private int Tol => S(6);

    private DiagramShape? ShapeAt(PointF d)
    {
        for (int i = Shapes.Count - 1; i >= 0; i--)
        {
            var s = Shapes[i];
            if (!RectangleF.Inflate(s.Bounds, 3 / Z, 3 / Z).Contains(d))
            {
                continue;
            }

            using var path = s.CreatePath();
            if (s.Kind == DiagramShapeKind.Text || path.IsVisible(d) || path.IsOutlineVisible(d, new Pen(Color.Black, Tol * 2 / Z)))
            {
                return s;
            }
        }

        return null;
    }

    private DiagramConnector? ConnectorAt(PointF d)
    {
        for (int i = Connectors.Count - 1; i >= 0; i--)
        {
            if (DiagramGeometry.DistanceToRoute(d, Connectors[i].Route(), Connectors[i].Routing == ConnectorRouting.Curved) <= Tol / Z)
            {
                return Connectors[i];
            }
        }

        return null;
    }

    /// <summary>
    /// The item under a client point (shapes over connectors).
    /// </summary>
    public DiagramItem? ItemAt(Point p)
    {
        var d = ToDiagram(p);
        return (DiagramItem?)ShapeAt(d) ?? ConnectorAt(d);
    }

    private RectangleF[] Handles(DiagramShape s)
    {
        var r = ToClient(s.Bounds);
        float h = S(8);
        PointF[] c = [
            new(r.Left, r.Top),
            new(r.Left + r.Width / 2, r.Top),
            new(r.Right, r.Top),
            new(r.Right, r.Top + r.Height / 2),
            new(r.Right, r.Bottom),
            new(r.Left + r.Width / 2, r.Bottom),
            new(r.Left, r.Bottom),
            new(r.Left, r.Top + r.Height / 2)];
        return c.Select(p => new RectangleF(p.X - h / 2, p.Y - h / 2, h, h)).ToArray();
    }

    private DiagramShape? SingleShape => _selection.Count == 1 && _selection.First() is DiagramShape s ? s : null;
    private DiagramConnector? SingleConnector => _selection.Count == 1 && _selection.First() is DiagramConnector c ? c : null;

    private (DiagramShape Shape, DiagramPort Port)? PortAt(Point p, DiagramShape? exclude = null)
    {
        var d = ToDiagram(p);
        foreach (var s in Shapes.Reverse())
        {
            if (s == exclude || s.Kind == DiagramShapeKind.Text)
            {
                continue;
            }

            if (!RectangleF.Inflate(s.Bounds, 16 / Z, 16 / Z).Contains(d))
            {
                continue;
            }

            foreach (var port in new[] { DiagramPort.Top, DiagramPort.Right, DiagramPort.Bottom, DiagramPort.Left })
            {
                if (DiagramGeometry.Distance(ToClient(s.Port(port).Point), p) <= S(7))
                {
                    return (s, port);
                }
            }
        }

        return null;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        EndInlineEdit(true);
        _down = e.Location;
        _downD = ToDiagram(e.Location);
        _moved = false;
        if (e.Button == MouseButtons.Middle || e.Button == MouseButtons.Left && _space)
        {
            _drag = DragMode.Pan;
            _scrollStart = new PointF(_scrollX, _scrollY);
            Cursor = Cursors.SizeAll;
            return;
        }

        if (e.Button == MouseButtons.Right)
        {
            var it = ItemAt(e.Location);
            if (it != null && !_selection.Contains(it))
            {
                Select(it);
            }
            else if (it == null && _selection.Count > 0 && !ModifierKeys.HasFlag(Keys.Control))
            {
            }

            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (!_readOnly)
        {
            if (SingleShape is { } ss)
            {
                var hs = Handles(ss);
                for (int i = 0; i < hs.Length; i++)
                {
                    if (RectangleF.Inflate(hs[i], S(2), S(2)).Contains(e.Location))
                    {
                        BeginDrag(DragMode.Resize);
                        _handle = i;
                        _start = new()
                        {
                            [ss] = ss.Bounds
                        };
                        return;
                    }
                }
            }

            if (SingleConnector is { } sc)
            {
                var route = sc.Route();
                foreach (var (pt, isStart) in new[] { (route[0], true), (route[^1], false) })
                {
                    if (DiagramGeometry.Distance(ToClient(pt), e.Location) <= S(7))
                    {
                        BeginDrag(DragMode.MoveEnd);
                        _endConnector = sc;
                        _endIsStart = isStart;
                        return;
                    }
                }
            }

            if (PortAt(e.Location) is { } port && ModifierKeys == Keys.None)
            {
                BeginDrag(DragMode.Connect);
                _connectFrom = port.Shape;
                _connectFromPort = port.Port;
                _connectTarget = null;
                return;
            }
        }

        var d = _downD;
        DiagramItem? item = ShapeAt(d) ?? (DiagramItem?)ConnectorAt(d);
        bool ctrl = ModifierKeys.HasFlag(Keys.Control) || ModifierKeys.HasFlag(Keys.Shift);
        if (item == null)
        {
            if (!ctrl)
            {
                Select(null);
            }

            BeginDrag(DragMode.Marquee);
            _marquee = new Rectangle(e.Location, Size.Empty);
            return;
        }

        if (ctrl)
        {
            Select(item, add: true);
            return;
        }

        if (!_selection.Contains(item))
        {
            Select(item);
        }

        if (e.Clicks >= 2)
        {
            ItemDoubleClick?.Invoke(this, new DiagramItemEventArgs(item));
            if (!_readOnly)
            {
                BeginInlineEdit(item);
            }

            return;
        }

        if (!_readOnly && SelectedShapes.Any())
        {
            BeginDrag(DragMode.Move);
            _start = SelectedShapes.ToDictionary(s => s, s => s.Bounds);
        }
    }

    private void BeginDrag(DragMode m)
    {
        _drag = m;
        _dragBefore = SaveXml();
        _dragSel = SelIds();
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag == DragMode.None)
        {
            UpdateHover(e.Location);
            return;
        }

        if (!_moved && Math.Abs(e.X - _down.X) + Math.Abs(e.Y - _down.Y) < 3)
        {
            return;
        }

        _moved = true;
        var d = ToDiagram(e.Location);
        bool free = ModifierKeys.HasFlag(Keys.Alt);
        switch (_drag)
        {
            case DragMode.Pan:
                _scrollX = _scrollStart.X - (e.X - _down.X);
                _scrollY = _scrollStart.Y - (e.Y - _down.Y);
                UpdateScrollBars();
                Invalidate();
                break;
            case DragMode.Marquee:
                _marquee = Rectangle.FromLTRB(
                    Math.Min(_down.X, e.X),
                    Math.Min(_down.Y, e.Y),
                    Math.Max(_down.X, e.X),
                    Math.Max(_down.Y, e.Y));
                Invalidate();
                break;
            case DragMode.Move:
                MoveSelection(d.X - _downD.X, d.Y - _downD.Y, free);
                break;
            case DragMode.Resize:
                ResizeShape(d, free);
                break;
            case DragMode.Connect:
                {
                    var target = PortAt(e.Location, _connectFrom);
                    var shape = target?.Shape ?? (ShapeAt(d) is { } sh && sh != _connectFrom ? sh : null);
                    _connectTarget = shape;
                    _connectTargetPort = target?.Port ?? DiagramPort.Auto;
                    _hot = shape;
                    _connectEnd = d;
                    Invalidate();
                    break;
                }

            case DragMode.MoveEnd:
                {
                    var c = _endConnector!;
                    var target = PortAt(e.Location, _endIsStart ? c.To : c.From);
                    var shape = target?.Shape ?? (ShapeAt(d) is { } sh && sh != (_endIsStart ? c.To : c.From) ? sh : null);
                    BeginUpdate();
                    if (_endIsStart)
                    {
                        c.From = shape;
                        c.FromPort = target?.Port ?? DiagramPort.Auto;
                        c.FromPoint = Snap(d, free);
                    }
                    else
                    {
                        c.To = shape;
                        c.ToPort = target?.Port ?? DiagramPort.Auto;
                        c.ToPoint = Snap(d, free);
                    }

                    EndUpdate();
                    _hot = shape;
                    break;
                }
        }

        if (_drag is DragMode.Move or DragMode.Marquee or DragMode.Connect or DragMode.MoveEnd or DragMode.Resize)
        {
            AutoScroll(e.Location);
        }
    }

    private PointF _connectEnd;

    private void AutoScroll(Point p)
    {
        var v = View;
        int edge = S(16);
        float step = S(12);
        float dx = p.X < edge ? -step : p.X > v.Width - edge ? step : 0;
        float dy = p.Y < edge ? -step : p.Y > v.Height - edge ? step : 0;
        if (dx == 0 && dy == 0)
        {
            return;
        }

        _scrollX += dx;
        _scrollY += dy;
        UpdateScrollBars();
        Invalidate();
    }

    private PointF Snap(PointF d, bool free) => !_snap || free
        ? d
        : new PointF((float)Math.Round(d.X / _gridSize) * _gridSize, (float)Math.Round(d.Y / _gridSize) * _gridSize);

    /// <summary>
    /// Moves the selected shapes: alignment guides first (edges / centers of other shapes), then the grid.
    /// </summary>
    private void MoveSelection(float dx, float dy, bool free)
    {
        var u = _start.Values.Aggregate(RectangleF.Union);
        var moved = new RectangleF(u.X + dx, u.Y + dy, u.Width, u.Height);
        _guideLines.Clear();
        bool gx = false;
        bool gy = false;
        if (_guides && !free)
        {
            float tol = Tol / Z;
            var others = Shapes.Where(s => !_start.ContainsKey(s)).Select(s => s.Bounds).ToList();
            float[] mine = [moved.Left, moved.Left + moved.Width / 2, moved.Right];
            float[] mineY = [moved.Top, moved.Top + moved.Height / 2, moved.Bottom];
            float bestX = tol + 1;
            float bestY = tol + 1;
            float adjX = 0;
            float adjY = 0;
            RectangleF? withX = null;
            RectangleF? withY = null;
            float lineX = 0;
            float lineY = 0;
            foreach (var o in others)
            {
                float[] theirs = [o.Left, o.Left + o.Width / 2, o.Right];
                float[] theirsY = [o.Top, o.Top + o.Height / 2, o.Bottom];
                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        float ddx = theirs[j] - mine[i];
                        if (Math.Abs(ddx) < Math.Abs(bestX))
                        {
                            bestX = ddx;
                            adjX = ddx;
                            withX = o;
                            lineX = theirs[j];
                        }

                        float ddy = theirsY[j] - mineY[i];
                        if (Math.Abs(ddy) < Math.Abs(bestY))
                        {
                            bestY = ddy;
                            adjY = ddy;
                            withY = o;
                            lineY = theirsY[j];
                        }
                    }
                }
            }

            if (Math.Abs(bestX) <= tol && withX is { } wx)
            {
                moved.X += adjX;
                gx = true;
                _guideLines.Add((new PointF(lineX, Math.Min(wx.Top, moved.Top) - 10), new PointF(
                    lineX,
                    Math.Max(wx.Bottom, moved.Bottom) + 10)));
            }

            if (Math.Abs(bestY) <= tol && withY is { } wy)
            {
                moved.Y += adjY;
                gy = true;
                _guideLines.Add((new PointF(Math.Min(wy.Left, moved.Left) - 10, lineY), new PointF(
                    Math.Max(wy.Right, moved.Right) + 10,
                    lineY)));
            }
        }

        if (_snap && !free)
        {
            if (!gx)
            {
                moved.X = (float)Math.Round(moved.X / _gridSize) * _gridSize;
            }

            if (!gy)
            {
                moved.Y = (float)Math.Round(moved.Y / _gridSize) * _gridSize;
            }
        }

        float ox = moved.X - u.X;
        float oy = moved.Y - u.Y;
        BeginUpdate();
        foreach (var (s, b) in _start)
        {
            s.Bounds = new RectangleF(b.X + ox, b.Y + oy, b.Width, b.Height);
        }

        EndUpdate();
    }

    private void ResizeShape(PointF d, bool free)
    {
        var (s, b) = _start.First();
        if (!free)
        {
            d = Snap(d, false);
        }

        float l = b.Left;
        float t = b.Top;
        float r = b.Right;
        float bt = b.Bottom;
        switch (_handle)
        {
            case 0:
                l = d.X;
                t = d.Y;
                break;
            case 1:
                t = d.Y;
                break;
            case 2:
                r = d.X;
                t = d.Y;
                break;
            case 3:
                r = d.X;
                break;
            case 4:
                r = d.X;
                bt = d.Y;
                break;
            case 5:
                bt = d.Y;
                break;
            case 6:
                l = d.X;
                bt = d.Y;
                break;
            case 7:
                l = d.X;
                break;
        }

        float min = 20;
        if (r - l < min)
        {
            if (_handle is 0 or 6 or 7)
            {
                l = r - min;
            }
            else
            {
                r = l + min;
            }
        }

        if (bt - t < min)
        {
            if (_handle is 0 or 1 or 2)
            {
                t = bt - min;
            }
            else
            {
                bt = t + min;
            }
        }

        if (ModifierKeys.HasFlag(Keys.Shift) && _handle is 0 or 2 or 4 or 6)
        {
            // keep the proportions
            float k = Math.Max((r - l) / b.Width, (bt - t) / b.Height);
            float w = b.Width * k;
            float h = b.Height * k;
            if (_handle is 0 or 6)
            {
                l = r - w;
            }
            else
            {
                r = l + w;
            }

            if (_handle is 0 or 2)
            {
                t = bt - h;
            }
            else
            {
                bt = t + h;
            }
        }

        s.Bounds = RectangleF.FromLTRB(l, t, r, bt);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var mode = _drag;
        _drag = DragMode.None;
        Capture = false;
        _guideLines.Clear();
        Cursor = Cursors.Default;
        switch (mode)
        {
            case DragMode.Marquee:
                if (_moved)
                {
                    var r1 = ToDiagram(_marquee.Location);
                    var r2 = ToDiagram(new Point(_marquee.Right, _marquee.Bottom));
                    var rect = RectangleF.FromLTRB(r1.X, r1.Y, r2.X, r2.Y);
                    if (!ModifierKeys.HasFlag(Keys.Control) && !ModifierKeys.HasFlag(Keys.Shift))
                    {
                        _selection.Clear();
                    }

                    foreach (var s in Shapes)
                    {
                        if (rect.IntersectsWith(s.Bounds))
                        {
                            _selection.Add(s);
                        }
                    }

                    foreach (var c in Connectors)
                    {
                        if (c.Route().All(rect.Contains))
                        {
                            _selection.Add(c);
                        }
                    }

                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                }

                _marquee = Rectangle.Empty;
                Invalidate();
                break;
            case DragMode.Connect:
                if (_connectFrom != null && _moved)
                {
                    var from = _connectFrom;
                    var fromPort = _connectFromPort;
                    if (_connectTarget is { } to)
                    {
                        var args = new DiagramConnectingEventArgs(from, to);
                        Connecting?.Invoke(this, args);
                        if (!args.Cancel)
                        {
                            var tp = _connectTargetPort;
                            Record("Connect", () =>
                            {
                                var c = Connect(from, to);
                                c.FromPort = fromPort;
                                c.ToPort = tp;
                                _selection.Clear();
                                _selection.Add(c);
                            });
                            SelectionChanged?.Invoke(this, EventArgs.Empty);
                        }
                    }
                    else if (DiagramGeometry.Distance(e.Location, _down) > S(24))
                    {
                        var end = Snap(_connectEnd, ModifierKeys.HasFlag(Keys.Alt));
                        Record("Connect", () =>
                        {
                            var c = new DiagramConnector
                            {
                                From = from,
                                FromPort = fromPort,
                                ToPoint = end,
                                Routing = _defaultRouting,
                                EndArrow = _defaultEnd
                            };
                            Connectors.Add(c);
                            _selection.Clear();
                            _selection.Add(c);
                        });
                        SelectionChanged?.Invoke(this, EventArgs.Empty);
                    }
                }

                _connectFrom = _connectTarget = null;
                _hot = null;
                Invalidate();
                break;
            case DragMode.Move or DragMode.Resize or DragMode.MoveEnd:
                if (_moved)
                {
                    Push(mode == DragMode.Move ? "Move" : mode == DragMode.Resize ? "Resize" : "Reconnect", _dragBefore, _dragSel);
                }

                _endConnector = null;
                _hot = null;
                Invalidate();
                break;
        }

        if (e.Button == MouseButtons.Right && mode == DragMode.None)
        {
            ShowContextMenu(e.Location);
        }
    }

    private void UpdateHover(Point p)
    {
        var d = ToDiagram(p);
        DiagramItem? hot = ShapeAt(d) ?? (DiagramItem?)ConnectorAt(d);
        if (hot != _hot)
        {
            _hot = hot;
            Invalidate();
        }

        Cursor c = Cursors.Default;
        if (!_readOnly)
        {
            if (SingleShape is { } ss)
            {
                var hs = Handles(ss);
                int i = Array.FindIndex(hs, h => RectangleF.Inflate(h, S(2), S(2)).Contains(p));
                if (i >= 0)
                {
                    c = i is 0 or 4 ? Cursors.SizeNWSE : i is 2 or 6 ? Cursors.SizeNESW : i is 1 or 5 ? Cursors.SizeNS : Cursors.SizeWE;
                }
            }

            if (c == Cursors.Default && PortAt(p) != null)
            {
                c = Cursors.Cross;
            }
            else if (c == Cursors.Default && hot is DiagramShape && _selection.Contains(hot))
            {
                c = Cursors.SizeAll;
            }
        }

        Cursor = _space ? Cursors.SizeAll : c;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_drag == DragMode.None && _hot != null)
        {
            _hot = null;
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (ModifierKeys.HasFlag(Keys.Control))
        {
            SetZoom(_zoom * (e.Delta > 0 ? 1.15f : 1 / 1.15f), e.Location);
            return;
        }

        float step = S(60) * Math.Sign(e.Delta);
        if (ModifierKeys.HasFlag(Keys.Shift))
        {
            _scrollX -= step;
        }
        else
        {
            _scrollY -= step;
        }

        EndInlineEdit(true);
        UpdateScrollBars();
        Invalidate();
    }

    #endregion

    #region Overlay

    private void PaintOverlay(Graphics g, XTheme t)
    {
        var accent = t.Accent;
        // selection
        using (var sp = new Pen(accent, Math.Max(1f, S(1.5f))))
        {
            using (var dash = new Pen(ColorUtil.WithAlpha(accent, 160), 1f) { DashPattern = [3f, 3f] })
            {
                var shapes = SelectedShapes.ToList();
                foreach (var s in shapes)
                {
                    using var path = s.CreatePath();
                    using var m = new System.Drawing.Drawing2D.Matrix(Z, 0, 0, Z, -_scrollX, -_scrollY);
                    path.Transform(m);
                    g.DrawPath(sp, path);
                }

                if (shapes.Count > 1)
                {
                    var u = ToClient(shapes.Select(s => s.Bounds).Aggregate(RectangleF.Union));
                    g.DrawRectangle(dash, u.X - S(4), u.Y - S(4), u.Width + S(8), u.Height + S(8));
                }

                if (SingleShape is { } one && !_readOnly)
                {
                    var r = ToClient(one.Bounds);
                    g.DrawRectangle(dash, r.X, r.Y, r.Width, r.Height);
                    using var hb = new SolidBrush(Canvas);
                    foreach (var h in Handles(one))
                    {
                        g.FillRectangle(hb, h);
                        g.DrawRectangle(sp, h.X, h.Y, h.Width, h.Height);
                    }
                }

                if (SingleConnector is { } c && !_readOnly)
                {
                    var route = c.Route();
                    using var hb = new SolidBrush(accent);
                    foreach (var p in new[] { route[0], route[^1] })
                    {
                        var q = ToClient(p);
                        float r = S(5);
                        g.FillEllipse(hb, q.X - r, q.Y - r, 2 * r, 2 * r);
                    }
                }
            }
        }

        // connection points on the shape under the mouse (and the target while connecting)
        if (!_readOnly && _drag is DragMode.None or DragMode.Connect or DragMode.MoveEnd)
        {
            var show = _drag == DragMode.Connect ? _connectTarget : _hot as DiagramShape;
            var showFrom = _drag == DragMode.Connect ? _connectFrom : null;
            foreach (var s in new[] { show, showFrom })
            {
                if (s == null || s.Kind == DiagramShapeKind.Text)
                {
                    continue;
                }

                using var pb = new SolidBrush(Canvas);
                using var pp = new Pen(accent, Math.Max(1f, S(1.5f)));
                foreach (var port in new[] { DiagramPort.Top, DiagramPort.Right, DiagramPort.Bottom, DiagramPort.Left })
                {
                    var q = ToClient(s.Port(port).Point);
                    float r = S(4.5f);
                    bool on = _drag == DragMode.Connect && s == _connectTarget && port == _connectTargetPort;
                    if (on)
                    {
                        using (var ab = new SolidBrush(accent))
                        {
                            g.FillEllipse(ab, q.X - r, q.Y - r, 2 * r, 2 * r);
                        }
                    }
                    else
                    {
                        g.FillEllipse(pb, q.X - r, q.Y - r, 2 * r, 2 * r);
                    }

                    g.DrawEllipse(pp, q.X - r, q.Y - r, 2 * r, 2 * r);
                }
            }
        }

        // the connector being drawn
        if (_drag == DragMode.Connect && _connectFrom != null && _moved)
        {
            var preview = new DiagramConnector
            {
                From = _connectFrom,
                FromPort = _connectFromPort,
                To = _connectTarget,
                ToPort = _connectTargetPort,
                ToPoint = _connectEnd,
                Routing = _defaultRouting,
                EndArrow = _defaultEnd
            };
            var r = CreateRenderer(g, Z, new PointF(-_scrollX, -_scrollY));
            r.Selected = new HashSet<DiagramItem> { preview };
            r.DrawConnector(new ChartCanvas(g, DeviceDpi), preview);
            r.Dispose();
        }

        // marquee
        if (_drag == DragMode.Marquee && _moved && !_marquee.IsEmpty)
        {
            using var mb = new SolidBrush(ColorUtil.WithAlpha(accent, 30));
            using var mp = new Pen(ColorUtil.WithAlpha(accent, 180));
            g.FillRectangle(mb, _marquee);
            g.DrawRectangle(mp, _marquee);
        }

        // alignment guides
        if (_guideLines.Count > 0)
        {
            using var gp = new Pen(t.Danger, 1f) { DashPattern = [4f, 3f] };
            foreach (var (a, b) in _guideLines)
            {
                g.DrawLine(gp, ToClient(a), ToClient(b));
            }
        }
    }

    #endregion

    #region In-place text

    private TextBox? _editBox;

    private DiagramItem? _editItem;

    /// <summary>
    /// Edits an item's text in place (double-click, F2). Enter commits, Shift+Enter adds a line, Esc cancels.
    /// </summary>
    public void BeginInlineEdit(DiagramItem item)
    {
        if (_readOnly)
        {
            return;
        }

        EndInlineEdit(true);
        _editItem = item;
        RectangleF r;
        if (item is DiagramShape s)
        {
            r = RectangleF.Inflate(ToClient(s.Bounds), -S(6), -S(6));
        }
        else
        {
            var route = ((DiagramConnector)item).Route();
            var mid = ToClient(DiagramGeometry.Midpoint(route, ((DiagramConnector)item).Routing == ConnectorRouting.Curved));
            r = new RectangleF(mid.X - S(70), mid.Y - S(14), S(140), S(28));
        }

        float fs = item is DiagramShape sh && sh.FontSize > 0 ? sh.FontSize : Font.SizeInPoints;
        var box = _editBox = new TextBox
        {
            Multiline = true,
            BorderStyle = BorderStyle.None,
            TextAlign = HorizontalAlignment.Center,
            Text = item.Text.Replace("\n", "\r\n"),
            Font = new Font(
                Font.FontFamily,
                Math.Max(8, fs * 96f / 72f * Z),
                item is DiagramShape { Bold: true } ? FontStyle.Bold : FontStyle.Regular,
                GraphicsUnit.Pixel),
            BackColor = Canvas,
            ForeColor = Theme.Text,
        };
        int h = Math.Max(box.Font.Height + S(6), Math.Min((int)r.Height, box.Font.Height * 4));
        box.SetBounds((int)r.X, (int)(r.Y + (r.Height - h) / 2), Math.Max(S(40), (int)r.Width), h);
        box.KeyDown += (_, k) =>
        {
            if (k.KeyCode == Keys.Enter && !k.Shift)
            {
                k.SuppressKeyPress = true;
                EndInlineEdit(true);
                Focus();
            }
            else if (k.KeyCode == Keys.Escape)
            {
                k.SuppressKeyPress = true;
                EndInlineEdit(false);
                Focus();
            }
        };
        box.LostFocus += (_, _) => BeginInvoke(() =>
        {
            if (_editBox == box)
            {
                EndInlineEdit(true);
            }
        });
        Controls.Add(box);
        box.BringToFront();
        box.Focus();
        box.SelectAll();
        Invalidate();
    }

    /// <summary>
    /// Ends in-place editing (keeping or dropping the typed text).
    /// </summary>
    public void EndInlineEdit(bool commit)
    {
        var box = _editBox;
        var item = _editItem;
        if (box == null)
        {
            return;
        }

        _editBox = null;
        _editItem = null;
        string text = box.Text.Replace("\r\n", "\n").Trim();
        Controls.Remove(box);
        box.Font.Dispose();
        box.Dispose();
        if (commit && item != null && item.Owner == this)
        {
            SetText(item, text);
        }

        Invalidate();
    }

    [Browsable(false)]
    public bool IsEditingText => _editBox != null;

    #endregion

    #region Keyboard

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Up
        or Keys.Down
        or Keys.Left
        or Keys.Right
        or Keys.Delete
        or Keys.Escape
        or Keys.Space
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_editBox != null)
        {
            return;
        }

        bool ctrl = e.Control;
        switch (e.KeyCode)
        {
            case Keys.Space when !e.Control:
                _space = true;
                Cursor = Cursors.SizeAll;
                break;
            case Keys.Delete:
                DeleteSelection();
                break;
            case Keys.Escape:
                Select(null);
                break;
            case Keys.F2:
                if (_selection.FirstOrDefault() is { } it)
                {
                    BeginInlineEdit(it);
                }

                break;
            case Keys.A when ctrl:
                SelectAll();
                break;
            case Keys.C when ctrl:
                Copy();
                break;
            case Keys.X when ctrl:
                Cut();
                break;
            case Keys.V when ctrl:
                Paste();
                break;
            case Keys.D when ctrl:
                Duplicate();
                break;
            case Keys.Z when ctrl && e.Shift:
                Redo();
                break;
            case Keys.Z when ctrl:
                Undo();
                break;
            case Keys.Y when ctrl:
                Redo();
                break;
            case Keys.D0 when ctrl:
                ZoomToFit();
                break;
            case Keys.Oemplus or Keys.Add when ctrl:
                SetZoom(_zoom * 1.25f, new Point(Width / 2, Height / 2));
                break;
            case Keys.OemMinus or Keys.Subtract when ctrl:
                SetZoom(_zoom / 1.25f, new Point(Width / 2, Height / 2));
                break;
            case Keys.Up or Keys.Down or Keys.Left or Keys.Right when !_readOnly && SelectedShapes.Any():
                {
                    float step = e.Shift ? _gridSize : 1;
                    float dx = e.KeyCode == Keys.Left ? -step : e.KeyCode == Keys.Right ? step : 0;
                    float dy = e.KeyCode == Keys.Up ? -step : e.KeyCode == Keys.Down ? step : 0;
                    Record("Nudge", () =>
                    {
                        foreach (var s in SelectedShapes.ToList())
                        {
                            s.Bounds = new RectangleF(s.X + dx, s.Y + dy, s.Width, s.Height);
                        }
                    });
                    break;
                }

            default:
                return;
        }

        e.Handled = e.SuppressKeyPress = true;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode == Keys.Space)
        {
            _space = false;
            Cursor = Cursors.Default;
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        // typing on a selected item starts editing its text
        if (!_readOnly && _editBox == null && !char.IsControl(e.KeyChar) && e.KeyChar != ' ' && _selection.Count == 1)
        {
            BeginInlineEdit(_selection.First());
            if (_editBox != null)
            {
                _editBox.Text = e.KeyChar.ToString();
                _editBox.SelectionStart = 1;
            }

            e.Handled = true;
        }
    }

    #endregion

    #region Drop from the toolbox

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        e.Effect = !_readOnly && e.Data?.GetData(DragFormat) is ShapeTemplate ? DragDropEffects.Copy : DragDropEffects.None;
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        if (_readOnly || e.Data?.GetData(DragFormat) is not ShapeTemplate t)
        {
            return;
        }

        var d = ToDiagram(PointToClient(new Point(e.X, e.Y)));
        AddFromTemplate(t, d);
        Focus();
    }

    /// <summary>
    /// Adds a shape from a toolbox template centered on a diagram point (snapped), selects it, one undo step.
    /// </summary>
    public DiagramShape AddFromTemplate(ShapeTemplate t, PointF center)
    {
        DiagramShape? made = null;
        var c = Snap(center, false);
        Record("Add " + t.Name, () =>
        {
            made = new DiagramShape(t.Kind, t.Text, c.X - t.Width / 2, c.Y - t.Height / 2, t.Width, t.Height)
            {
                ColorSlot = t.ColorSlot,
                Glyph = t.Glyph
            };
            if (_snap)
            {
                made.Bounds = new RectangleF(Snap(made.Bounds.Location, false), made.Bounds.Size);
            }

            Shapes.Add(made);
            _selection.Clear();
            _selection.Add(made);
        });
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        return made!;
    }

    #endregion

    #region Menu

    private void ShowContextMenu(Point p)
    {
        var menu = new XContextMenuStrip();
        ToolStripMenuItem Item(
            ToolStripItemCollection items,
            string text,
            Action a,
            string keys = "",
            bool enabled = true,
            bool check = false)
        {
            var i = new ToolStripMenuItem(text, null, (_, _) => a())
            {
                ShortcutKeyDisplayString = keys,
                Enabled = enabled,
                Checked = check
            };
            items.Add(i);
            return i;
        }

        bool edit = !_readOnly;
        bool any = _selection.Count > 0;
        var shapes = SelectedShapes.ToList();
        var conns = SelectedConnectors.ToList();
        if (any)
        {
            Item(menu.Items, "Edit text", () => BeginInlineEdit(_selection.First()), "F2", edit && _selection.Count == 1);
            menu.Items.Add(new ToolStripSeparator());
            Item(menu.Items, "Cut", Cut, "Ctrl+X", edit && shapes.Count > 0);
            Item(menu.Items, "Copy", Copy, "Ctrl+C", shapes.Count > 0);
        }

        Item(menu.Items, "Paste", Paste, "Ctrl+V", edit && (_clipboard != null || ClipboardHasDiagram()));
        if (any)
        {
            Item(menu.Items, "Duplicate", Duplicate, "Ctrl+D", edit && shapes.Count > 0);
            Item(menu.Items, "Delete", DeleteSelection, "Del", edit);
            menu.Items.Add(new ToolStripSeparator());
        }

        if (shapes.Count > 0 && edit)
        {
            var kind = new ToolStripMenuItem("Shape");
            foreach (var k in Enum.GetValues<DiagramShapeKind>())
            {
                Item(kind.DropDownItems, XGrid_Split(k.ToString()), () => Record("Shape", () =>
                {
                    foreach (var s in shapes)
                    {
                        s.Kind = k;
                    }
                }), "", true, shapes.All(s => s.Kind == k));
            }

            menu.Items.Add(kind);
            var color = new ToolStripMenuItem("Color");
            Item(color.DropDownItems, "Theme", () => Record("Color", () =>
            {
                foreach (var s in shapes)
                {
                    s.ColorSlot = -1;
                    s.FillColor = Color.Empty;
                }
            }), "", true, shapes.All(s => s.ColorSlot < 0 && s.FillColor.IsEmpty));
            for (int i = 0; i < ChartPalette.SlotCount; i++)
            {
                int slot = i;
                var sw = new Bitmap(S(14), S(14));
                using (var gg = Graphics.FromImage(sw))
                {
                    gg.Clear(ChartPalette.Series(slot, Theme.IsDark));
                }

                var mi = Item(color.DropDownItems, $"Color {slot + 1}", () => Record("Color", () =>
                {
                    foreach (var s in shapes)
                    {
                        s.ColorSlot = slot;
                        s.FillColor = Color.Empty;
                    }
                }), "", true, shapes.All(s => s.ColorSlot == slot));
                mi.Image = sw;
            }

            menu.Items.Add(color);
            Item(menu.Items, "Bring to front", BringSelectionToFront);
            Item(menu.Items, "Send to back", SendSelectionToBack);
            if (shapes.Count > 1)
            {
                var align = new ToolStripMenuItem("Align");
                foreach (var a in Enum.GetValues<DiagramAlignment>())
                {
                    Item(align.DropDownItems, a.ToString(), () => Align(a));
                }

                align.DropDownItems.Add(new ToolStripSeparator());
                Item(align.DropDownItems, "Distribute horizontally", () => Distribute(true), "", shapes.Count > 2);
                Item(align.DropDownItems, "Distribute vertically", () => Distribute(false), "", shapes.Count > 2);
                menu.Items.Add(align);
            }
        }

        if (conns.Count > 0 && edit)
        {
            var routing = new ToolStripMenuItem("Routing");
            foreach (var r in Enum.GetValues<ConnectorRouting>())
            {
                Item(routing.DropDownItems, r.ToString(), () => Record("Routing", () =>
                {
                    foreach (var c in conns)
                    {
                        c.Routing = r;
                    }
                }), "", true, conns.All(c => c.Routing == r));
            }

            menu.Items.Add(routing);
            var end = new ToolStripMenuItem("End arrow");
            var start = new ToolStripMenuItem("Start arrow");
            foreach (var a in Enum.GetValues<ArrowStyle>())
            {
                Item(end.DropDownItems, a.ToString(), () => Record("Arrow", () =>
                {
                    foreach (var c in conns)
                    {
                        c.EndArrow = a;
                    }
                }), "", true, conns.All(c => c.EndArrow == a));
                Item(start.DropDownItems, a.ToString(), () => Record("Arrow", () =>
                {
                    foreach (var c in conns)
                    {
                        c.StartArrow = a;
                    }
                }), "", true, conns.All(c => c.StartArrow == a));
            }

            menu.Items.Add(end);
            menu.Items.Add(start);
            Item(menu.Items, "Dashed", () => Record("Line style", () =>
            {
                bool on = !conns.All(c => c.Dashed);
                foreach (var c in conns)
                {
                    c.Dashed = on;
                }
            }), "", true, conns.All(c => c.Dashed));
        }

        if (menu.Items.Count > 0 && menu.Items[^1] is not ToolStripSeparator)
        {
            menu.Items.Add(new ToolStripSeparator());
        }

        var layout = new ToolStripMenuItem("Arrange") { Enabled = edit && Shapes.Count > 1 };
        Item(layout.DropDownItems, "Tree, top to bottom", () => ApplyTreeLayout(DiagramLayoutDirection.TopToBottom));
        Item(layout.DropDownItems, "Tree, left to right", () => ApplyTreeLayout(DiagramLayoutDirection.LeftToRight));
        menu.Items.Add(layout);
        Item(menu.Items, "Select all", SelectAll, "Ctrl+A", Shapes.Count > 0);
        Item(menu.Items, "Zoom to fit", ZoomToFit, "Ctrl+0");
        if (CanUndo || CanRedo)
        {
            menu.Items.Add(new ToolStripSeparator());
            Item(menu.Items, CanUndo ? "Undo " + UndoText : "Undo", () => Undo(), "Ctrl+Z", CanUndo);
            Item(menu.Items, "Redo", () => Redo(), "Ctrl+Y", CanRedo);
        }

        menu.Items.Add(new ToolStripSeparator());
        Item(menu.Items, "Export image…", () =>
        {
            using var d = new SaveFileDialog
            {
                Filter = "PNG image|*.png|SVG image|*.svg|PDF document|*.pdf",
                FileName = "diagram.png"
            };
            if (d.ShowDialog(FindForm()) == DialogResult.OK)
            {
                SaveImage(d.FileName);
            }
        }, "", Shapes.Count > 0);
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, p);
    }

    private static string XGrid_Split(string s) => Grid.XGridColumn.SplitWords(s);

    private static bool ClipboardHasDiagram()
    {
        try
        {
            return Clipboard.ContainsData(DragFormat + ".Xml");
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            return false;
        }
    }

    #endregion
}
