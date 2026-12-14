using System.Collections;
using System.ComponentModel;
using System.Globalization;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

internal sealed class ColumnHeaderStrip
{
    private readonly Control _owner;
    private readonly XListColumnCollection _columns;
    private readonly List<(XListColumn Column, Rectangle Bounds)> _rects = [];
    private XListColumn? _hot;
    private XListColumn? _pressed;
    private XListColumn? _resizing;
    private int _resizeStartX;
    private int _resizeStartW;

    public ColumnHeaderStrip(Control owner, XListColumnCollection columns)
    {
        _owner = owner;
        _columns = columns;
    }

    public IReadOnlyList<(XListColumn Column, Rectangle Bounds)> Rects => _rects;
    public bool IsResizing => _resizing != null;

    public event Action<XListColumn>? ColumnClick;
    public event Action<XListColumn>? FitRequested;
    public event Action? Resized;

    private int S(int v) => (int)Math.Round(v * _owner.DeviceDpi / 96f);

    /// <summary>
    /// Total logical-to-device width of the visible columns (fill columns count their Width).
    /// </summary>
    public int TotalWidth => _columns.Where(c => c.Visible).Sum(c => S(c.Width));

    /// <summary>
    /// Lays out the columns starting at x (already scrolled), filling to clientWidth when a column has FillWidth.
    /// </summary>
    public void Layout(int x, int top, int height, int clientWidth)
    {
        _rects.Clear();
        var vis = _columns.Where(c => c.Visible).ToList();
        int total = vis.Sum(c => S(c.Width));
        int extra = Math.Max(0, clientWidth - total);
        var fill = vis.LastOrDefault(c => c.FillWidth);
        foreach (var c in vis)
        {
            int w = S(c.Width) + (c == fill ? extra : 0);
            _rects.Add((c, new Rectangle(x, top, w, height)));
            x += w;
        }
    }

    public Rectangle BoundsOf(XListColumn c) => _rects.FirstOrDefault(r => r.Column == c).Bounds;

    public void Paint(Graphics g, XTheme t, Font font, Rectangle area)
    {
        using (var b = new SolidBrush(t.IsDark ? ColorUtil.Lighten(t.Window, 0.04f) : ColorUtil.Darken(t.Window, 0.03f)))
        {
            g.FillRectangle(b, area);
        }

        using var sep = new Pen(ColorUtil.WithAlpha(t.Text, 30));
        using var bold = new Font(font, FontStyle.Bold);
        foreach (var (c, r) in _rects)
        {
            if (r.Right < area.Left || r.Left > area.Right)
            {
                continue;
            }

            if (c == _pressed)
            {
                using (var b = new SolidBrush(t.SurfacePressed))
                {
                    g.FillRectangle(b, r);
                }
            }
            else if (c == _hot && c.AllowSort)
            {
                using (var b = new SolidBrush(ColorUtil.WithAlpha(t.Text, 14)))
                {
                    g.FillRectangle(b, r);
                }
            }

            int sortW = c.SortOrder != SortOrder.None ? S(16) : 0;
            var tr = Rectangle.FromLTRB(r.Left + S(10), r.Top, r.Right - S(8) - sortW, r.Bottom);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | c.Alignment switch
            {
                HorizontalAlignment.Right => TextFormatFlags.Right,
                HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
                _ => TextFormatFlags.Left,
            };
            TextRenderer.DrawText(
                g,
                c.Text,
                c.SortOrder != SortOrder.None ? bold : font,
                tr,
                c.SortOrder != SortOrder.None ? t.Text : t.TextMuted,
                flags);
            if (sortW > 0)
            {
                Painter.Chevron(
                    g,
                    t.Accent,
                    new RectangleF(r.Right - S(8) - sortW, r.Top, sortW, r.Height),
                    S(8) * 1f,
                    c.SortOrder == SortOrder.Ascending ? ArrowDirection.Up : ArrowDirection.Down,
                    1.4f * _owner.DeviceDpi / 96f);
            }

            g.DrawLine(sep, r.Right - 1, r.Top + S(7), r.Right - 1, r.Bottom - S(7));
        }

        g.DrawLine(sep, area.Left, area.Bottom - 1, area.Right, area.Bottom - 1);
    }

    private XListColumn? EdgeAt(Point p)
    {
        foreach (var (c, r) in _rects)
        {
            if (c.AllowResize && Math.Abs(p.X - r.Right) <= S(4) && p.Y >= r.Top && p.Y < r.Bottom)
            {
                return c;
            }
        }

        return null;
    }

    private XListColumn? ColumnAt(Point p) => _rects.FirstOrDefault(r => r.Bounds.Contains(p)).Column;

    /// <summary>
    /// Returns true when the header took the event.
    /// </summary>
    public bool MouseDown(MouseEventArgs e, Rectangle area)
    {
        if (!area.Contains(e.Location) || e.Button != MouseButtons.Left)
        {
            return false;
        }

        if (EdgeAt(e.Location) is { } edge)
        {
            if (e.Clicks >= 2)
            {
                FitRequested?.Invoke(edge);
                return true;
            }

            _resizing = edge;
            _resizeStartX = e.X;
            _resizeStartW = edge.Width;
            _owner.Capture = true;
            return true;
        }

        _pressed = ColumnAt(e.Location);
        _owner.Invalidate();
        return true;
    }

    public bool MouseMove(MouseEventArgs e, Rectangle area)
    {
        if (_resizing != null)
        {
            float dpi = _owner.DeviceDpi / 96f;
            _resizing.Width = Math.Max(_resizing.MinWidth, _resizeStartW + (int)Math.Round((e.X - _resizeStartX) / dpi));
            Resized?.Invoke();
            return true;
        }

        if (!area.Contains(e.Location))
        {
            if (_hot != null)
            {
                _hot = null;
                _owner.Invalidate();
            }

            return false;
        }

        _owner.Cursor = EdgeAt(e.Location) != null ? Cursors.VSplit : Cursors.Default;
        var hot = ColumnAt(e.Location);
        if (hot != _hot)
        {
            _hot = hot;
            _owner.Invalidate();
        }

        return true;
    }

    public bool MouseUp(MouseEventArgs e, Rectangle area)
    {
        if (_resizing != null)
        {
            _resizing = null;
            _owner.Capture = false;
            return true;
        }

        var pressed = _pressed;
        _pressed = null;
        if (pressed == null)
        {
            return false;
        }

        _owner.Invalidate();
        if (ColumnAt(e.Location) == pressed && pressed.AllowSort)
        {
            ColumnClick?.Invoke(pressed);
        }

        return true;
    }

    public void MouseLeave()
    {
        if (_hot != null)
        {
            _hot = null;
            _owner.Invalidate();
        }
    }

    /// <summary>
    /// Cycles a column's sort: ascending → descending → none; other columns are cleared.
    /// </summary>
    public void CycleSort(XListColumn c)
    {
        var next = c.SortOrder switch
        {
            SortOrder.None => SortOrder.Ascending,
            SortOrder.Ascending => SortOrder.Descending,
            _ => SortOrder.None
        };
        foreach (var o in _columns)
        {
            o.SortOrder = SortOrder.None;
        }

        c.SortOrder = next;
    }

    /// <summary>
    /// Compares two raw values for sorting (numbers, dates, strings, nulls first).
    /// </summary>
    public static int Compare(object? a, object? b)
    {
        if (a == null || a == DBNull.Value)
        {
            return b == null || b == DBNull.Value ? 0 : -1;
        }

        if (b == null || b == DBNull.Value)
        {
            return 1;
        }

        if (a is IComparable ca && a.GetType() == b.GetType())
        {
            return ca.CompareTo(b);
        }

        if (IsNumber(a) && IsNumber(b))
        {
            return Convert.ToDouble(a, CultureInfo.InvariantCulture).CompareTo(Convert.ToDouble(b, CultureInfo.InvariantCulture));
        }

        return string.Compare(
            Convert.ToString(a, CultureInfo.CurrentCulture),
            Convert.ToString(b, CultureInfo.CurrentCulture),
            StringComparison.CurrentCultureIgnoreCase);
    }

    private static bool IsNumber(object o) => o is byte
        or sbyte
        or short
        or ushort
        or int
        or uint
        or long
        or ulong
        or float
        or double
        or decimal;

    /// <summary>
    /// Reads a field from an object by property name (cached descriptors).
    /// </summary>
    public static object? ReadField(object? item, string field)
    {
        if (item == null || field.Length == 0)
        {
            return null;
        }

        if (item is IDictionary d)
        {
            return d.Contains(field) ? d[field] : null;
        }

        var pd = TypeDescriptor.GetProperties(item).Find(field, true);
        return pd?.GetValue(item);
    }
}
