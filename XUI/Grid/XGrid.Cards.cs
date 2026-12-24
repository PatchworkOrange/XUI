using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Grid;

public partial class XGrid
{
    private GridViewStyle _viewStyle = GridViewStyle.Table;
    private int _cardWidth = 260;
    private int _cardScroll;
    private Size _tileSize = new(280, 96);
    private string _cardCaptionField = "";
    private string _tileImageField = "";
    private readonly List<(int View, Rectangle Bounds)> _cardItems = [];
    private int _cardContentH;
    private (int Stamp, int Width, GridViewStyle Style, int Fields, int CardW, Size Tile) _cardKey = (-1, 0, GridViewStyle.Table, 0, 0, Size.Empty);
    private readonly Dictionary<(Font, FontStyle), Font> _styledFonts = [];

    #region Properties

    [Category("Appearance"), DefaultValue(GridViewStyle.Table), Description("Table, Cards (caption + field lines) or Tiles.")]
    public GridViewStyle ViewStyle
    {
        get => _viewStyle;
        set
        {
            if (_viewStyle == value)
            {
                return;
            }

            CommitEdit();
            _viewStyle = value;
            _cardScroll = 0;
            _cardKey.Stamp = -1;
            OnLayoutChanged();
            if (_focusView >= 0)
            {
                EnsureVisible(_focusView, -1);
            }

            ViewStyleChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? ViewStyleChanged;

    [Category("Appearance"), DefaultValue(260), Description("Card width in DIPs (Cards view).")]
    public int CardWidth
    {
        get => _cardWidth;
        set
        {
            _cardWidth = Math.Clamp(value, 120, 800);
            _cardKey.Stamp = -1;
            Invalidate();
            UpdateScrollBars();
        }
    }

    [Category("Appearance"), Description("Tile size in DIPs (Tiles view).")]
    public Size TileSize
    {
        get => _tileSize;
        set
        {
            _tileSize = new Size(Math.Clamp(value.Width, 120, 800), Math.Clamp(value.Height, 48, 600));
            _cardKey.Stamp = -1;
            Invalidate();
            UpdateScrollBars();
        }
    }

    private bool ShouldSerializeTileSize() => _tileSize != new Size(280, 96);
    private void ResetTileSize() => TileSize = new Size(280, 96);

    [Category("Appearance"), DefaultValue(""), Description("Column shown as the card / tile title. Empty = the first visible column.")]
    public string CardCaptionField
    {
        get => _cardCaptionField;
        set
        {
            _cardCaptionField = value ?? "";
            _cardKey.Stamp = -1;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Description("Image column for tiles. Empty = the first image column, if any.")]
    public string TileImageField
    {
        get => _tileImageField;
        set
        {
            _tileImageField = value ?? "";
            _cardKey.Stamp = -1;
            Invalidate();
        }
    }

    private bool CardMode => _viewStyle != GridViewStyle.Table;

    #endregion

    #region Bands

    internal void OnBandsChanged()
    {
        if (_updateDepth > 0)
        {
            _pendingRebuild = true;
            return;
        }

        LayoutRegions();
        UpdateScrollBars();
        Invalidate();
    }

    private int BandDepth => CardMode || _visibleColumns.Count == 0 ? 0 : _visibleColumns.Max(c => c.Column.BandPath.Length);
    private int BandRowH => S(26);

    /// <summary>
    /// A column's own header cell: below its bands (columns with fewer bands reach up into the band rows).
    /// </summary>
    private Rectangle HeaderCellRect(ColLayout c)
    {
        int top = _headerRect.Top + c.Column.BandPath.Length * BandRowH;
        return new Rectangle(ColLeft(c), top, c.Width, Math.Max(0, _headerRect.Bottom - top));
    }

    /// <summary>
    /// Band captions over runs of adjacent columns that share a band path prefix.
    /// </summary>
    internal IEnumerable<(string Caption, int Level, int First, int Last)> BandRuns(IReadOnlyList<XGridColumn> cols)
    {
        int depth = cols.Count == 0 ? 0 : cols.Max(c => c.BandPath.Length);
        for (int level = 0; level < depth; level++)
        {
            int i = 0;
            while (i < cols.Count)
            {
                var path = cols[i].BandPath;
                if (path.Length <= level)
                {
                    i++;
                    continue;
                }

                string key = string.Join("/", path.Take(level + 1));
                int j = i;
                while (j + 1 < cols.Count
                    && cols[j + 1].BandPath.Length > level
                    && string.Join("/", cols[j + 1].BandPath.Take(level + 1)) == key)
                {
                    j++;
                }

                yield return (path[level], level, i, j);
                i = j + 1;
            }
        }
    }

    private void PaintBands(Graphics g, bool fixedPass, Pen line)
    {
        if (BandDepth == 0)
        {
            return;
        }

        var t = Theme;
        var lays = _visibleColumns.Where(c => c.Fixed == fixedPass).ToList();
        var font = _headerFont ?? Font;
        using var bold = new Font(font, FontStyle.Bold);
        foreach (var (caption, level, first, last) in BandRuns(lays.Select(l => l.Column).ToList()))
        {
            var r = Rectangle.FromLTRB(
                ColLeft(lays[first]),
                _headerRect.Top + level * BandRowH,
                ColLeft(lays[last]) + lays[last].Width,
                _headerRect.Top + (level + 1) * BandRowH);
            using (var b = new SolidBrush(ColorUtil.Blend(HeaderBack, t.Text, 0.035f * (level + 1))))
            {
                g.FillRectangle(b, r);
            }

            GText(
                g,
                caption,
                bold,
                Rectangle.Inflate(r, -S(_cellPadding), 0),
                t.Text,
                TextFormatFlags.HorizontalCenter
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.SingleLine
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix);
            g.DrawLine(line, r.Left, r.Bottom - 1, r.Right - 1, r.Bottom - 1);
            g.DrawLine(line, r.Right - 1, r.Top + S(4), r.Right - 1, r.Bottom - 1);
        }
    }

    #endregion

    #region Card layout

    private void LayoutCardRegions(int bar)
    {
        int top = Math.Max(_searchRect.Bottom, _groupRect.Bottom);
        _headerRect = new Rectangle(0, top, Width - bar, 0);
        _filterRect = _newRowRect = _footerRect = Rectangle.Empty;
        _rowsRect = Rectangle.FromLTRB(0, top, Width - bar, Height);
        _hbar.Visible = false;
        _vbar.SetBounds(Width - bar, top, bar, Math.Max(0, Height - top));
    }

    private XGridColumn? CaptionColumn => (_cardCaptionField.Length > 0 ? _columns[_cardCaptionField] : null) ?? _visibleColumns
        .Select(l => l.Column)
        .FirstOrDefault(c => c.EffectiveKind is not (GridColumnKind.Image or GridColumnKind.Button));
    private XGridColumn? ImageColumn => (_tileImageField.Length > 0 ? _columns[_tileImageField] : null) ?? _visibleColumns
        .Select(l => l.Column)
        .FirstOrDefault(c => c.EffectiveKind == GridColumnKind.Image);

    private List<XGridColumn> CardFields
    {
        get
        {
            var cap = CaptionColumn;
            var img = ImageColumn;
            return _visibleColumns
                .Select(l => l.Column)
                .Where(c => c != cap && c.EffectiveKind != GridColumnKind.Button && (_viewStyle == GridViewStyle.Cards || c != img))
                .ToList();
        }
    }

    private int FieldH => Font.Height + S(9);
    private int CardGap => S(12);

    private Size CardSize => _viewStyle == GridViewStyle.Tiles
        ? new Size(S(_tileSize.Width), S(_tileSize.Height))
        : new Size(S(_cardWidth), S(44) + CardFields.Count * FieldH + S(8));

    private void EnsureCardLayout()
    {
        var size = CardSize;
        var key = (_viewStamp, _rowsRect.Width, _viewStyle, CardFields.Count, size.Width, size);
        if (key == _cardKey)
        {
            return;
        }

        _cardKey = key;
        _cardItems.Clear();
        int gap = CardGap;
        int w = Math.Max(size.Width + gap * 2, _rowsRect.Width);
        int perRow = Math.Max(1, (w - gap) / (size.Width + gap));
        int y = gap;
        int col = 0;
        for (int vi = 0; vi < _view.Count; vi++)
        {
            var row = _view[vi];
            if (row.IsDetail)
            {
                continue;
            }

            if (row.IsGroup)
            {
                if (col > 0)
                {
                    y += size.Height + gap;
                    col = 0;
                }

                _cardItems.Add((vi, new Rectangle(gap, y, w - gap * 2, RowH)));
                y += RowH + S(8);
                continue;
            }

            _cardItems.Add((vi, new Rectangle(gap + col * (size.Width + gap), y, size.Width, size.Height)));
            if (++col == perRow)
            {
                col = 0;
                y += size.Height + gap;
            }
        }

        if (col > 0)
        {
            y += size.Height + gap;
        }

        _cardContentH = y;
    }

    private void UpdateCardScroll()
    {
        EnsureCardLayout();
        _vbar.Maximum = Math.Max(0, _cardContentH);
        _vbar.LargeChange = Math.Max(1, _rowsRect.Height);
        _vbar.SmallChange = S(48);
        _vbar.Visible = _cardContentH > _rowsRect.Height;
        _cardScroll = Math.Clamp(_cardScroll, 0, Math.Max(0, _cardContentH - _rowsRect.Height));
        _vbar.Value = Math.Clamp(_cardScroll, 0, _vbar.MaxValue);
        _hbar.Visible = false;
    }

    private int CardItemIndexOf(int viewRow) => _cardItems.FindIndex(x => x.View == viewRow);

    private void EnsureCardVisible(int viewRow)
    {
        EnsureCardLayout();
        int i = CardItemIndexOf(viewRow);
        if (i >= 0)
        {
            var b = _cardItems[i].Bounds;
            if (b.Top - CardGap < _cardScroll)
            {
                _cardScroll = Math.Max(0, b.Top - CardGap);
            }
            else if (b.Bottom + CardGap > _cardScroll + _rowsRect.Height)
            {
                _cardScroll = b.Bottom + CardGap - _rowsRect.Height;
            }
        }

        UpdateScrollBars();
    }

    /// <summary>
    /// First item whose bottom is at or below a content y (items are ordered top to bottom).
    /// </summary>
    private int FirstCardAt(int y)
    {
        int lo = 0;
        int hi = _cardItems.Count - 1;
        int ans = _cardItems.Count;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (_cardItems[mid].Bounds.Bottom >= y)
            {
                ans = mid;
                hi = mid - 1;
            }
            else
            {
                lo = mid + 1;
            }
        }

        return ans;
    }

    private Rectangle CardScreen(Rectangle content) => new(
        content.X,
        _rowsRect.Top + content.Y - _cardScroll,
        content.Width,
        content.Height);

    #endregion

    #region Card input

    private GridHitInfo CardHitTest(Point p)
    {
        if (!_rowsRect.Contains(p))
        {
            return new(HitArea.None, -1, -1, null);
        }

        EnsureCardLayout();
        int y = p.Y - _rowsRect.Top + _cardScroll;
        for (int i = FirstCardAt(y); i < _cardItems.Count && _cardItems[i].Bounds.Top <= y; i++)
        {
            var (vi, b) = _cardItems[i];
            if (!b.Contains(p.X, y))
            {
                continue;
            }

            var vr = _view[vi];
            if (vr.IsGroup)
            {
                int indent = b.Left + S(10) + vr.Group!.Level * S(20);
                return new(p.X >= indent - S(4) && p.X <= indent + S(20) ? HitArea.GroupExpander : HitArea.GroupRow, vi, -1, null);
            }

            return new(HitArea.Cell, vi, vr.DataIndex, CaptionColumn); // a card selects as a whole (no in-place editing)
        }

        return new(HitArea.None, -1, -1, null);
    }

    private bool CardKeyDown(KeyEventArgs e)
    {
        EnsureCardLayout();
        int i = CardItemIndexOf(_focusView);
        if (i < 0 || _cardItems.Count == 0)
        {
            return false;
        }

        bool shift = e.Shift;
        int target = -1;
        var cur = _cardItems[i].Bounds;
        switch (e.KeyCode)
        {
            case Keys.Left:
                target = i - 1;
                break;
            case Keys.Right:
                target = i + 1;
                break;
            case Keys.Up or Keys.Down:
                {
                    // the nearest item horizontally in the row above / below
                    int dir = e.KeyCode == Keys.Up ? -1 : 1;
                    int k = i + dir;
                    while (k >= 0 && k < _cardItems.Count && _cardItems[k].Bounds.Top == cur.Top)
                    {
                        k += dir;
                    }

                    if (k < 0 || k >= _cardItems.Count)
                    {
                        return true;
                    }

                    int rowTop = _cardItems[k].Bounds.Top;
                    int best = k;
                    int bestD = int.MaxValue;
                    for (int m = k; m >= 0 && m < _cardItems.Count && _cardItems[m].Bounds.Top == rowTop; m += dir)
                    {
                        int d = Math.Abs(_cardItems[m].Bounds.Left - cur.Left);
                        if (d < bestD)
                        {
                            bestD = d;
                            best = m;
                        }
                    }

                    target = best;
                    break;
                }

            case Keys.PageUp or Keys.PageDown:
                {
                    int ty = cur.Top + (e.KeyCode == Keys.PageUp ? -_rowsRect.Height : _rowsRect.Height);
                    target = Math.Clamp(FirstCardAt(Math.Max(0, ty)), 0, _cardItems.Count - 1);
                    break;
                }

            case Keys.Home when e.Control:
                target = 0;
                break;
            case Keys.End when e.Control:
                target = _cardItems.Count - 1;
                break;
            default:
                return false;
        }

        target = Math.Clamp(target, 0, _cardItems.Count - 1);
        SetFocus(_cardItems[target].View, _focusCol, select: true, extend: shift);
        return true;
    }

    private void ShowCardMenu(Point at)
    {
        var m = new XContextMenuStrip();
        m.Closed += (_, _) => BeginInvoke(m.Dispose);
        foreach (var vs in Enum.GetValues<GridViewStyle>())
        {
            var v = vs;
            m.Items.Add(new ToolStripMenuItem(vs.ToString(), null, (_, _) => ViewStyle = v) { Checked = _viewStyle == vs });
        }

        m.Items.Add(new ToolStripSeparator());
        m.Items.Add(new ToolStripMenuItem(
            "Show Search Panel",
            null,
            (_, _) => ShowSearchPanel = !ShowSearchPanel)
        { Checked = _showSearch });
        m.Items.Add(new ToolStripMenuItem(
            "Show Group Panel",
            null,
            (_, _) => ShowGroupPanel = !ShowGroupPanel)
        { Checked = _showGroupPanel });
        m.Items.Add(new ToolStripMenuItem("Copy", null, (_, _) => CopySelection(true))
        {
            Enabled = _selected.Count > 0,
            ShortcutKeyDisplayString = "Ctrl+C"
        });
        m.Show(this, at);
    }

    #endregion

    #region Card painting

    internal Font StyledFont(Font f, FontStyle add)
    {
        var key = (f, add);
        if (!_styledFonts.TryGetValue(key, out var sf))
        {
            _styledFonts[key] = sf = new Font(f, f.Style | add);
        }

        return sf;
    }

    private void PaintCards(Graphics g)
    {
        EnsureCardLayout();
        var t = Theme;
        var state = g.Save();
        g.SetClip(_rowsRect);
        bool focused = Focused || ContainsFocus;
        for (int i = FirstCardAt(_cardScroll); i < _cardItems.Count; i++)
        {
            var (vi, b) = _cardItems[i];
            if (b.Top > _cardScroll + _rowsRect.Height)
            {
                break;
            }

            var r = CardScreen(b);
            var row = _view[vi];
            if (row.IsGroup)
            {
                PaintGroupRow(g, row.Group!, r, vi == _focusView);
                continue;
            }

            if (_viewStyle == GridViewStyle.Tiles)
            {
                PaintTile(g, t, r, row.DataIndex, vi, focused);
            }
            else
            {
                PaintCard(g, t, r, row.DataIndex, vi, focused);
            }
        }

        g.Restore(state);
    }

    private (Color Back, Color Border, float BorderW) CardChrome(XTheme t, int dataIndex, int vi, bool focused)
    {
        bool selected = _selected.Contains(dataIndex);
        bool current = vi == _focusView;
        bool hot = _hotTrack && vi == _hover.ViewRow;
        var surface = t.IsDark ? ColorUtil.Blend(RowBack, t.Text, 0.04f) : t.Surface;
        var back = selected
            ? ColorUtil.Blend(surface, t.Accent, focused ? 0.14f : 0.07f)
            : hot ? ColorUtil.Blend(surface, t.Text, 0.04f) : surface;
        var border = selected && focused || current && focused ? t.Accent : hot ? ColorUtil.Blend(t.Border, t.Text, 0.3f) : t.Border;
        return (back, border, Painter.BorderPixel);
    }

    private void PaintCard(Graphics g, XTheme t, Rectangle r, int dataIndex, int vi, bool focused)
    {
        var (back, border, bw) = CardChrome(t, dataIndex, vi, focused);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Painter.FillShape(g, back, r, S(6f), CornerShape);
        Painter.DrawShape(g, border, bw, RectangleF.Inflate(r, -bw / 2, -bw / 2), S(6f), CornerShape);
        g.SmoothingMode = SmoothingMode.None;
        int pad = S(14);
        var cap = CaptionColumn;
        using var bold = new Font(Font.FontFamily, Font.Size * 1.08f, FontStyle.Bold);
        if (cap != null)
        {
            var capRect = new Rectangle(r.Left + pad, r.Top + S(10), r.Width - pad * 2, S(24));
            var rs = _rules is { Count: > 0 } ? EvaluateRules(dataIndex, cap) : GridCellStyle.None;
            GText(
                g,
                cap.FormatValue(GetCellValue(dataIndex, cap)),
                bold,
                capRect,
                rs.Fore.Or(RowFore),
                TextFormatFlags.Left
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding);
            using var sep = new Pen(ColorUtil.WithAlpha(t.Text, 26));
            g.DrawLine(sep, r.Left + pad, r.Top + S(40), r.Right - pad, r.Top + S(40));
        }

        int y = r.Top + S(44);
        int labelW = (r.Width - pad * 2) * 2 / 5;
        foreach (var col in CardFields)
        {
            var label = new Rectangle(r.Left + pad, y, labelW - S(6), FieldH);
            var value = Rectangle.FromLTRB(r.Left + pad + labelW, y + S(2), r.Right - pad, y + FieldH - S(2));
            GText(
                g,
                col.DisplayCaption,
                Font,
                label,
                t.TextMuted,
                TextFormatFlags.Left
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding);
            PaintCardValue(g, t, dataIndex, col, value);
            y += FieldH;
        }
    }

    private void PaintTile(Graphics g, XTheme t, Rectangle r, int dataIndex, int vi, bool focused)
    {
        var (back, border, bw) = CardChrome(t, dataIndex, vi, focused);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Painter.FillShape(g, back, r, S(6f), CornerShape);
        Painter.DrawShape(g, border, bw, RectangleF.Inflate(r, -bw / 2, -bw / 2), S(6f), CornerShape);
        g.SmoothingMode = SmoothingMode.None;
        int pad = S(12);
        int x = r.Left + pad;
        var imgCol = ImageColumn;
        if (imgCol != null && GetCellValue(dataIndex, imgCol) is Image img)
        {
            int s = r.Height - pad * 2;
            var ir = new Rectangle(x, r.Top + pad, s, s);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            var fit = Painter.Align(
                img.Width >= img.Height
                    ? new Size(s, Math.Max(1, s * img.Height / Math.Max(1, img.Width)))
                    : new Size(Math.Max(1, s * img.Width / Math.Max(1, img.Height)), s),
                ir,
                ContentAlignment.MiddleCenter);
            g.DrawImage(img, fit);
            x = ir.Right + pad;
        }
        else
        {
            // no image: an accent strip keeps tiles distinguishable at a glance
            using var sb = new SolidBrush(_selected.Contains(dataIndex) ? t.Accent : ColorUtil.WithAlpha(t.Accent, 140));
            g.FillRectangle(sb, r.Left + S(1), r.Top + S(10), S(4), r.Height - S(20));
        }

        var cap = CaptionColumn;
        using var bold = new Font(Font.FontFamily, Font.Size * 1.08f, FontStyle.Bold);
        int y = r.Top + pad - S(2);
        if (cap != null)
        {
            GText(
                g,
                cap.FormatValue(GetCellValue(dataIndex, cap)),
                bold,
                new Rectangle(x, y, r.Right - pad - x, bold.Height + S(4)),
                RowFore,
                TextFormatFlags.Left
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding);
            y += bold.Height + S(6);
        }

        foreach (var col in CardFields)
        {
            if (y + Font.Height > r.Bottom - S(6))
            {
                break;
            }

            var line = new Rectangle(x, y, r.Right - pad - x, Font.Height + S(2));
            string label = col.DisplayCaption + ": ";
            int lw = TextRenderer.MeasureText(g, label, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            GText(
                g,
                label,
                Font,
                line,
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            PaintCardValue(g, t, dataIndex, col, Rectangle.FromLTRB(line.Left + lw, line.Top, line.Right, line.Bottom), left: true);
            y += Font.Height + S(4);
        }
    }

    /// <summary>
    /// A field value in a card: kinds draw like the grid (check, progress, swatch), rules apply.
    /// </summary>
    private void PaintCardValue(Graphics g, XTheme t, int dataIndex, XGridColumn col, Rectangle r, bool left = false)
    {
        object? value = GetCellValue(dataIndex, col);
        var rs = _rules is { Count: > 0 } ? EvaluateRules(dataIndex, col) : GridCellStyle.None;
        var fore = rs.Fore.Or(col.ForeColor.Or(RowFore));
        var font = rs.Font != FontStyle.Regular ? StyledFont(col.Font ?? Font, rs.Font) : col.Font ?? Font;
        if (!rs.Back.IsEmpty)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Painter.FillShape(g, rs.Back, Rectangle.Inflate(r, S(3), 0), S(3f), CornerShape);
            g.SmoothingMode = SmoothingMode.None;
        }

        var inner = r;
        if (rs.Icon >= 0)
        {
            DrawIcon(g, new RectangleF(inner.Left, r.Top + (r.Height - S(14)) / 2f, S(14), S(14)), rs, t);
            inner = Rectangle.FromLTRB(inner.Left + S(18), inner.Top, inner.Right, inner.Bottom);
        }

        if (!double.IsNaN(rs.Bar))
        {
            DrawDataBar(g, inner, r, rs, S(3f));
        }

        var align = left ? TextFormatFlags.Left : TextFormatFlags.Left;
        switch (col.EffectiveKind)
        {
            case GridColumnKind.CheckBox:
                GText(
                    g,
                    value is true ? "✓ Yes" : value is false ? "No" : "",
                    font,
                    inner,
                    value is true ? t.Accent : t.TextMuted,
                    align | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            case GridColumnKind.Progress:
                {
                    double v = value is IConvertible ? Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture) : 0;
                    float f = (float)Math.Clamp(v / col.ProgressMaximum, 0, 1);
                    var pr = new RectangleF(inner.Left, inner.Top + inner.Height / 2f - S(3f), Math.Max(S(20), inner.Width - S(44)), S(6f));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Painter.FillShape(g, t.Track, pr, pr.Height / 2, CornerShape);
                    if (f > 0)
                    {
                        Painter.FillShape(
                            g,
                            t.Accent,
                            new RectangleF(pr.X, pr.Y, Math.Max(pr.Height, pr.Width * f), pr.Height),
                            pr.Height / 2,
                            CornerShape);
                    }

                    g.SmoothingMode = SmoothingMode.None;
                    GText(
                        g,
                        $"{f * 100:0}%",
                        font,
                        Rectangle.FromLTRB((int)pr.Right + S(6), inner.Top, inner.Right, inner.Bottom),
                        fore,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                    return;
                }

            case GridColumnKind.Color when value is Color c:
                {
                    var sw = new Rectangle(inner.Left, inner.Top + (inner.Height - S(14)) / 2, S(20), S(14));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Painter.FillShape(g, c, sw, S(3f), CornerShape);
                    Painter.DrawShape(g, t.Border, S(1f), sw, S(3f), CornerShape);
                    g.SmoothingMode = SmoothingMode.None;
                    inner = Rectangle.FromLTRB(sw.Right + S(6), inner.Top, inner.Right, inner.Bottom);
                    break;
                }

            case GridColumnKind.Image:
                if (value is Image img)
                {
                    int s = inner.Height;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(img, new Rectangle(inner.Left, inner.Top, s * img.Width / Math.Max(1, img.Height), s));
                }

                return;
        }

        if (rs.HideText)
        {
            return;
        }

        GText(
            g,
            col.FormatValue(value),
            font,
            inner,
            fore,
            align
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.NoPadding
                | TextFormatFlags.SingleLine);
    }

    #endregion
}
