using System.Collections;
using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Grid;

public partial class XGrid
{
    private readonly HashSet<int> _expandedDetails = [];
    private readonly Dictionary<int, DetailHost> _detailHosts = [];
    private int _detailRowCount = 8;
    private bool _showDetails = true;
    private string _detailMember = "";
    private PropertyDescriptor? _detailProp;

    /// <summary>
    /// Raised when a child grid is created for an expanded master row.
    /// </summary>
    public event EventHandler<GridDetailEventArgs>? DetailGridCreated;

    [Category("Master-Detail"), DefaultValue(true), Description("Show expandable detail grids when rows have a child list (list property or DataSet relation).")]
    public bool ShowDetails
    {
        get => _showDetails;
        set
        {
            _showDetails = value;
            ResolveDetailProperty();
            RebuildView();
        }
    }

    [Category("Master-Detail"), DefaultValue(""), Description("Child list property / relation name. Empty = the first list property found.")]
    public string DetailMember
    {
        get => _detailMember;
        set
        {
            _detailMember = value ?? "";
            ResolveDetailProperty();
            RebuildView();
        }
    }

    [Category("Master-Detail"), DefaultValue(8), Description("Height of an expanded detail area, in rows.")]
    public int DetailRowCount
    {
        get => _detailRowCount;
        set
        {
            _detailRowCount = Math.Clamp(value, 2, 60);
            RebuildView();
        }
    }

    /// <summary>
    /// True when rows can be expanded to show a detail grid.
    /// </summary>
    [Browsable(false)]
    public bool HasDetails => _detailProp != null;

    private void ResolveDetailProperty()
    {
        _detailProp = null;
        if (!_showDetails || _virtual)
        {
            return;
        }

        foreach (PropertyDescriptor p in _props)
        {
            if (_detailMember.Length > 0 && !string.Equals(p.Name, _detailMember, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var t = p.PropertyType;
            if (t == typeof(string) || t == typeof(byte[]))
            {
                continue;
            }

            if (typeof(IList).IsAssignableFrom(t)
                || typeof(IListSource).IsAssignableFrom(t)
                || (t.IsGenericType && typeof(IEnumerable).IsAssignableFrom(t)))
            {
                _detailProp = p;
                return;
            }
        }
    }

    public bool IsDetailExpanded(int rowIndex) => _expandedDetails.Contains(rowIndex);

    public void ExpandDetail(int rowIndex)
    {
        if (HasDetails && _expandedDetails.Add(rowIndex))
        {
            RebuildView();
        }
    }

    public void CollapseDetail(int rowIndex)
    {
        if (_expandedDetails.Remove(rowIndex))
        {
            RebuildView();
        }
    }

    public void ToggleDetail(int rowIndex)
    {
        if (IsDetailExpanded(rowIndex))
        {
            CollapseDetail(rowIndex);
        }
        else
        {
            ExpandDetail(rowIndex);
        }
    }

    public void CollapseAllDetails()
    {
        _expandedDetails.Clear();
        RebuildView();
    }

    /// <summary>
    /// The child list of a master row.
    /// </summary>
    public object? GetDetailList(int rowIndex) => _detailProp != null && GetRow(rowIndex) is { } row ? _detailProp.GetValue(row) : null;

    /// <summary>
    /// The child grid of an expanded master row, if it exists.
    /// </summary>
    public XGrid? GetDetailGrid(int rowIndex) => _detailHosts.TryGetValue(rowIndex, out var h) ? h.Grid : null;

    private void SyncDetails()
    {
        _expandedDetails.RemoveWhere(r => r >= RowCount);
        foreach (var row in _detailHosts.Keys.ToList())
        {
            if (!_expandedDetails.Contains(row) || !_view.Exists(v => v.IsDetail && v.DataIndex == row && v.DetailSlot == 0))
            {
                var host = _detailHosts[row];
                _detailHosts.Remove(row);
                Controls.Remove(host);
                host.Dispose();
            }
        }

        foreach (int row in _expandedDetails)
        {
            if (_detailHosts.ContainsKey(row) || !_view.Exists(v => v.IsDetail && v.DataIndex == row))
            {
                continue;
            }

            var child = new XGrid
            {
                RowHeight = _rowHeight,
                HeaderHeight = _headerHeight,
                ReadOnly = _readOnly,
                GridLines = _lines,
                AlternatingRows = _alternating,
                ColumnAutoWidth = true,
                Font = Font,
            };
            child.DataSource = GetDetailList(row);
            var host = new DetailHost(child);
            _detailHosts[row] = host;
            Controls.Add(host);
            host.BringToFront();
            DetailGridCreated?.Invoke(this, new GridDetailEventArgs(row, GetRow(row), child));
        }

        _vbar.BringToFront();
        _hbar.BringToFront();
        PositionDetails();
    }

    private void PositionDetails()
    {
        if (_detailHosts.Count == 0)
        {
            return;
        }

        foreach (var (row, host) in _detailHosts)
        {
            int vi = _view.FindIndex(v => v.IsDetail && v.DataIndex == row && v.DetailSlot == 0);
            if (vi < 0)
            {
                host.Visible = false;
                continue;
            }

            int left = _indicatorW + S(18);
            var area = new Rectangle(
                left,
                _rowsRect.Top + (vi - _topRow) * RowH + S(2),
                Math.Max(50, _rowsRect.Width - left - S(6)),
                _detailRowCount * RowH - S(6));
            var visible = Rectangle.Intersect(area, _rowsRect);
            if (visible.Height <= 0)
            {
                host.Visible = false;
                continue;
            }

            host.SetBounds(visible.X, visible.Y, visible.Width, visible.Height);
            host.Grid.SetBounds(0, area.Top - visible.Top, area.Width, area.Height);
            host.Visible = true;
        }
    }

    private void PaintDetailSlot(Graphics g, Rectangle rr, ViewRow row)
    {
        var t = Theme;
        using (var b = new SolidBrush(ColorUtil.Blend(RowBack, t.Text, 0.03f)))
        {
            g.FillRectangle(b, rr);
        }

        using (var a = new SolidBrush(ColorUtil.WithAlpha(t.Accent, 160)))
        {
            g.FillRectangle(a, _indicatorW + S(8), rr.Top, S(2), rr.Height);
        }

        if (row.DetailSlot == _detailRowCount - 1)
        {
            using (var p = new Pen(LineColor))
            {
                g.DrawLine(p, 0, rr.Bottom - 1, rr.Right, rr.Bottom - 1);
            }
        }
    }

    private void PaintDetailExpander(Graphics g, int y, int dataIndex)
    {
        var t = Theme;
        bool expanded = _expandedDetails.Contains(dataIndex);
        var r = new RectangleF(0, y, _indicatorW, RowH);
        var old = g.SmoothingMode;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Painter.Chevron(g, expanded ? t.Accent : t.TextMuted, r, S(8f), expanded ? ArrowDirection.Down : ArrowDirection.Right, S(1.5f));
        g.SmoothingMode = old;
    }
}
