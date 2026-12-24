using System.ComponentModel;
using System.Data;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using XUI.Controls;
using XUI.Theming;

namespace XUI.Charts;

/// <summary>
/// Shared plumbing for the specialised charts (heatmap, funnel, small multiples): title and subtitle, the
/// chart/table toggle (every chart has a table twin), tooltips, and bitmap / SVG export from the same paint code.
/// </summary>
[ToolboxItem(false)]
public abstract class XChartBase : XControl
{
    private string _title = "";
    private string _subtitle = "";
    private string _emptyText = "No data";
    private bool _showTable;
    private bool _showTableButton = true;
    private Grid.XGrid? _table;
    private Rectangle _tableButton;
    private bool _hotTableButton;

    protected XChartBase()
    {
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(520, 320);

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string Title
    {
        get => _title;
        set
        {
            _title = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string Subtitle
    {
        get => _subtitle;
        set
        {
            _subtitle = value ?? "";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("No data"), Localizable(true)]
    public string EmptyText
    {
        get => _emptyText;
        set
        {
            _emptyText = value ?? "";
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("A small button that switches between the chart and a table of the same numbers.")]
    public bool ShowTableButton
    {
        get => _showTableButton;
        set
        {
            _showTableButton = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Shows the numbers as a table instead of the chart.
    /// </summary>
    [Category("Behavior"), DefaultValue(false)]
    public bool ShowDataTable
    {
        get => _showTable;
        set
        {
            _showTable = value;
            SyncTable();
            Invalidate();
        }
    }

    /// <summary>
    /// The chart's numbers as a table.
    /// </summary>
    public DataTable BuildTable() => BuildTableCore();

    protected abstract DataTable BuildTableCore();

    /// <summary>
    /// Paints the chart into the area under the title. <paramref name="exporting"/>: no hover or other pointer feedback.
    /// </summary>
    private protected abstract void RenderChart(ChartCanvas g, XTheme t, Rectangle area, bool exporting);

    /// <summary>
    /// Call when the data changes.
    /// </summary>
    protected void DataChanged()
    {
        if (_showTable && _table != null)
        {
            _table.DataSource = BuildTable();
        }

        Invalidate();
    }

    #region Paint

    protected override void PaintControl(PaintEventArgs e) => Render(new ChartCanvas(e.Graphics, DeviceDpi), false);

    private void Render(ChartCanvas g, bool exporting)
    {
        var t = Theme;
        using (var b = new SolidBrush(ChartPalette.Surface(t)))
        {
            g.FillRectangle(b, 0, 0, Width, Height);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        int pad = S(14);
        var area = Rectangle.FromLTRB(pad, pad, Width - pad, Height - pad);
        int top = area.Top;
        int buttonW = _showTableButton && !DesignMode && !exporting ? S(28) : 0;
        if (_title.Length > 0)
        {
            using var tf = new Font(Font.FontFamily, Font.Size * 1.25f, FontStyle.Bold);
            g.DrawText(
                _title,
                tf,
                new Rectangle(area.Left, top, area.Width - buttonW, tf.Height + S(2)),
                t.Text,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            top += tf.Height + S(2);
        }

        if (_subtitle.Length > 0 && Height >= S(200))
        {
            g.DrawText(
                _subtitle,
                Font,
                new Rectangle(area.Left, top, area.Width - buttonW, Font.Height + S(2)),
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            top += Font.Height + S(2);
        }

        _tableButton = buttonW > 0 ? new Rectangle(area.Right - buttonW, area.Top - S(2), buttonW, S(26)) : Rectangle.Empty;
        if (!_tableButton.IsEmpty)
        {
            if (_hotTableButton || _showTable)
            {
                g.FillRound(ColorUtil.WithAlpha(t.Text, _showTable ? 30 : 18), _tableButton, S(4f));
            }

            // a tiny table / chart glyph drawn with lines (SVG-safe)
            var r = Rectangle.Inflate(_tableButton, -S(8), -S(7));
            using var p = new Pen(t.TextMuted, Math.Max(1f, S(1.2f)));
            if (_showTable)
            {
                g.DrawLine(p, r.Left, r.Bottom, r.Left + r.Width / 3f, r.Top + r.Height / 2f);
                g.DrawLine(p, r.Left + r.Width / 3f, r.Top + r.Height / 2f, r.Left + r.Width * 2 / 3f, r.Bottom - r.Height / 4f);
                g.DrawLine(p, r.Left + r.Width * 2 / 3f, r.Bottom - r.Height / 4f, r.Right, r.Top);
            }
            else
            {
                g.DrawRectangle(p, r);
                g.DrawLine(p, r.Left, r.Top + r.Height / 2f, r.Right, r.Top + r.Height / 2f);
                g.DrawLine(p, r.Left + r.Width / 2f, r.Top, r.Left + r.Width / 2f, r.Bottom);
            }
        }

        if (top > area.Top)
        {
            top += S(10);
        }

        var rest = Rectangle.FromLTRB(area.Left, top, area.Right, area.Bottom);
        if (_table != null)
        {
            _table.Bounds = rest;
        }

        if (_showTable && !exporting)
        {
            return;
        }

        RenderChart(g, t, rest, exporting);
    }

    /// <summary>
    /// The chart as an SVG document (vector, current size).
    /// </summary>
    public string ToSvg()
    {
        var canvas = ChartCanvas.Svg(Math.Max(1, Width), Math.Max(1, Height), DeviceDpi);
        Render(canvas, true);
        return canvas.ToSvg();
    }

    public void SaveSvg(string path) => File.WriteAllText(path, ToSvg(), new System.Text.UTF8Encoding(false));

    public Bitmap ToBitmap()
    {
        var bmp = new Bitmap(Math.Max(1, Width), Math.Max(1, Height), PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        Render(new ChartCanvas(g, DeviceDpi), true);
        return bmp;
    }

    /// <summary>
    /// Saves PNG, JPEG, BMP or GIF by extension, or SVG for ".svg".
    /// </summary>
    public void SaveImage(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".svg")
        {
            SaveSvg(path);
            return;
        }

        using var bmp = ToBitmap();
        bmp.Save(path, ext switch
        {
            ".jpg" or ".jpeg" => ImageFormat.Jpeg,
            ".bmp" => ImageFormat.Bmp,
            ".gif" => ImageFormat.Gif,
            _ => ImageFormat.Png
        });
    }

    public void CopyImage()
    {
        using var bmp = ToBitmap();
        Clipboard.SetImage(bmp);
    }

    /// <summary>
    /// Tooltip: a muted title, then rows of a color key, the value (bold) and a label.
    /// </summary>
    private protected void PaintTooltip(
        ChartCanvas g,
        XTheme t,
        Point anchor,
        string title,
        List<(Color Color, string Value, string Name)> rows)
    {
        using var bold = new Font(Font, FontStyle.Bold);
        int padX = S(10);
        int rowH = Font.Height + S(4);
        int valueW = rows.Count == 0 ? 0 : rows.Max(r => g.MeasureText(r.Value, bold, Size.Empty, TextFormatFlags.NoPadding).Width);
        int nameW = rows.Count == 0 ? 0 : rows.Max(r => g.MeasureText(r.Name, Font, Size.Empty, TextFormatFlags.NoPadding).Width);
        int titleW = g.MeasureText(title, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        int w = Math.Max(titleW, S(18) + valueW + S(10) + nameW) + padX * 2;
        int h = S(8) + Font.Height + S(4) + rows.Count * rowH + S(6);
        int x = anchor.X + S(16);
        int y = anchor.Y - h - S(8);
        if (x + w > Width - S(4))
        {
            x = anchor.X - w - S(16);
        }

        if (y < S(4))
        {
            y = anchor.Y + S(20);
        }

        if (y + h > Height - S(4))
        {
            y = Height - h - S(4);
        }

        x = Math.Max(S(4), x);
        var r = new Rectangle(x, y, w, h);
        g.FillRound(Color.FromArgb(t.IsDark ? 90 : 30, 0, 0, 0), new RectangleF(r.X + 1, r.Y + 3, r.Width, r.Height), S(6f));
        g.FillRound(t.MenuBack, r, S(6f));
        g.DrawRound(t.MenuBorder, 1f, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), S(6f));
        g.DrawText(title, Font, new Point(r.Left + padX, r.Top + S(7)), t.TextMuted, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        int ry = r.Top + S(8) + Font.Height + S(4);
        foreach (var (color, value, name) in rows)
        {
            float cy = ry + rowH / 2f;
            g.FillRound(color, new RectangleF(r.Left + padX, cy - S(5), S(10), S(10)), S(2f));
            g.DrawText(value, bold, new Point(r.Left + padX + S(18), ry + S(2)), t.Text, TextFormatFlags.NoPadding);
            g.DrawText(
                name,
                Font,
                new Point(r.Left + padX + S(18) + valueW + S(10), ry + S(2)),
                t.TextMuted,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            ry += rowH;
        }
    }

    #endregion

    #region Table & input

    private void SyncTable()
    {
        if (!_showTable)
        {
            if (_table != null)
            {
                _table.Visible = false;
            }

            return;
        }

        if (_table == null)
        {
            _table = new Grid.XGrid
            {
                ReadOnly = true,
                ShowHeaderFilterButtons = false,
                ColumnAutoWidth = true,
                ShowDetails = false
            };
            Controls.Add(_table);
        }

        _table.DataSource = BuildTable();
        _table.Visible = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool hot = _tableButton.Contains(e.Location);
        if (hot != _hotTableButton)
        {
            _hotTableButton = hot;
            Invalidate(_tableButton);
        }

        Cursor = hot ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hotTableButton = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button == MouseButtons.Left && _tableButton.Contains(e.Location))
        {
            ShowDataTable = !_showTable;
        }
    }

    /// <summary>
    /// True when the pointer is over the table toggle (derived controls skip their own hover then).
    /// </summary>
    private protected bool OverTableButton(Point p) => _tableButton.Contains(p);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        Invalidate();
    }

    #endregion
}
