using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// A Sankey diagram: flows between stages drawn as bands whose width is the amount (budget → departments, visits →
/// outcomes, energy sources → uses). Nodes are placed in columns by flow depth and ordered to untangle the bands; bands
/// take the color of the first-column node they come from. Hover a node to highlight its flows, hover a band for its
/// share; SVG / image export and a table view.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Title), nameof(LinksText), nameof(ValueFormat), nameof(NodeWidth), nameof(ShowValues), nameof(ShowDataTable))]
[DefaultProperty(nameof(LinksText)), DefaultEvent(nameof(NodeClick))]
[Description("Sankey diagram: flows between stages as bands sized by amount.")]
public class XSankey : XChartBase
{
    private readonly List<SankeyLink> _links = [];
    private string _linksText = "";
    private string _format = "";
    private int _nodeWidth = 14;
    private bool _showValues = true;
    private object? _dataSource;
    private string _sourceMember = "";
    private string _targetMember = "";
    private string _valueMember = "";
    private readonly Dictionary<string, RectangleF> _nodeRects = [];
    private readonly List<(SankeyLink Link, GraphicsPath Path)> _bands = [];
    private string? _hoverNode;
    private int _hoverLink = -1;
    private Point _mouse;

    public event EventHandler<SankeyNodeEventArgs>? NodeClick;

    [Browsable(false)]
    public IReadOnlyList<SankeyLink> Links => _links;

    public void SetLinks(IEnumerable<SankeyLink> links)
    {
        _links.Clear();
        _links.AddRange(links.Where(l => l.Value > 0 && l.Source.Length > 0 && l.Target.Length > 0 && l.Source != l.Target));
        _hoverNode = null;
        _hoverLink = -1;
        DataChanged();
    }

    public void SetLinks(params (string Source, string Target, double Value)[] links) => SetLinks(links.Select(l => new SankeyLink(
        l.Source,
        l.Target,
        l.Value)));

    /// <summary>
    /// "Visits > Sign-ups = 4200; Visits > Bounced = 7800; Sign-ups > Orders = 900" (one per line works too).
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true), Description("Flows as Source > Target = Value; one per line or separated by semicolons.")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public string LinksText
    {
        get => _linksText;
        set
        {
            _linksText = value ?? "";
            var list = new List<SankeyLink>();
            foreach (var part in _linksText.Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                int gt = part.IndexOf('>');
                int eq = part.LastIndexOf('=');
                if (gt <= 0 || eq <= gt)
                {
                    continue;
                }

                if (double.TryParse(part[(eq + 1)..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                {
                    list.Add(new SankeyLink(part[..gt].Trim(), part[(gt + 1)..eq].Trim(), v));
                }
            }

            SetLinks(list);
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Value format (N0, C0…). Empty = compact numbers.")]
    public string ValueFormat
    {
        get => _format;
        set
        {
            _format = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(14), Description("Width of the node bars (96-DPI pixels).")]
    public int NodeWidth
    {
        get => _nodeWidth;
        set
        {
            _nodeWidth = Math.Clamp(value, 4, 60);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Write each node's total beside its name.")]
    public bool ShowValues
    {
        get => _showValues;
        set
        {
            _showValues = value;
            Invalidate();
        }
    }

    [Category("Data"), DefaultValue(null), AttributeProvider(typeof(IListSource))]
    public object? DataSource
    {
        get => _dataSource;
        set
        {
            _dataSource = value;
            Rebind();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string SourceMember
    {
        get => _sourceMember;
        set
        {
            _sourceMember = value ?? "";
            Rebind();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string TargetMember
    {
        get => _targetMember;
        set
        {
            _targetMember = value ?? "";
            Rebind();
        }
    }

    [Category("Data"), DefaultValue("")]
    public string ValueMember
    {
        get => _valueMember;
        set
        {
            _valueMember = value ?? "";
            Rebind();
        }
    }

    public void Rebind()
    {
        if (_dataSource == null || _sourceMember.Length == 0 || _targetMember.Length == 0 || _valueMember.Length == 0)
        {
            return;
        }

        if (ListBindingHelper.GetList(_dataSource, "") is not IEnumerable list)
        {
            return;
        }

        var props = ListBindingHelper.GetListItemProperties(list);
        PropertyDescriptor? sp = props.Find(_sourceMember, true);
        PropertyDescriptor? tp = props.Find(_targetMember, true);
        PropertyDescriptor? vp = props.Find(_valueMember, true);
        if (sp == null || tp == null || vp == null)
        {
            return;
        }

        var links = new List<SankeyLink>();
        foreach (var o in list)
        {
            var raw = vp.GetValue(o);
            if (raw == null || raw is DBNull)
            {
                continue;
            }

            links.Add(new SankeyLink(
                Convert.ToString(sp.GetValue(o), CultureInfo.CurrentCulture) ?? "",
                Convert.ToString(tp.GetValue(o), CultureInfo.CurrentCulture) ?? "",
                Convert.ToDouble(raw, CultureInfo.InvariantCulture)));
        }

        SetLinks(links);
    }

    private string Fmt(double v) => ChartMath.Format(v, _format, compact: true);

    /// <summary>
    /// The links that are drawn: back-links that would close a loop are left out.
    /// </summary>
    public IReadOnlyList<SankeyLink> ActiveLinks
    {
        get
        {
            var active = new List<SankeyLink>();
            var outs = new Dictionary<string, List<string>>();
            bool Reaches(string from, string to)
            {
                var seen = new HashSet<string>();
                var stack = new Stack<string>();
                stack.Push(from);
                while (stack.Count > 0)
                {
                    var n = stack.Pop();
                    if (n == to)
                    {
                        return true;
                    }

                    if (!seen.Add(n))
                    {
                        continue;
                    }

                    if (outs.TryGetValue(n, out var l))
                    {
                        l.ForEach(stack.Push);
                    }
                }

                return false;
            }

            foreach (var l in _links)
            {
                if (Reaches(l.Target, l.Source))
                {
                    continue; // would make a cycle
                }

                active.Add(l);
                (outs.TryGetValue(l.Source, out var list) ? list : outs[l.Source] = []).Add(l.Target);
            }

            return active;
        }
    }

    /// <summary>
    /// Column of each node (0 = sources), by the longest chain of flows into it.
    /// </summary>
    public IReadOnlyDictionary<string, int> NodeColumns
    {
        get
        {
            var links = ActiveLinks;
            var nodes = links.SelectMany(l => new[] { l.Source, l.Target }).Distinct().ToList();
            var ins = links.ToLookup(l => l.Target, l => l.Source);
            var col = new Dictionary<string, int>();
            int Depth(string n, int guard)
            {
                if (col.TryGetValue(n, out var c))
                {
                    return c;
                }

                c = guard > nodes.Count ? 0 : ins[n].Select(p => Depth(p, guard + 1) + 1).DefaultIfEmpty(0).Max();
                col[n] = c;
                return c;
            }

            foreach (var n in nodes)
            {
                Depth(n, 0);
            }

            // nodes with no outgoing flows go to the last column (so all endpoints line up)
            int last = col.Count == 0 ? 0 : col.Values.Max();
            var hasOut = links.Select(l => l.Source).ToHashSet();
            foreach (var n in nodes.Where(n => !hasOut.Contains(n) && ins[n].Any()))
            {
                col[n] = last;
            }

            return col;
        }
    }

    private Color NodeColor(
        string node,
        IReadOnlyDictionary<string, int> cols,
        IReadOnlyList<string> sources,
        XTheme t,
        IReadOnlyList<SankeyLink> links)
    {
        // the first-column node this one gets most of its flow from
        string origin = node;
        for (int guard = 0; guard < 64 && cols.GetValueOrDefault(origin) > 0; guard++)
        {
            var best = links.Where(l => l.Target == origin).OrderByDescending(l => l.Value).FirstOrDefault();
            if (best.Source == null)
            {
                break;
            }

            origin = best.Source;
        }

        int i = sources.ToList().IndexOf(origin);
        return i is >= 0 and < 8 ? ChartPalette.Series(i, t.IsDark) : ColorUtil.Blend(ChartPalette.Surface(t), t.Text, 0.45f);
    }

    private protected override void RenderChart(ChartCanvas g, XTheme t, Rectangle area, bool exporting)
    {
        _nodeRects.Clear();
        foreach (var b in _bands)
        {
            b.Path.Dispose();
        }

        _bands.Clear();
        var links = ActiveLinks;
        if (links.Count == 0)
        {
            g.DrawText(
                DesignMode ? "XSankey: set LinksText" : EmptyText,
                Font,
                area,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var cols = NodeColumns;
        int columns = cols.Values.Max() + 1;
        var nodes = cols.Keys.ToList();
        double Total(string n) => Math.Max(
            links.Where(l => l.Source == n).Sum(l => l.Value),
            links.Where(l => l.Target == n).Sum(l => l.Value));
        // labels: names right of nodes, except the last column (left of them)
        using var bold = new Font(Font, FontStyle.Bold);
        int labelW = nodes.Max(n => g.MeasureText(n, bold).Width + (_showValues
            ? g.MeasureText("  " + Fmt(Total(n)), Font).Width
            : 0)) + S(10);
        labelW = Math.Min(labelW, area.Width / 4);
        float nw = S((float)_nodeWidth);
        var plot = Rectangle.FromLTRB(area.Left, area.Top + S(4), area.Right - labelW, area.Bottom - S(4));
        if (plot.Width < S(60) || plot.Height < S(40))
        {
            return;
        }

        float colGap = columns > 1 ? (plot.Width - nw) / (columns - 1) : 0;
        float pad = Math.Max(S(6f), Math.Min(S(18f), plot.Height * 0.04f));
        // vertical scale from the busiest column
        var byCol = Enumerable.Range(0, columns).Select(c => nodes.Where(n => cols[n] == c).ToList()).ToList();
        double scale = byCol.Where(c => c.Count > 0).Min(c => (plot.Height - pad * (c.Count - 1)) / Math.Max(1e-9, c.Sum(Total)));
        // order within columns: by barycenter of neighbours, a few sweeps left→right and back
        var pos = new Dictionary<string, double>();
        for (int c = 0; c < columns; c++)
        {
            for (int i = 0; i < byCol[c].Count; i++)
            {
                pos[byCol[c][i]] = i;
            }
        }

        for (int sweep = 0; sweep < 6; sweep++)
        {
            bool forward = sweep % 2 == 0;
            for (int ci = 1; ci < columns; ci++)
            {
                int c = forward ? ci : columns - 1 - ci;
                double Bary(string n)
                {
                    var nb = (forward
                        ? links.Where(l => l.Target == n).Select(l => (l.Source, l.Value))
                        : links.Where(l => l.Source == n).Select(l => (Source: l.Target, l.Value))).ToList();
                    double w = nb.Sum(x => x.Value);
                    return w <= 0 ? pos[n] : nb.Sum(x => pos[x.Source] * x.Value) / w;
                }

                byCol[c] = [.. byCol[c].OrderBy(Bary)];
                for (int i = 0; i < byCol[c].Count; i++)
                {
                    pos[byCol[c][i]] = i;
                }
            }
        }

        for (int c = 0; c < columns; c++)
        {
            double colH = byCol[c].Sum(n => Total(n) * scale) + pad * (byCol[c].Count - 1);
            float y = plot.Top + (float)(plot.Height - colH) / 2;
            float x = plot.Left + c * colGap;
            foreach (var n in byCol[c])
            {
                float h = Math.Max(S(2f), (float)(Total(n) * scale));
                _nodeRects[n] = new RectangleF(x, y, nw, h);
                y += h + pad;
            }
        }

        var sources = byCol[0];
        var colorOf = nodes.ToDictionary(n => n, n => NodeColor(n, cols, sources, t, links));
        // bands: stacked at each node's side in the order of the node at the other end (fewer crossings)
        var outOffset = nodes.ToDictionary(n => n, _ => 0f);
        var inOffset = nodes.ToDictionary(n => n, _ => 0f);
        var ordered = links
            .Select((l, i) => (l, i))
            .OrderBy(x => _nodeRects[x.l.Source].Top)
            .ThenBy(x => _nodeRects[x.l.Target].Top)
            .ToList();
        var bandGeo = new (float Y0, float Y1, float H)[links.Count];
        foreach (var (l, i) in ordered.OrderBy(x => _nodeRects[x.l.Target].Top))
        {
            float h = (float)(l.Value * scale);
            bandGeo[i].Y0 = _nodeRects[l.Source].Top + outOffset[l.Source];
            outOffset[l.Source] += h;
            bandGeo[i].H = h;
        }

        foreach (var (l, i) in ordered.OrderBy(x => _nodeRects[x.l.Source].Top))
        {
            bandGeo[i].Y1 = _nodeRects[l.Target].Top + inOffset[l.Target];
            inOffset[l.Target] += bandGeo[i].H;
        }

        bool anyHover = !exporting && (_hoverNode != null || _hoverLink >= 0);
        for (int i = 0; i < links.Count; i++)
        {
            var l = links[i];
            var a = _nodeRects[l.Source];
            var b = _nodeRects[l.Target];
            var (y0, y1, h) = bandGeo[i];
            float x0 = a.Right;
            float x1 = b.Left;
            float mx = (x0 + x1) / 2;
            var path = new GraphicsPath();
            path.AddBezier(x0, y0, mx, y0, mx, y1, x1, y1);
            path.AddLine(x1, y1, x1, y1 + h);
            path.AddBezier(x1, y1 + h, mx, y1 + h, mx, y0 + h, x0, y0 + h);
            path.CloseFigure();
            _bands.Add((l, path));
            bool lit = !anyHover || i == _hoverLink || _hoverNode != null && (l.Source == _hoverNode || l.Target == _hoverNode);
            using var br = new SolidBrush(ColorUtil.WithAlpha(colorOf[l.Source], lit ? (anyHover ? 170 : 110) : 28));
            g.FillPath(br, path);
        }

        foreach (var n in nodes)
        {
            var r = _nodeRects[n];
            bool lit = !anyHover || n == _hoverNode || _hoverLink >= 0 && (links[_hoverLink].Source == n || links[_hoverLink].Target == n);
            g.FillRound(lit ? colorOf[n] : ColorUtil.WithAlpha(colorOf[n], 90), r, S(2f));
            bool last = cols[n] == columns - 1 && columns > 1;
            int ly = (int)(r.Top + r.Height / 2 - Font.Height / 2f);
            string value = _showValues ? Fmt(Total(n)) : "";
            int nameW = g.MeasureText(n, bold, Size.Empty, TextFormatFlags.NoPadding).Width;
            if (last)
            {
                var lr = new Rectangle((int)r.Right + S(6), ly, labelW - S(6), Font.Height);
                g.DrawText(
                    n,
                    bold,
                    lr,
                    t.Text,
                    TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                if (value.Length > 0)
                {
                    g.DrawText(
                        value,
                        Font,
                        new Rectangle(lr.Left + nameW + S(6), ly, Math.Max(0, lr.Width - nameW - S(6)), Font.Height),
                        t.TextMuted,
                        TextFormatFlags.Left | TextFormatFlags.NoPadding);
                }
            }
            else
            {
                var lr = new Rectangle((int)r.Right + S(6), ly, (int)Math.Max(S(40), colGap - nw - S(12)), Font.Height);
                g.DrawText(
                    n,
                    bold,
                    lr,
                    t.Text,
                    TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                if (value.Length > 0 && nameW + S(60) < lr.Width)
                {
                    g.DrawText(
                        value,
                        Font,
                        new Rectangle(lr.Left + nameW + S(6), ly, lr.Width - nameW - S(6), Font.Height),
                        t.TextMuted,
                        TextFormatFlags.Left | TextFormatFlags.NoPadding);
                }
            }
        }

        if (!exporting && _hoverLink >= 0 && _hoverLink < links.Count)
        {
            var l = links[_hoverLink];
            double fromTotal = Math.Max(1e-12, links.Where(x => x.Source == l.Source).Sum(x => x.Value));
            double toTotal = Math.Max(1e-12, links.Where(x => x.Target == l.Target).Sum(x => x.Value));
            PaintTooltip(
                g,
                t,
                _mouse,
                $"{l.Source} → {l.Target}",
                [
                    (colorOf[l.Source], Fmt(l.Value), "flow"),
                    (ColorUtil.WithAlpha(colorOf[l.Source], 110), $"{l.Value / fromTotal:P1}", "of " + l.Source),
                    (ColorUtil.WithAlpha(colorOf[l.Source], 110), $"{l.Value / toTotal:P1}", "of " + l.Target)]);
        }
        else if (!exporting && _hoverNode != null && _nodeRects.ContainsKey(_hoverNode))
        {
            double inV = links.Where(l => l.Target == _hoverNode).Sum(l => l.Value);
            double outV = links.Where(l => l.Source == _hoverNode).Sum(l => l.Value);
            var rows = new List<(Color, string, string)>();
            if (inV > 0)
            {
                rows.Add((colorOf[_hoverNode], Fmt(inV), "in"));
            }

            if (outV > 0)
            {
                rows.Add((colorOf[_hoverNode], Fmt(outV), "out"));
            }

            PaintTooltip(g, t, _mouse, _hoverNode, rows);
        }
    }

    /// <summary>
    /// The node under a client point (its bar or a little around it).
    /// </summary>
    public string? NodeAt(Point p) => _nodeRects.FirstOrDefault(kv => RectangleF.Inflate(kv.Value, S(3f), S(2f)).Contains(p)).Key;

    /// <summary>
    /// Index into <see cref="ActiveLinks"/> of the band under a point, or -1.
    /// </summary>
    public int LinkAt(Point p)
    {
        for (int i = _bands.Count - 1; i >= 0; i--)
        {
            if (_bands[i].Path.IsVisible(p))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// A node's bar in client coordinates (after the last paint).
    /// </summary>
    public RectangleF GetNodeBounds(string node) => _nodeRects.GetValueOrDefault(node);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = e.Location;
        if (ShowDataTable)
        {
            return;
        }

        var n = NodeAt(e.Location);
        int l = n == null ? LinkAt(e.Location) : -1;
        if (n != _hoverNode || l != _hoverLink || l >= 0)
        {
            _hoverNode = n;
            _hoverLink = l;
            Invalidate();
        }

        Cursor = n != null ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverNode = null;
        _hoverLink = -1;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && NodeAt(e.Location) is { } n)
        {
            NodeClick?.Invoke(this, new SankeyNodeEventArgs(n));
        }
    }

    protected override DataTable BuildTableCore()
    {
        var dt = new DataTable("Flows");
        dt.Columns.Add("From", typeof(string));
        dt.Columns.Add("To", typeof(string));
        dt.Columns.Add("Value", typeof(double));
        dt.Columns.Add("Share of source", typeof(string));
        var links = ActiveLinks;
        foreach (var l in links)
        {
            double total = Math.Max(1e-12, links.Where(x => x.Source == l.Source).Sum(x => x.Value));
            dt.Rows.Add(l.Source, l.Target, l.Value, (l.Value / total).ToString("P1", CultureInfo.CurrentCulture));
        }

        return dt;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var b in _bands)
            {
                b.Path.Dispose();
            }
        }

        base.Dispose(disposing);
    }
}
