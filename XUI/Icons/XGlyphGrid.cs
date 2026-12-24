using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;

namespace XUI.Icons;

/// <summary>
/// A virtual, keyboard-navigable grid of characters (thousands of cells stay fast) with optional captions,
/// a themed scroll bar, hover and selection. Used by the icon picker and <see cref="XCharMap"/>.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(CellSize), nameof(ShowNames), nameof(ShowGridLines), nameof(GlyphScale))]
[DefaultEvent(nameof(SelectionChanged))]
[Description("Virtual grid of glyphs/characters with keyboard navigation and a themed scroll bar.")]
public class XGlyphGrid : XControl
{
    private readonly XScrollBar _bar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private IReadOnlyList<GlyphCell> _cells = [];
    private int _cellSize = 44;
    private int _scroll;
    private int _hot = -1;
    private int _selected = -1;
    private float _glyphScale = 0.55f;
    private bool _barShown;
    private bool _names;
    private bool _grid = true;
    private readonly Dictionary<(string, int), Font> _fonts = [];

    public XGlyphGrid()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.UserMouse, true);
        TabStop = true;
        AnimationDuration = 0;
        _bar.Scroll += (_, _) =>
        {
            _scroll = _bar.Value;
            Invalidate();
        };
        Controls.Add(_bar);
    }

    protected override Size DefaultSize => new(360, 260);

    public event EventHandler? SelectionChanged;

    /// <summary>
    /// Double-click or Enter on a cell.
    /// </summary>
    public event EventHandler? CellActivated;

    public event EventHandler? HotCellChanged;

    [Category("Layout"), DefaultValue(44), Description("Cell width/height in logical pixels.")]
    public int CellSize
    {
        get => _cellSize;
        set
        {
            _cellSize = Math.Clamp(value, 20, 200);
            ClearFonts();
            UpdateBar();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(0.55f), Description("Glyph height as a fraction of the cell.")]
    public float GlyphScale
    {
        get => _glyphScale;
        set
        {
            _glyphScale = Math.Clamp(value, 0.2f, 0.95f);
            ClearFonts();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Write each cell's name under its glyph.")]
    public bool ShowNames
    {
        get => _names;
        set
        {
            _names = value;
            UpdateBar();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("No characters"), Localizable(true), Description("Shown when there are no cells.")]
    public string EmptyText
    {
        get => _empty;
        set
        {
            _empty = value ?? "";
            Invalidate();
        }
    }

    private string _empty = "No characters";

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowGridLines
    {
        get => _grid;
        set
        {
            _grid = value;
            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<GlyphCell> Cells => _cells;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selected;
        set
        {
            value = _cells.Count == 0 ? -1 : Math.Clamp(value, -1, _cells.Count - 1);
            if (value == _selected)
            {
                return;
            }

            _selected = value;
            EnsureVisible(value);
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Browsable(false)]
    public GlyphCell? SelectedCell => _selected >= 0 && _selected < _cells.Count ? _cells[_selected] : null;

    [Browsable(false)]
    public GlyphCell? HotCell => _hot >= 0 && _hot < _cells.Count ? _cells[_hot] : null;

    /// <summary>
    /// Replaces the cells, keeping the selection on the same code point when it is still there.
    /// </summary>
    public void SetCells(IEnumerable<GlyphCell> cells)
    {
        var keep = SelectedCell;
        _cells = cells as IReadOnlyList<GlyphCell> ?? cells.ToList();
        _scroll = 0;
        _hot = -1;
        _selected = keep is { } k ? IndexOf(k.Code, k.FontName) : -1;
        UpdateBar();
        if (_selected >= 0)
        {
            EnsureVisible(_selected);
        }

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public int IndexOf(int code, string? fontName = null)
    {
        for (int i = 0; i < _cells.Count; i++)
        {
            if (_cells[i].Code == code
                && (fontName == null || string.Equals(_cells[i].FontName, fontName, StringComparison.OrdinalIgnoreCase)))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// Selects the cell with this code point; returns false when it is not shown.
    /// </summary>
    public bool SelectCode(int code)
    {
        int i = IndexOf(code);
        if (i >= 0)
        {
            SelectedIndex = i;
        }

        return i >= 0;
    }

    // ---- geometry ----

    private int BaseCellW => S(_cellSize) + (_names ? S(28) : 0);

    private int AvailableW => Math.Max(1, Width - (_barShown ? BarW : 0) - S(2));

    /// <summary>
    /// Cells stretch so the columns fill the width (no ragged gutter on the right).
    /// </summary>
    private int CellW => Math.Max(BaseCellW, AvailableW / Math.Max(1, AvailableW / BaseCellW));

    private int CellH => S(_cellSize) + (_names ? Font.Height + S(2) : 0);
    private int BarW => S(12);
    private int Columns => Math.Max(1, AvailableW / BaseCellW);
    private int Rows => (_cells.Count + Columns - 1) / Columns;
    private int ContentH => Rows * CellH + S(2);

    public Rectangle GetCellBounds(int index)
    {
        int cols = Columns;
        return new Rectangle(S(1) + index % cols * CellW, S(1) + index / cols * CellH - _scroll, CellW, CellH);
    }

    public int CellAt(Point p)
    {
        if (p.X >= Width - (_barShown ? BarW : 0))
        {
            return -1;
        }

        int col = (p.X - S(1)) / CellW;
        int row = (p.Y - S(1) + _scroll) / CellH;
        if (p.X < S(1) || col >= Columns || p.Y + _scroll < S(1))
        {
            return -1;
        }

        int i = row * Columns + col;
        return i >= 0 && i < _cells.Count ? i : -1;
    }

    public void EnsureVisible(int index)
    {
        if (index < 0 || Height <= 0)
        {
            return;
        }

        int top = index / Columns * CellH;
        int bottom = top + CellH + S(2);
        if (top < _scroll)
        {
            _scroll = top;
        }
        else if (bottom > _scroll + Height)
        {
            _scroll = bottom - Height;
        }

        ClampScroll();
    }

    private void ClampScroll()
    {
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, ContentH - Height));
        if (_barShown)
        {
            _bar.Value = _scroll;
        }

        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateBar();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        UpdateBar();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ClearFonts();
        UpdateBar();
    }

    private void UpdateBar()
    {
        _barShown = false;
        bool need = ContentH > Height;
        _barShown = _bar.Visible = need; // own flag: Visible reads false while the parent form is hidden
        if (need)
        {
            _bar.SetBounds(Width - BarW, 0, BarW, Height);
            _bar.Maximum = ContentH;
            _bar.LargeChange = Math.Max(1, Height);
            _bar.SmallChange = CellH;
        }

        ClampScroll();
        // size, font, DPI or cell size changed the geometry: keep the selection in view
        if (_selected >= 0)
        {
            EnsureVisible(_selected);
        }
    }

    private Font FontFor(string name)
    {
        int px = Math.Max(6, (int)(S(_cellSize) * _glyphScale));
        if (!_fonts.TryGetValue((name, px), out var f))
        {
            try
            {
                f = new Font(name, px, FontStyle.Regular, GraphicsUnit.Pixel);
            }
            catch (ArgumentException)
            {
                f = new Font(Font.FontFamily, px, GraphicsUnit.Pixel);
            }

            _fonts[(name, px)] = f;
        }

        return f;
    }

    private void ClearFonts()
    {
        foreach (var f in _fonts.Values)
        {
            f.Dispose();
        }

        _fonts.Clear();
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(t.InputBack))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        if (_cells.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                _empty,
                Font,
                ClientRectangle,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int cols = Columns;
        int first = Math.Max(0, _scroll / CellH * cols);
        int last = Math.Min(_cells.Count - 1, (_scroll + Height) / CellH * cols + cols - 1);
        using var gridPen = new Pen(Color.FromArgb(70, t.Border));
        bool focused = Focused;
        for (int i = first; i <= last; i++)
        {
            var rc = GetCellBounds(i);
            var cell = _cells[i];
            var inner = Rectangle.Inflate(rc, -S(2), -S(2));
            Color fore = t.Text;
            if (i == _selected)
            {
                Painter.FillShape(g, focused ? t.Accent : t.Selection, inner, S(4), CornerShape);
                fore = focused ? t.AccentText : t.SelectionText;
            }
            else if (i == _hot)
            {
                Painter.FillShape(g, t.SurfaceHover, inner, S(4), CornerShape);
            }

            if (_grid && i != _selected && i != _hot)
            {
                g.DrawRectangle(gridPen, rc.X, rc.Y, rc.Width - 1, rc.Height - 1);
            }

            var glyphRect = new Rectangle(rc.X, rc.Y, rc.Width, S(_cellSize));
            TextRenderer.DrawText(g, cell.Text, FontFor(cell.FontName), glyphRect, fore,
                TextFormatFlags.HorizontalCenter
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding
                    | TextFormatFlags.SingleLine);
            if (_names)
            {
                TextRenderer.DrawText(g, cell.Name ?? cell.Hex, Font, new Rectangle(
                    rc.X + S(2),
                    rc.Y + S(_cellSize) - S(4),
                    rc.Width - S(4),
                    Font.Height + S(2)),
                    i == _selected ? fore : t.TextMuted, TextFormatFlags.HorizontalCenter
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPrefix
                        | TextFormatFlags.SingleLine);
            }
        }
    }

    // ---- input ----

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = CellAt(e.Location);
        if (h != _hot)
        {
            _hot = h;
            Invalidate();
            HotCellChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hot != -1)
        {
            _hot = -1;
            Invalidate();
            HotCellChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        int i = CellAt(e.Location);
        if (i >= 0)
        {
            SelectedIndex = i;
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (CellAt(e.Location) is >= 0 and var i && i == _selected)
        {
            CellActivated?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_barShown)
        {
            return;
        }

        _scroll -= Math.Sign(e.Delta) * CellH * 2;
        ClampScroll();
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
            || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_cells.Count == 0)
        {
            return;
        }

        int cols = Columns;
        int page = Math.Max(1, Height / CellH) * cols;
        int cur = Math.Max(0, _selected);
        int? next = e.KeyCode switch
        {
            Keys.Left => cur - 1,
            Keys.Right => _selected < 0 ? 0 : cur + 1,
            Keys.Up => cur - cols,
            Keys.Down => _selected < 0 ? 0 : cur + cols,
            Keys.Home => e.Control ? 0 : cur - cur % cols,
            Keys.End => e.Control ? _cells.Count - 1 : Math.Min(_cells.Count - 1, cur - cur % cols + cols - 1),
            Keys.PageUp => cur - page,
            Keys.PageDown => cur + page,
            _ => null,
        };
        if (next is { } n)
        {
            SelectedIndex = Math.Clamp(n, 0, _cells.Count - 1);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter && _selected >= 0)
        {
            CellActivated?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ClearFonts();
        }

        base.Dispose(disposing);
    }
}
