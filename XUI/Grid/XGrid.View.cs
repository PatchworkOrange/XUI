using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Grid;

public partial class XGrid
{
    private readonly List<ColLayout> _visibleColumns = [];
    private Rectangle _searchRect;
    private Rectangle _groupRect;
    private Rectangle _headerRect;
    private Rectangle _filterRect;
    private Rectangle _newRowRect;
    private Rectangle _rowsRect;
    private Rectangle _footerRect;
    private int _indicatorW;
    private int _fixedW;
    private int _totalW;
    private int _topRow;
    private int _scrollX;
    private readonly XScrollBar _vbar = new() { Orientation = Orientation.Vertical };
    private readonly XScrollBar _hbar = new() { Orientation = Orientation.Horizontal };
    private XTextBox? _searchBox;
    private readonly List<(XGridColumn Column, Rectangle Bounds, Rectangle Close)> _chips = [];

    private int _rowHeight = 30;
    private int _headerHeight = 34;
    private int _cellPadding = 8;
    private bool _showGroupPanel;
    private bool _showFilterRow;
    private bool _showFooter;
    private bool _showSearch;
    private bool _showIndicator;
    private bool _alternating = true;
    private bool _hotTrack = true;
    private bool _autoWidth;
    private bool _readOnly;
    private bool _allowSort = true;
    private bool _allowGroup = true;
    private bool _allowReorder = true;
    private bool _allowResize = true;
    private bool _allowDelete;
    private bool _allowAdd;
    private bool _multiSelect = true;
    private GridSelectionMode _selectionMode = GridSelectionMode.FullRow;
    private GridLineStyle _lines = GridLineStyle.Horizontal;
    private string _emptyText = "No data to display";
    private string _groupPanelText = "Drag a column header here to group by that column";
    private string _newRowText = "Click here to add a new row";
    private Color _headerBack;
    private Color _headerFore;
    private Color _rowBack;
    private Color _altBack;
    private Color _rowFore;
    private Color _selBack;
    private Color _selFore;
    private Color _hotBack;
    private Color _lineColor;
    private Color _focusBorder;
    private Color _groupBack;
    private Color _groupFore;
    private Color _footerBack;
    private Color _footerFore;
    private Color _groupPanelBack;
    private Color _filterBack;
    private Color _searchHighlight;
    private Font? _headerFont;
    private Font? _groupFont;

    private void InitView()
    {
        _vbar.Scroll += (_, _) =>
        {
            if (CardMode)
            {
                _cardScroll = _vbar.Value;
            }
            else
            {
                _topRow = _vbar.Value;
            }

            PositionEditor();
            PositionDetails();
            Invalidate();
        };
        _hbar.Scroll += (_, _) =>
        {
            _scrollX = _hbar.Value;
            PositionEditor();
            PositionDetails();
            Invalidate();
        };
        _vbar.Cursor = _hbar.Cursor = Cursors.Default;
        Controls.Add(_vbar);
        Controls.Add(_hbar);
    }

    #region Appearance & behaviour properties

    [Category("Layout"), DefaultValue(30)]
    public int RowHeight
    {
        get => _rowHeight;
        set
        {
            _rowHeight = Math.Clamp(value, 16, 200);
            OnLayoutChanged();
        }
    }

    [Category("Layout"), DefaultValue(34)]
    public int HeaderHeight
    {
        get => _headerHeight;
        set
        {
            _headerHeight = Math.Clamp(value, 16, 120);
            OnLayoutChanged();
        }
    }

    [Category("Layout"), DefaultValue(8)]
    public int CellPadding
    {
        get => _cellPadding;
        set
        {
            _cellPadding = Math.Clamp(value, 0, 40);
            Invalidate();
        }
    }

    [Category("Layout"), DefaultValue(false), Description("Stretch columns to fill the width (no horizontal scrolling).")]
    public bool ColumnAutoWidth
    {
        get => _autoWidth;
        set
        {
            _autoWidth = value;
            OnLayoutChanged();
        }
    }

    [Category("Options"), DefaultValue(false)]
    public bool ShowGroupPanel
    {
        get => _showGroupPanel;
        set
        {
            _showGroupPanel = value;
            OnLayoutChanged();
        }
    }

    [Category("Options"), DefaultValue(false), Description("Row under the header for typing per-column filters.")]
    public bool ShowFilterRow
    {
        get => _showFilterRow;
        set
        {
            _showFilterRow = value;
            OnLayoutChanged();
        }
    }

    [Category("Options"), DefaultValue(false), Description("Footer with per-column summaries.")]
    public bool ShowFooter
    {
        get => _showFooter;
        set
        {
            _showFooter = value;
            OnLayoutChanged();
        }
    }

    [Category("Options"), DefaultValue(false), Description("Search box above the grid.")]
    public bool ShowSearchPanel
    {
        get => _showSearch;
        set
        {
            _showSearch = value;
            EnsureSearchBox();
            OnLayoutChanged();
        }
    }

    [Category("Options"), DefaultValue(false), Description("Narrow column at the left showing the focused row.")]
    public bool ShowRowIndicator
    {
        get => _showIndicator;
        set
        {
            _showIndicator = value;
            OnLayoutChanged();
        }
    }

    [Category("Options"), DefaultValue(true)]
    public bool AlternatingRows
    {
        get => _alternating;
        set
        {
            _alternating = value;
            Invalidate();
        }
    }

    [Category("Options"), DefaultValue(true)]
    public bool HighlightHotRow
    {
        get => _hotTrack;
        set
        {
            _hotTrack = value;
            Invalidate();
        }
    }

    [Category("Options"), DefaultValue(GridLineStyle.Horizontal)]
    public GridLineStyle GridLines
    {
        get => _lines;
        set
        {
            _lines = value;
            Invalidate();
        }
    }

    [Category("Options"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            CancelEdit();
        }
    }

    [Category("Options"), DefaultValue(true)]
    public bool AllowSorting
    {
        get => _allowSort;
        set => _allowSort = value;
    }

    [Category("Options"), DefaultValue(true)]
    public bool AllowGrouping
    {
        get => _allowGroup;
        set => _allowGroup = value;
    }

    [Category("Options"), DefaultValue(true)]
    public bool AllowColumnReorder
    {
        get => _allowReorder;
        set => _allowReorder = value;
    }

    [Category("Options"), DefaultValue(true)]
    public bool AllowColumnResize
    {
        get => _allowResize;
        set => _allowResize = value;
    }

    [Category("Options"), DefaultValue(false), Description("Delete key removes selected rows from the list.")]
    public bool AllowDelete
    {
        get => _allowDelete;
        set => _allowDelete = value;
    }

    [Category("Options"), DefaultValue(false), Description("Shows a new-item row (needs an IBindingList that allows new items).")]
    public bool AllowAddRow
    {
        get => _allowAdd;
        set
        {
            _allowAdd = value;
            OnLayoutChanged();
        }
    }

    [Category("Options"), DefaultValue(true)]
    public bool MultiSelect
    {
        get => _multiSelect;
        set => _multiSelect = value;
    }

    [Category("Options"), DefaultValue(GridSelectionMode.FullRow)]
    public GridSelectionMode SelectionMode
    {
        get => _selectionMode;
        set
        {
            _selectionMode = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("No data to display"), Localizable(true)]
    public string EmptyText
    {
        get => _emptyText;
        set
        {
            _emptyText = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("Drag a column header here to group by that column"), Localizable(true)]
    public string GroupPanelText
    {
        get => _groupPanelText;
        set
        {
            _groupPanelText = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("Click here to add a new row"), Localizable(true)]
    public string NewRowText
    {
        get => _newRowText;
        set
        {
            _newRowText = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(null)]
    public Font? HeaderFont
    {
        get => _headerFont;
        set
        {
            _headerFont = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(null)]
    public Font? GroupRowFont
    {
        get => _groupFont;
        set
        {
            _groupFont = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color HeaderBackColor
    {
        get => _headerBack;
        set
        {
            _headerBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color HeaderForeColor
    {
        get => _headerFore;
        set
        {
            _headerFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color RowBackColor
    {
        get => _rowBack;
        set
        {
            _rowBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color AlternateRowBackColor
    {
        get => _altBack;
        set
        {
            _altBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color RowForeColor
    {
        get => _rowFore;
        set
        {
            _rowFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color SelectedRowBackColor
    {
        get => _selBack;
        set
        {
            _selBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color SelectedRowForeColor
    {
        get => _selFore;
        set
        {
            _selFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color HotRowBackColor
    {
        get => _hotBack;
        set
        {
            _hotBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color GridLineColor
    {
        get => _lineColor;
        set
        {
            _lineColor = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color FocusedCellBorderColor
    {
        get => _focusBorder;
        set
        {
            _focusBorder = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color GroupRowBackColor
    {
        get => _groupBack;
        set
        {
            _groupBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color GroupRowForeColor
    {
        get => _groupFore;
        set
        {
            _groupFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color FooterBackColor
    {
        get => _footerBack;
        set
        {
            _footerBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color FooterForeColor
    {
        get => _footerFore;
        set
        {
            _footerFore = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color GroupPanelBackColor
    {
        get => _groupPanelBack;
        set
        {
            _groupPanelBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color FilterRowBackColor
    {
        get => _filterBack;
        set
        {
            _filterBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color SearchHighlightColor
    {
        get => _searchHighlight;
        set
        {
            _searchHighlight = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeHeaderBackColor() => !_headerBack.IsEmpty;
    private bool ShouldSerializeHeaderForeColor() => !_headerFore.IsEmpty;
    private bool ShouldSerializeRowBackColor() => !_rowBack.IsEmpty;
    private bool ShouldSerializeAlternateRowBackColor() => !_altBack.IsEmpty;
    private bool ShouldSerializeRowForeColor() => !_rowFore.IsEmpty;
    private bool ShouldSerializeSelectedRowBackColor() => !_selBack.IsEmpty;
    private bool ShouldSerializeSelectedRowForeColor() => !_selFore.IsEmpty;
    private bool ShouldSerializeHotRowBackColor() => !_hotBack.IsEmpty;
    private bool ShouldSerializeGridLineColor() => !_lineColor.IsEmpty;
    private bool ShouldSerializeFocusedCellBorderColor() => !_focusBorder.IsEmpty;
    private bool ShouldSerializeGroupRowBackColor() => !_groupBack.IsEmpty;
    private bool ShouldSerializeGroupRowForeColor() => !_groupFore.IsEmpty;
    private bool ShouldSerializeFooterBackColor() => !_footerBack.IsEmpty;
    private bool ShouldSerializeFooterForeColor() => !_footerFore.IsEmpty;
    private bool ShouldSerializeGroupPanelBackColor() => !_groupPanelBack.IsEmpty;
    private bool ShouldSerializeFilterRowBackColor() => !_filterBack.IsEmpty;
    private bool ShouldSerializeSearchHighlightColor() => !_searchHighlight.IsEmpty;
    private void ResetHeaderBackColor() => HeaderBackColor = Color.Empty;
    private void ResetHeaderForeColor() => HeaderForeColor = Color.Empty;
    private void ResetRowBackColor() => RowBackColor = Color.Empty;
    private void ResetAlternateRowBackColor() => AlternateRowBackColor = Color.Empty;
    private void ResetRowForeColor() => RowForeColor = Color.Empty;
    private void ResetSelectedRowBackColor() => SelectedRowBackColor = Color.Empty;
    private void ResetSelectedRowForeColor() => SelectedRowForeColor = Color.Empty;
    private void ResetHotRowBackColor() => HotRowBackColor = Color.Empty;
    private void ResetGridLineColor() => GridLineColor = Color.Empty;
    private void ResetFocusedCellBorderColor() => FocusedCellBorderColor = Color.Empty;
    private void ResetGroupRowBackColor() => GroupRowBackColor = Color.Empty;
    private void ResetGroupRowForeColor() => GroupRowForeColor = Color.Empty;
    private void ResetFooterBackColor() => FooterBackColor = Color.Empty;
    private void ResetFooterForeColor() => FooterForeColor = Color.Empty;
    private void ResetGroupPanelBackColor() => GroupPanelBackColor = Color.Empty;
    private void ResetFilterRowBackColor() => FilterRowBackColor = Color.Empty;
    private void ResetSearchHighlightColor() => SearchHighlightColor = Color.Empty;

    private Color RowBack => _rowBack.Or(Theme.Window);
    private Color AltBack => _altBack.Or(ColorUtil.Blend(RowBack, Theme.Text, Theme.IsDark ? 0.035f : 0.025f));
    private Color RowFore => _rowFore.Or(Theme.Text);
    private Color HeaderBack => _headerBack.Or(Theme.SurfaceAlt);
    private Color LineColor => _lineColor.Or(ColorUtil.Blend(RowBack, Theme.Border, 0.7f));

    #endregion

    #region Layout

    private bool CanAddRows => _allowAdd && !_readOnly && _list is IBindingList { AllowNew: true };

    private void OnLayoutChanged()
    {
        LayoutRegions();
        UpdateScrollBars();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        OnLayoutChanged();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        OnLayoutChanged();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        OnLayoutChanged();
    }

    private int RowH => S(_rowHeight);

    private void EnsureSearchBox()
    {
        if (!_showSearch || _searchBox != null)
        {
            if (_searchBox != null)
            {
                _searchBox.Visible = _showSearch;
            }

            return;
        }

        _searchBox = new XTextBox
        {
            PlaceholderText = "Search...",
            ShowClearButton = true,
            Text = _search
        };
        _searchBox.TextChanged += (_, _) =>
        {
            if (_searchBox.Text != _search)
            {
                SearchText = _searchBox.Text;
            }
        };
        _searchBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Down or Keys.Enter)
            {
                Focus();
                e.Handled = e.SuppressKeyPress = true;
            }
        };
        Controls.Add(_searchBox);
    }

    private void LayoutRegions()
    {
        int y = 0;
        int bar = S(14);
        _indicatorW = _showIndicator || HasDetails ? S(22) : 0;
        _searchRect = _showSearch ? new Rectangle(0, 0, Width, S(46)) : Rectangle.Empty;
        y = _searchRect.Bottom;
        _groupRect = _showGroupPanel ? new Rectangle(0, y, Width, S(46)) : Rectangle.Empty;
        y = Math.Max(y, _groupRect.Bottom);
        LayoutColumns();
        bool hNeeded = !_autoWidth && _indicatorW + _totalW > Width - bar;
        int bottom = Height - (hNeeded ? bar : 0);
        _footerRect = _showFooter ? new Rectangle(0, bottom - RowH - S(4), Width - bar, RowH + S(4)) : Rectangle.Empty;
        if (_showFooter)
        {
            bottom = _footerRect.Top;
        }

        _headerRect = new Rectangle(0, y, Width - bar, S(_headerHeight) + BandDepth * BandRowH);
        y = _headerRect.Bottom;
        _filterRect = _showFilterRow ? new Rectangle(0, y, Width - bar, RowH) : Rectangle.Empty;
        y = Math.Max(y, _filterRect.Bottom);
        _newRowRect = CanAddRows ? new Rectangle(0, y, Width - bar, RowH) : Rectangle.Empty;
        y = Math.Max(y, _newRowRect.Bottom);
        _rowsRect = Rectangle.FromLTRB(0, y, Width - bar, Math.Max(y, bottom));
        _hbar.Visible = hNeeded;
        _vbar.SetBounds(Width - bar, _headerRect.Top, bar, Math.Max(0, bottom - _headerRect.Top));
        _hbar.SetBounds(_indicatorW + _fixedW, Height - bar, Math.Max(0, Width - bar - _indicatorW - _fixedW), bar);
        if (_searchBox != null)
        {
            _searchBox.Visible = _showSearch;
            _searchBox.SetBounds(S(8), S(7), Math.Min(S(320), Width - S(16)), S(32));
        }

        if (CardMode)
        {
            LayoutCardRegions(bar);
        }

        LayoutChips();
        PositionEditor();
        PositionDetails();
    }

    private void LayoutColumns()
    {
        _visibleColumns.Clear();
        var cols = _columns.Where(c => c.Visible).ToList();
        var ordered = cols.Where(c => c.Fixed).Concat(cols.Where(c => !c.Fixed)).ToList();
        var widths = ordered.Select(c => S(c.Width)).ToArray();
        int avail = Width - S(14) - _indicatorW;
        if (_autoWidth && widths.Length > 0)
        {
            int sum = widths.Sum();
            if (sum > 0 && avail > 0)
            {
                double f = (double)avail / sum;
                int acc = 0;
                for (int i = 0; i < widths.Length; i++)
                {
                    widths[i] = i == widths.Length - 1 ? avail - acc : Math.Max(S(ordered[i].MinWidth), (int)(widths[i] * f));
                    acc += widths[i];
                }
            }
        }

        int x = 0;
        _fixedW = 0;
        for (int i = 0; i < ordered.Count; i++)
        {
            _visibleColumns.Add(new ColLayout(ordered[i], x, widths[i], ordered[i].Fixed));
            x += widths[i];
            if (ordered[i].Fixed)
            {
                _fixedW = x;
            }
        }

        _totalW = x;
    }

    private void UpdateScrollBars()
    {
        if (CardMode)
        {
            UpdateCardScroll();
            return;
        }

        int capacity = Math.Max(1, _rowsRect.Height / Math.Max(1, RowH));
        _vbar.Maximum = Math.Max(0, _view.Count - 1);
        _vbar.LargeChange = capacity;
        _vbar.Value = Math.Clamp(_topRow, 0, _vbar.MaxValue);
        _topRow = _vbar.Value;
        int scrollW = Math.Max(1, Width - S(14) - _indicatorW - _fixedW);
        _hbar.Maximum = Math.Max(0, _totalW - _fixedW);
        _hbar.LargeChange = scrollW;
        _hbar.SmallChange = S(40);
        _hbar.Value = Math.Clamp(_scrollX, 0, _hbar.MaxValue);
        _scrollX = _autoWidth ? 0 : _hbar.Value;
        PositionDetails();
    }

    private int VisibleCapacity => Math.Max(1, _rowsRect.Height / Math.Max(1, RowH));

    /// <summary>
    /// Screen x of a column (fixed columns don't scroll).
    /// </summary>
    private int ColLeft(ColLayout c) => _indicatorW + c.X - (c.Fixed ? 0 : _scrollX);

    private Rectangle CellBounds(int viewRow, ColLayout c) =>
        new(ColLeft(c), _rowsRect.Top + (viewRow - _topRow) * RowH, c.Width, RowH);

    private void LayoutChips()
    {
        _chips.Clear();
        if (!_showGroupPanel)
        {
            return;
        }

        int x = _groupRect.Left + S(10);
        int h = S(28);
        int y = _groupRect.Top + (_groupRect.Height - h) / 2;
        using var g = CreateGraphics();
        foreach (var c in _columns.Where(c => c.GroupIndex >= 0).OrderBy(c => c.GroupIndex))
        {
            int w = TextRenderer.MeasureText(g, c.DisplayCaption, Font).Width + S(54);
            var r = new Rectangle(x, y, w, h);
            _chips.Add((c, r, new Rectangle(r.Right - S(22), r.Top + (h - S(16)) / 2, S(16), S(16))));
            x += w + S(18);
            y = Math.Min(y + S(4), _groupRect.Bottom - h - S(2));
        }
    }

    #endregion

    #region Paint

    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        ApplyEditorTheme();
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        g.SmoothingMode = SmoothingMode.None;
        using (var b = new SolidBrush(RowBack))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        EnsureSummaries();

        if (_showSearch)
        {
            using (var b = new SolidBrush(_groupPanelBack.Or(t.SurfaceAlt)))
            {
                g.FillRectangle(b, _searchRect);
            }
        }

        if (_showGroupPanel)
        {
            PaintGroupPanel(g);
        }

        if (CardMode)
        {
            PaintCards(g);
            if (_view.Count == 0 && _emptyText.Length > 0)
            {
                GText(
                    g,
                    _emptyText,
                    Font,
                    _rowsRect,
                    t.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            }

            return;
        }

        PaintRows(g);
        if (_showFilterRow)
        {
            PaintFilterRow(g);
        }

        if (!_newRowRect.IsEmpty)
        {
            PaintNewRow(g);
        }

        PaintHeader(g);
        if (_showFooter)
        {
            PaintFooter(g);
        }

        if (_view.Count == 0 && _emptyText.Length > 0)
        {
            GText(g, DesignMode && _columns.Count == 0 ? "XGrid: set DataSource or use the smart tag to add columns" : _emptyText,
                Font, _rowsRect, t.TextMuted, TextFormatFlags.HorizontalCenter
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.WordBreak);
        }

        if (_hbar.Visible)
        {
            using (var b = new SolidBrush(RowBack))
            {
                g.FillRectangle(b, Width - S(14), Height - S(14), S(14), S(14));
            }
        }

        PaintDragFeedback(g);
        PaintDropIndicator(g);
    }

    private void PaintGroupPanel(Graphics g)
    {
        var t = Theme;
        using (var b = new SolidBrush(_groupPanelBack.Or(t.SurfaceAlt)))
        {
            g.FillRectangle(b, _groupRect);
        }

        using (var p = new Pen(LineColor))
        {
            g.DrawLine(p, 0, _groupRect.Bottom - 1, Width, _groupRect.Bottom - 1);
        }

        if (_chips.Count == 0)
        {
            GText(
                g,
                _groupPanelText,
                Font,
                Rectangle.Inflate(_groupRect, -S(12), 0),
                t.TextMuted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            return;
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 0; i < _chips.Count; i++)
        {
            var (col, r, close) = _chips[i];
            if (i > 0)
            {
                var prev = _chips[i - 1].Bounds;
                using var p = new Pen(t.Border, 1f);
                g.DrawLines(
                    p,
                    [
                        new Point(prev.Left + S(14), prev.Bottom),
                        new Point(prev.Left + S(14), r.Top + r.Height / 2),
                        new Point(r.Left, r.Top + r.Height / 2)]);
            }

            Painter.FillShape(g, ReferenceEquals(_hover.Chip, col) ? t.SurfaceHover : t.Surface, r, S(5f), CornerShape);
            Painter.DrawShape(g, t.Border, S(1f), r, S(5f), CornerShape);
            GText(
                g,
                col.DisplayCaption,
                Font,
                Rectangle.FromLTRB(r.Left + S(10), r.Top, close.Left - S(14), r.Bottom),
                t.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
            Painter.Chevron(
                g,
                t.TextMuted,
                new RectangleF(close.Left - S(16), r.Top, S(12), r.Height),
                S(7f),
                col.SortOrder == GridSortOrder.Descending ? ArrowDirection.Down : ArrowDirection.Up,
                S(1.2f));
            if (ReferenceEquals(_hover.ChipClose, col))
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 30), close, close.Width / 2f, CornerShape);
            }

            Painter.CloseGlyph(g, t.TextMuted, close, S(7f), S(1.2f));
        }

        g.SmoothingMode = SmoothingMode.None;
    }

    private void PaintHeader(Graphics g)
    {
        var t = Theme;
        var back = HeaderBack;
        using (var b = new SolidBrush(back))
        {
            g.FillRectangle(b, 0, _headerRect.Top, Width - S(14), _headerRect.Height);
        }

        var font = _headerFont ?? Font;
        var fore = _headerFore.Or(t.TextMuted);
        using var line = new Pen(LineColor);
        var state = g.Save();
        foreach (var pass in new[] { false, true })
        {
            g.Restore(state);
            state = g.Save();
            g.SetClip(pass ? new Rectangle(_indicatorW, _headerRect.Top, _fixedW, _headerRect.Height)
                           : Rectangle.FromLTRB(_indicatorW + _fixedW, _headerRect.Top, Width - S(14), _headerRect.Bottom));
            PaintBands(g, pass, line);
            foreach (var c in _visibleColumns.Where(c => c.Fixed == pass))
            {
                var r = HeaderCellRect(c);
                bool hot = ReferenceEquals(_hover.Header, c.Column) && _drag == null;
                bool pressed = ReferenceEquals(_pressedHeader, c.Column) && hot;
                if (hot || pressed)
                {
                    using (var hb = new SolidBrush(pressed ? t.SurfacePressed : t.SurfaceHover))
                    {
                        g.FillRectangle(hb, r);
                    }
                }

                if (DesignMode && IsColumnSelectedInDesigner(c.Column))
                {
                    using (var sb = new SolidBrush(ColorUtil.WithAlpha(t.Accent, 50)))
                    {
                        g.FillRectangle(sb, r);
                    }
                }

                // funnel only takes space while hovered or active, so narrow captions aren't truncated
                int fbw = HasFilterButton(c.Column) && (hot || c.Column.IsFiltered) ? S(20) : 0;
                var tr = Rectangle.FromLTRB(
                    r.Left + S(_cellPadding),
                    r.Top,
                    r.Right - S(_cellPadding) - fbw - (c.Column.SortOrder != GridSortOrder.None ? S(16) : 0),
                    r.Bottom);
                var flags = TextFormatFlags.VerticalCenter
                    | TextFormatFlags.SingleLine
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | Align(c.Column.HeaderAlignment);
                GText(g, c.Column.DisplayCaption, font, tr, c.Column.SortOrder != GridSortOrder.None ? t.Text : fore, flags);
                if (fbw > 0 && (hot || c.Column.IsFiltered))
                {
                    PaintFunnel(g, FilterButtonRect(r), c.Column.IsFiltered, _hover.Area == HitArea.HeaderFilterButton && hot);
                }

                if (c.Column.SortOrder != GridSortOrder.None)
                {
                    var gr = new RectangleF(r.Right - S(_cellPadding) - fbw - S(12), r.Top, S(12), r.Height);
                    Painter.Chevron(
                        g,
                        t.Accent,
                        gr,
                        S(8f),
                        c.Column.SortOrder == GridSortOrder.Ascending ? ArrowDirection.Up : ArrowDirection.Down,
                        S(1.4f));
                    int sorted = _columns.Count(x => x.SortOrder != GridSortOrder.None && x.GroupIndex < 0);
                    if (sorted > 1 && c.Column.GroupIndex < 0)
                    {
                        GText(
                            g,
                            (c.Column.SortIndex + 1).ToString(),
                            new Font(font.FontFamily, font.Size * 0.7f),
                            new Point((int)gr.Right - S(2), r.Top + S(4)),
                            t.TextMuted,
                            TextFormatFlags.NoPadding);
                    }
                }

                if (!string.IsNullOrEmpty(c.Column.FilterText))
                {
                    using (var fb = new SolidBrush(t.Accent))
                    {
                        g.FillRectangle(fb, r.Left + S(2), r.Bottom - S(3), r.Width - S(4), S(2));
                    }
                }

                g.DrawLine(line, r.Right - 1, r.Top + S(8), r.Right - 1, r.Bottom - S(8));
            }
        }

        g.Restore(state);
        if (_fixedW > 0)
        {
            using (var p = new Pen(t.Border, 1f))
            {
                g.DrawLine(p, _indicatorW + _fixedW, _headerRect.Top, _indicatorW + _fixedW, _rowsRect.Bottom);
            }
        }

        g.DrawLine(line, 0, _headerRect.Bottom - 1, Width, _headerRect.Bottom - 1);
        if (_indicatorW > 0)
        {
            using (var b = new SolidBrush(back))
            {
                g.FillRectangle(b, 0, _headerRect.Top, _indicatorW, _headerRect.Height - 1);
            }
        }
    }

    // TextRenderer ignores Graphics clipping unless asked; the grid relies on clipping (frozen columns, regions).
    private static void GText(Graphics g, string? text, Font font, Rectangle r, Color c, TextFormatFlags f) =>
        TextRenderer.DrawText(g, text, font, r, c, f | TextFormatFlags.PreserveGraphicsClipping);

    private static void GText(Graphics g, string? text, Font font, Point p, Color c, TextFormatFlags f = TextFormatFlags.Default) =>
        TextRenderer.DrawText(g, text, font, p, c, f | TextFormatFlags.PreserveGraphicsClipping);

    /// <summary>
    /// Summary text that fits: drops the "Sum=" label in narrow columns.
    /// </summary>
    private string FitSummary(Graphics g, XGridColumn c, object? value, int width)
    {
        string full = SummaryText(c, value);
        if (TextRenderer.MeasureText(g, full, Font, Size.Empty, TextFormatFlags.NoPadding).Width <= width)
        {
            return full;
        }

        int eq = full.IndexOf('=');
        return eq >= 0 ? full[(eq + 1)..] : full;
    }

    private static TextFormatFlags Align(HorizontalAlignment a) => a switch
    {
        HorizontalAlignment.Right => TextFormatFlags.Right,
        HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
        _ => TextFormatFlags.Left,
    };

    private void PaintFilterRow(Graphics g)
    {
        var t = Theme;
        using (var b = new SolidBrush(_filterBack.Or(ColorUtil.Blend(RowBack, t.Accent, 0.04f))))
        {
            g.FillRectangle(b, _filterRect);
        }

        using var line = new Pen(LineColor);
        foreach (var c in _visibleColumns)
        {
            var r = new Rectangle(ColLeft(c), _filterRect.Top, c.Width, _filterRect.Height);
            if (c.Fixed == false && r.Right <= _indicatorW + _fixedW)
            {
                continue;
            }

            if (!c.Column.AllowFilter)
            {
                continue;
            }

            var tr = Rectangle.Inflate(r, -S(_cellPadding), 0);
            if (c.Column.FilterText.Length > 0)
            {
                GText(
                    g,
                    c.Column.FilterText,
                    Font,
                    tr,
                    t.Accent,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else if (ReferenceEquals(_hover.FilterColumn, c.Column))
            {
                GText(g, "Filter…", Font, tr, ColorUtil.WithAlpha(t.TextMuted, 160), TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            }

            g.DrawLine(line, r.Right - 1, r.Top, r.Right - 1, r.Bottom);
        }

        g.DrawLine(line, 0, _filterRect.Bottom - 1, Width, _filterRect.Bottom - 1);
    }

    private void PaintNewRow(Graphics g)
    {
        var t = Theme;
        bool hot = _hover.Area == HitArea.NewRow;
        using (var b = new SolidBrush(hot ? ColorUtil.Blend(RowBack, t.Accent, 0.08f) : RowBack))
        {
            g.FillRectangle(b, _newRowRect);
        }

        GText(
            g,
            "+  " + _newRowText,
            Font,
            Rectangle.Inflate(_newRowRect, -S(_cellPadding) - _indicatorW, 0),
            hot ? t.Accent : t.TextMuted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        using var p = new Pen(LineColor);
        g.DrawLine(p, 0, _newRowRect.Bottom - 1, Width, _newRowRect.Bottom - 1);
    }

    private void PaintRows(Graphics g)
    {
        var t = Theme;
        int rh = RowH;
        int last = Math.Min(_view.Count - 1, _topRow + VisibleCapacity);
        var state = g.Save();
        g.SetClip(_rowsRect);
        using var linePen = new Pen(LineColor);
        bool focused = Focused || ContainsFocus;
        for (int vi = _topRow; vi <= last; vi++)
        {
            var row = _view[vi];
            int y = _rowsRect.Top + (vi - _topRow) * rh;
            var rr = new Rectangle(0, y, _rowsRect.Width, rh);
            if (row.IsGroup)
            {
                PaintGroupRow(g, row.Group!, rr, vi == _focusView);
                continue;
            }

            if (row.IsDetail)
            {
                PaintDetailSlot(g, rr, row);
                continue;
            }

            bool selected = _selectionMode == GridSelectionMode.FullRow ? _selected.Contains(row.DataIndex) : false;
            bool hot = _hotTrack && vi == _hover.ViewRow && _hover.Area == HitArea.Cell;
            var back = selected ? _selBack.Or(focused
                ? ColorUtil.WithAlpha(t.Selection, t.IsDark ? 110 : 70)
                : ColorUtil.WithAlpha(t.TextMuted, 50))
                     : hot ? _hotBack.Or(ColorUtil.Blend(RowBack, t.Text, 0.06f))
                     : _alternating && vi % 2 == 1 ? AltBack : RowBack;
            if (selected)
            {
                using var bb = new SolidBrush(RowBack);
                g.FillRectangle(bb, rr);
            }

            using (var b = new SolidBrush(back))
            {
                g.FillRectangle(b, rr);
            }

            var fore = selected ? _selFore.Or(RowFore) : RowFore;

            PaintCells(g, row.DataIndex, vi, y, back, fore, fixedPass: false);
            PaintCells(g, row.DataIndex, vi, y, back, fore, fixedPass: true);

            if (_lines is GridLineStyle.Horizontal or GridLineStyle.Both)
            {
                g.DrawLine(linePen, 0, y + rh - 1, _rowsRect.Width, y + rh - 1);
                // merged cells: no line between equal values
                foreach (var c in _visibleColumns)
                {
                    if (c.Column.MergeCells && SameValue(vi, vi + 1, c.Column))
                    {
                        using (var eb = new SolidBrush(back))
                        {
                            g.FillRectangle(eb, ColLeft(c), y + rh - 1, c.Width - (_lines == GridLineStyle.Both ? 1 : 0), 1);
                        }
                    }
                }
            }

            if (_indicatorW > 0)
            {
                using (var ib = new SolidBrush(HeaderBack))
                {
                    g.FillRectangle(ib, 0, y, _indicatorW, rh);
                }

                if (HasDetails && !(_editor != null && _editRow == row.DataIndex))
                {
                    PaintDetailExpander(g, y, row.DataIndex);
                }
                else if (vi == _focusView)
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    if (_editor != null && _editRow == row.DataIndex)
                    {
                        GText(
                            g,
                            "✎",
                            Font,
                            new Rectangle(0, y, _indicatorW, rh),
                            t.Accent,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }
                    else
                    {
                        Painter.Chevron(g, t.Accent, new RectangleF(0, y, _indicatorW, rh), S(8f), ArrowDirection.Right, S(1.6f));
                    }

                    g.SmoothingMode = SmoothingMode.None;
                }
            }

            if (selected && _selectionMode == GridSelectionMode.FullRow && vi == _focusView && focused)
            {
                using (var ab = new SolidBrush(t.Accent))
                {
                    g.FillRectangle(ab, _indicatorW, y + S(4), S(3), rh - S(8));
                }
            }
        }

        g.Restore(state);
    }

    private void PaintCells(Graphics g, int dataIndex, int vi, int y, Color back, Color fore, bool fixedPass)
    {
        var t = Theme;
        var state = g.Save();
        var clip = fixedPass
            ? new Rectangle(_indicatorW, y, _fixedW, RowH)
            : Rectangle.FromLTRB(_indicatorW + _fixedW, y, _rowsRect.Right, y + RowH);
        g.SetClip(Rectangle.Intersect(clip, _rowsRect));
        using var linePen = new Pen(LineColor);
        foreach (var c in _visibleColumns)
        {
            if (c.Fixed != fixedPass)
            {
                continue;
            }

            int x = ColLeft(c);
            if (x > _rowsRect.Right || x + c.Width < _indicatorW)
            {
                continue;
            }

            var r = new Rectangle(x, y, c.Width, RowH);
            if (fixedPass)
            {
                using (var fb = new SolidBrush(back.A < 255 ? ColorUtil.Blend(RowBack, back, back.A / 255f) : back))
                {
                    g.FillRectangle(fb, r);
                }
            }

            PaintCell(g, dataIndex, vi, c, r, back, fore);
            if (_lines is GridLineStyle.Vertical or GridLineStyle.Both)
            {
                g.DrawLine(linePen, r.Right - 1, r.Top, r.Right - 1, r.Bottom);
            }
        }

        g.Restore(state);
    }

    private void PaintCell(Graphics g, int dataIndex, int vi, ColLayout layout, Rectangle r, Color back, Color fore)
    {
        var t = Theme;
        var col = layout.Column;
        if (_editor != null && _editRow == dataIndex && _editCol == col)
        {
            return;
        }

        object? value = GetCellValue(dataIndex, col);
        string text = col.FormatValue(value);
        var font = col.Font ?? Font;
        Color cellBack = col.BackColor;
        Color cellFore = col.ForeColor.Or(fore);
        var rs = _rules is { Count: > 0 } ? EvaluateRules(dataIndex, col) : GridCellStyle.None;
        if (!rs.Back.IsEmpty)
        {
            cellBack = rs.Back;
        }

        if (!rs.Fore.IsEmpty)
        {
            cellFore = rs.Fore;
        }

        if (rs.Font != FontStyle.Regular)
        {
            font = StyledFont(font, rs.Font);
        }

        if (rs.HideText)
        {
            text = "";
        }

        if (CellFormatting != null)
        {
            var e = new GridCellFormattingEventArgs(dataIndex, GetRow(dataIndex), col, value, text)
            {
                BackColor = cellBack,
                ForeColor = cellFore,
                Font = font
            };
            CellFormatting(this, e);
            text = e.Text;
            cellBack = e.BackColor;
            cellFore = e.ForeColor;
            font = e.Font ?? font;
        }

        if (!cellBack.IsEmpty)
        {
            using (var b = new SolidBrush(cellBack))
            {
                g.FillRectangle(b, r);
            }
        }

        if (_selectionMode == GridSelectionMode.Cell
            && vi == _focusView
            && _focusCol >= 0
            && _focusCol < _visibleColumns.Count
            && _visibleColumns[_focusCol].Column == col)
        {
            using (var sb = new SolidBrush(_selBack.Or(ColorUtil.WithAlpha(t.Selection, 90))))
            {
                g.FillRectangle(sb, r);
            }
        }

        var inner = Rectangle.Inflate(r, -S(_cellPadding), 0);
        var align = col.Alignment;
        if (col.MergeCells && vi > _topRow && SameValue(vi - 1, vi, col))
        {
            return; // shown once, at the top of the merged run
        }

        if (rs.Icon >= 0)
        {
            DrawIcon(g, new RectangleF(inner.Left, r.Top + (r.Height - S(16)) / 2f, S(16), S(16)), rs, t);
            inner = Rectangle.FromLTRB(inner.Left + S(22), inner.Top, inner.Right, inner.Bottom);
        }

        if (!double.IsNaN(rs.Bar))
        {
            DrawDataBar(g, inner, r, rs, S(6f)); // after the icon, in the space left
        }

        switch (col.EffectiveKind)
        {
            case GridColumnKind.CheckBox:
                {
                    bool? on = value switch
                    {
                        bool b => b,
                        null or DBNull => null,
                        _ => Convert.ToBoolean(value)
                    };
                    int s = S(16);
                    var cr = Painter.Align(
                        new Size(s, s),
                        inner,
                        align == HorizontalAlignment.Center
                            ? ContentAlignment.MiddleCenter
                            : align == HorizontalAlignment.Right ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    if (on == true)
                    {
                        Painter.FillShape(g, t.Accent, cr, S(3f), CornerShape);
                        using var pen = new Pen(t.AccentText, S(1.8f))
                        {
                            StartCap = LineCap.Round,
                            EndCap = LineCap.Round,
                            LineJoin = LineJoin.Round
                        };
                        g.DrawLines(
                            pen,
                            [
                                new PointF(cr.X + s * .25f, cr.Y + s * .52f),
                                new PointF(cr.X + s * .43f, cr.Y + s * .70f),
                                new PointF(cr.X + s * .76f, cr.Y + s * .32f)]);
                    }
                    else
                    {
                        Painter.DrawShape(g, t.TextMuted, S(1.2f), cr, S(3f), CornerShape);
                        if (on == null)
                        {
                            Painter.FillShape(g, t.TextMuted, Rectangle.Inflate(cr, -S(5), -S(5)), S(1f), CornerShape);
                        }
                    }

                    g.SmoothingMode = SmoothingMode.None;
                    return;
                }

            case GridColumnKind.Progress:
                {
                    double v = value is IConvertible ? Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture) : 0;
                    float f = (float)Math.Clamp(v / col.ProgressMaximum, 0, 1);
                    var pr = new RectangleF(inner.Left, r.Top + r.Height / 2f - S(4f), inner.Width - S(44), S(8f));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Painter.FillShape(g, t.Track, pr, pr.Height / 2, CornerShape);
                    if (f > 0)
                    {
                        Painter.FillShape(
                            g,
                            t.Accent,
                            t.AccentGradientEnd,
                            0,
                            new RectangleF(pr.X, pr.Y, Math.Max(pr.Height, pr.Width * f), pr.Height),
                            pr.Height / 2,
                            CornerShape);
                    }

                    g.SmoothingMode = SmoothingMode.None;
                    GText(
                        g,
                        $"{f * 100:0}%",
                        font,
                        Rectangle.FromLTRB((int)pr.Right + S(4), r.Top, inner.Right, r.Bottom),
                        cellFore,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
                    return;
                }

            case GridColumnKind.Image:
                {
                    if (value is Image img)
                    {
                        int s = Math.Min(r.Height - S(6), S(img.Height));
                        int w = img.Height == 0 ? s : s * img.Width / img.Height;
                        var ir = Painter.Align(new Size(w, s), inner, ContentAlignment.MiddleCenter);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(img, ir);
                    }

                    return;
                }

            case GridColumnKind.Color:
                {
                    if (value is Color c)
                    {
                        var sw = new Rectangle(inner.Left, r.Top + (r.Height - S(16)) / 2, S(24), S(16));
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        Painter.FillShape(g, c, sw, S(3f), CornerShape);
                        Painter.DrawShape(g, t.Border, S(1f), sw, S(3f), CornerShape);
                        g.SmoothingMode = SmoothingMode.None;
                        inner = Rectangle.FromLTRB(sw.Right + S(8), inner.Top, inner.Right, inner.Bottom);
                    }

                    break;
                }

            case GridColumnKind.Button:
                {
                    var br = Rectangle.Inflate(r, -S(6), -S(4));
                    bool pressed = _pressedButton == (dataIndex, col);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Painter.FillShape(g, pressed ? t.SurfacePressed : t.Surface, br, S(4f), CornerShape);
                    Painter.DrawShape(g, t.Border, S(1f), br, S(4f), CornerShape);
                    g.SmoothingMode = SmoothingMode.None;
                    GText(
                        g,
                        text.Length > 0 ? text : col.ButtonText,
                        font,
                        br,
                        t.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    return;
                }
        }

        var flags = TextFormatFlags.VerticalCenter
            | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis
            | TextFormatFlags.NoPrefix
            | TextFormatFlags.NoPadding
            | Align(align);
        if (_search.Length > 0 && text.Length > 0)
        {
            int idx = text.IndexOf(_search, StringComparison.CurrentCultureIgnoreCase);
            if (idx >= 0)
            {
                int full = TextRenderer.MeasureText(
                    g,
                    text,
                    font,
                    Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                int start = align switch
                {
                    HorizontalAlignment.Right => inner.Right - full,
                    HorizontalAlignment.Center => inner.Left + (inner.Width - full) / 2,
                    _ => inner.Left
                };
                int pre = idx == 0
                    ? 0
                    : TextRenderer.MeasureText(
                        g,
                        text[..idx],
                        font,
                        Size.Empty,
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                int len = TextRenderer.MeasureText(
                    g,
                    text.Substring(idx, _search.Length),
                    font,
                    Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                using var hb = new SolidBrush(_searchHighlight.Or(ColorUtil.WithAlpha(t.Warning, 110)));
                g.FillRectangle(hb, Math.Max(inner.Left, start + pre), r.Top + S(5), len, r.Height - S(10));
            }
        }

        GText(g, text, font, inner, cellFore, flags);
    }

    private bool _showFilterButtons = true;

    [Category("Options"), DefaultValue(true), Description("Excel-style filter drop-down button in column headers.")]
    public bool ShowHeaderFilterButtons
    {
        get => _showFilterButtons;
        set
        {
            _showFilterButtons = value;
            Invalidate();
        }
    }

    private bool HasFilterButton(XGridColumn c) => _showFilterButtons
        && c.AllowFilter
        && !_virtual
        && c.EffectiveKind is not (GridColumnKind.Button or GridColumnKind.Image);

    private Rectangle FilterButtonRect(Rectangle header) =>
        new(header.Right - S(_cellPadding) - S(18) + S(4), header.Top + (header.Height - S(20)) / 2, S(18), S(20));

    private void PaintFunnel(Graphics g, Rectangle r, bool active, bool hot)
    {
        var t = Theme;
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (hot)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 30), r, S(3f), CornerShape);
        }

        float cx = r.Left + r.Width / 2f;
        float top = r.Top + S(5f);
        float w = S(10f);
        float mid = r.Top + S(10f);
        float bottom = r.Top + S(15f);
        using var path = new GraphicsPath();
        path.AddPolygon([
            new PointF(cx - w / 2, top),
            new PointF(cx + w / 2, top),
            new PointF(cx + S(1.5f), mid),
            new PointF(cx + S(1.5f), bottom),
            new PointF(cx - S(1.5f), bottom - S(1.5f)),
            new PointF(cx - S(1.5f), mid)]);
        if (active)
        {
            using (var b = new SolidBrush(t.Accent))
            {
                g.FillPath(b, path);
            }
        }
        else
        {
            using (var p = new Pen(t.TextMuted, S(1.1f)))
            {
                g.DrawPath(p, path);
            }
        }

        g.SmoothingMode = old;
    }

    private bool SameValue(int a, int b, XGridColumn c)
    {
        if (a < 0 || b < 0 || a >= _view.Count || b >= _view.Count || !_view[a].IsData || !_view[b].IsData)
        {
            return false;
        }

        return c.FormatValue(GetCellValue(_view[a].DataIndex, c)) == c.FormatValue(GetCellValue(_view[b].DataIndex, c));
    }

    private void PaintGroupRow(Graphics g, GroupNode group, Rectangle rr, bool focused)
    {
        var t = Theme;
        using (var b = new SolidBrush(_groupBack.Or(ColorUtil.Blend(RowBack, t.Text, 0.05f))))
        {
            g.FillRectangle(b, rr);
        }

        if (focused && (Focused || ContainsFocus))
        {
            using (var ab = new SolidBrush(t.Accent))
            {
                g.FillRectangle(ab, _indicatorW, rr.Top + S(4), S(3), rr.Height - S(8));
            }
        }

        int indent = _indicatorW + S(10) + group.Level * S(20);
        var er = new RectangleF(indent, rr.Top, S(14), rr.Height);
        bool expanded = IsExpanded(group);
        Painter.Chevron(g, t.TextMuted, er, S(8f), expanded ? ArrowDirection.Down : ArrowDirection.Right, S(1.5f));
        var font = _groupFont ?? new Font(Font, FontStyle.Bold);
        string caption = $"{group.Column.DisplayCaption}: {group.Column.GroupKeyText(group.Key)}";
        string count = $"  ({group.Rows.Count:N0} {(group.Rows.Count == 1 ? "item" : "items")})";
        var tr = Rectangle.FromLTRB(indent + S(20), rr.Top, rr.Right - S(8), rr.Bottom);
        var fore = _groupFore.Or(t.Text);
        int w = TextRenderer.MeasureText(g, caption, font, Size.Empty, TextFormatFlags.NoPadding).Width;
        GText(
            g,
            caption,
            font,
            tr,
            fore,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        GText(
            g,
            count,
            Font,
            Rectangle.FromLTRB(tr.Left + w, tr.Top, tr.Right, tr.Bottom),
            t.TextMuted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
        int textEnd = tr.Left + w + TextRenderer.MeasureText(g, count, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(12);
        if (group.Summaries != null)
        {
            foreach (var c in _visibleColumns)
            {
                if (!group.Summaries.TryGetValue(c.Column, out var v) || c.Column.Summary == GridSummaryType.Count)
                {
                    continue;
                }

                var cr = Rectangle.Inflate(new Rectangle(ColLeft(c), rr.Top, c.Width, rr.Height), -S(_cellPadding), 0);
                if (cr.Left < textEnd)
                {
                    continue;
                }

                GText(
                    g,
                    FitSummary(g, c.Column, v, cr.Width),
                    Font,
                    cr,
                    t.TextMuted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }

        if (_groupFont == null)
        {
            font.Dispose();
        }

        using var p = new Pen(LineColor);
        g.DrawLine(p, 0, rr.Bottom - 1, rr.Right, rr.Bottom - 1);
    }

    private void PaintFooter(Graphics g)
    {
        var t = Theme;
        using (var b = new SolidBrush(_footerBack.Or(HeaderBack)))
        {
            g.FillRectangle(b, _footerRect);
        }

        using (var p = new Pen(LineColor))
        {
            g.DrawLine(p, 0, _footerRect.Top, Width, _footerRect.Top);
        }

        var fore = _footerFore.Or(t.Text);
        var state = g.Save();
        g.SetClip(Rectangle.FromLTRB(_indicatorW, _footerRect.Top, _footerRect.Right, _footerRect.Bottom));
        foreach (var c in _visibleColumns)
        {
            if (c.Column.Summary == GridSummaryType.None)
            {
                continue;
            }

            var r = Rectangle.Inflate(new Rectangle(ColLeft(c), _footerRect.Top, c.Width, _footerRect.Height), -S(_cellPadding), 0);
            GText(g, FitSummary(g, c.Column, _footer.GetValueOrDefault(c.Column), r.Width), Font, r, fore,
                TextFormatFlags.VerticalCenter
                    | Align(c.Column.Alignment == HorizontalAlignment.Center ? HorizontalAlignment.Right : c.Column.Alignment)
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPadding);
        }

        g.Restore(state);
    }

    private void PaintDragFeedback(Graphics g)
    {
        if (_drag is not { Active: true } d)
        {
            return;
        }

        var t = Theme;
        var font = _headerFont ?? Font;
        int w = Math.Min(S(220), S(d.Column.Width));
        var ghost = new Rectangle(d.Current.X - w / 2, d.Current.Y - _headerRect.Height / 2, w, _headerRect.Height);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Painter.FillShape(g, ColorUtil.WithAlpha(t.Surface, 230), ghost, S(4f), CornerShape);
        Painter.DrawShape(g, t.Accent, S(1.5f), ghost, S(4f), CornerShape);
        GText(
            g,
            d.Column.DisplayCaption,
            font,
            Rectangle.Inflate(ghost, -S(8), 0),
            t.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        if (d.DropIndex >= 0)
        {
            int x = d.DropIndex < _visibleColumns.Count
                ? ColLeft(_visibleColumns[d.DropIndex])
                : _visibleColumns.Count > 0 ? ColLeft(_visibleColumns[^1]) + _visibleColumns[^1].Width : _indicatorW;
            using var b = new SolidBrush(t.Accent);
            g.FillRectangle(b, x - S(1), _headerRect.Top + S(4), S(3), _headerRect.Height - S(8));
        }

        if (d.OverGroupPanel)
        {
            Painter.DrawShape(g, t.Accent, S(2f), Rectangle.Inflate(_groupRect, -S(3), -S(3)), S(6f), CornerShape);
        }

        g.SmoothingMode = SmoothingMode.None;
    }

    #endregion
}
