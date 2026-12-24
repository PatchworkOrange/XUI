using System.Drawing.Printing;
using XUI.Drawing;
using XUI.Pdf;
using XUI.Theming;

namespace XUI.Scheduling;

public partial class XGantt
{
    #region Rendering

    /// <summary>
    /// Paints the whole project (every visible row, the full date range, and the resource pane when shown) into a
    /// bitmap with the same code as the screen, at <see cref="GanttExportOptions.Scale"/> and optionally in a light theme.
    /// </summary>
    public Bitmap RenderImage(GanttExportOptions? options = null)
    {
        var o = options ?? new GanttExportOptions();
        CommitEdit();
        EnsureLayout();
        if (_all.Count == 0 && Tasks.Count > 0)
        {
            Reschedule();
        }

        // remember the view
        var saved = (_viewStart, _viewInit, _scrollY, _gridScrollX, _gridWidth, _hotRow, _hotTask, _selLink, _showGrid, _drag);
        var sel = _selection.ToList();
        int dpi = (int)Math.Round(96 * Math.Clamp(o.Scale, 0.5f, 4f));
        try
        {
            _renderTheme = o.LightTheme ? ThemeManager.Find("Visual Studio 2026 Light") ?? ThemeManager.Find("Light") : null;
            _renderFont = CalibratedFont(dpi);
            _renderDpi = dpi;
            _selection.Clear();
            _selLink = null;
            _hotRow = -1;
            _hotTask = null;
            _drag = DragKind.None;
            _showGrid = o.IncludeTaskList;
            _gridWidth = s_columns.Where(c => _columns.HasFlag(c.Col)).Sum(c => GetColumnWidth(c.Col));
            _gridScrollX = 0;
            _scrollY = 0;
            var from = (o.From ?? WeekStart((_all.Count > 0 ? ProjectStart : DateTime.Today).AddDays(-2))).Date;
            var to = (o.To ?? (_all.Count > 0 ? ProjectEnd : DateTime.Today.AddDays(30)).AddDays(7)).Date;
            if (to <= from)
            {
                to = from.AddDays(7);
            }

            _viewStart = from;
            _viewInit = true;
            int gridPx = _showGrid ? S(_gridWidth) + S(5) : 0;
            int width = (int)Math.Min(32000, gridPx + (to - from).TotalDays * DayPx);
            int usage = _showUsage && Resources.Count > 0 ? S(30) + Resources.Count * UsageRowH : 0;
            int height = Math.Min(32000, HeaderH + _rows.Count * RowH + usage + S(1));
            _renderSize = new Size(Math.Max(S(200), width), height);
            // 24-bit: GDI text antialiases correctly only on an opaque surface
            var bmp = new Bitmap(_renderSize.Value.Width, _renderSize.Value.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            bmp.SetResolution(dpi, dpi);
            using (var g = Graphics.FromImage(bmp))
            {
                g.HighQuality();
                _dirty = true;
                PaintControl(new PaintEventArgs(g, new Rectangle(Point.Empty, bmp.Size)));
            }

            return bmp;
        }
        finally
        {
            _renderSize = null;
            _renderDpi = null;
            _renderTheme = null;
            _renderFont?.Dispose();
            _renderFont = null;
            _bold?.Dispose();
            _bold = null;
            (_viewStart, _viewInit, _scrollY, _gridScrollX, _gridWidth, _hotRow, _hotTask, _selLink, _showGrid, _drag) = saved;
            _selection.Clear();
            _selection.AddRange(sel);
            Relayout();
        }
    }

    /// <summary>
    /// The control's font sized so text drawn into a bitmap at <paramref name="dpi"/> matches the screen proportions
    /// (TextRenderer sizes text by the screen DC, not the bitmap's resolution, so we measure instead of assuming).
    /// </summary>
    private Font CalibratedFont(int dpi)
    {
        _bold?.Dispose();
        _bold = null;
        using var probe = new Bitmap(4, 4);
        using var bg = Graphics.FromImage(probe);
        float inBitmap = TextRenderer.MeasureText(bg, "Xg", Font, Size.Empty, TextFormatFlags.NoPadding).Height;
        float onScreen = inBitmap;
        if (IsHandleCreated)
        {
            using var cg = CreateGraphics();
            onScreen = TextRenderer.MeasureText(cg, "Xg", Font, Size.Empty, TextFormatFlags.NoPadding).Height;
        }

        float wanted = onScreen * dpi / Math.Max(1f, DeviceDpi);
        return new Font(Font.FontFamily, Math.Max(1f, Font.Size * wanted / Math.Max(1f, inBitmap)), Font.Style, Font.Unit);
    }

    /// <summary>
    /// Saves the rendered project as a PNG (or JPEG / BMP by extension).
    /// </summary>
    public void ExportImage(string path, GanttExportOptions? options = null)
    {
        using var bmp = RenderImage(options);
        var ext = Path.GetExtension(path).ToLowerInvariant();
        var fmt = ext is ".jpg" or ".jpeg"
            ? System.Drawing.Imaging.ImageFormat.Jpeg
            : ext == ".bmp" ? System.Drawing.Imaging.ImageFormat.Bmp : System.Drawing.Imaging.ImageFormat.Png;
        bmp.Save(path, fmt);
    }

    #endregion
    #region Pages

    /// <summary>
    /// Cuts the rendered image into pages: rows are never split, the time scale repeats on every page, and wide
    /// charts are shrunk to fit (or continue on pages to the right).
    /// </summary>
    private List<PageSlice> PlanPages(Bitmap bmp, float dpi, SizeF printable, float titleH, out float scale)
    {
        float pxToPt = 72f / dpi;
        scale = 1f;
        if (bmp.Width * pxToPt > printable.Width)
        {
            scale = Math.Max(0.3f, printable.Width / (bmp.Width * pxToPt));
        }

        // page sizes in image pixels
        int pageWpx = (int)(printable.Width / (pxToPt * scale));
        int header = _renderHeaderPx;
        int rowH = _renderRowPx;
        var slices = new List<PageSlice>();
        int bodyTop = header;
        int bodyEnd = bmp.Height;
        var tilesX = new List<(int X, int W)>();
        if (scale > 0.3f || bmp.Width <= pageWpx)
        {
            tilesX.Add((0, Math.Min(bmp.Width, pageWpx)));
        }
        else
        {
            for (int x = 0; x < bmp.Width; x += pageWpx)
            {
                tilesX.Add((x, Math.Min(pageWpx, bmp.Width - x)));
            }
        }

        int y = bodyTop;
        bool first = true;
        while (y < bodyEnd)
        {
            int avail = (int)((printable.Height - (first ? titleH : 0)) / (pxToPt * scale)) - header;
            avail = Math.Max(rowH, avail);
            int take = Math.Min(avail, bodyEnd - y);
            int rowsEnd = bodyTop + _rows.Count * rowH;
            if (y + take < rowsEnd && y < rowsEnd)
            {
                take = Math.Max(rowH, (take / rowH) * rowH); // whole rows
            }

            foreach (var (tx, tw) in tilesX)
            {
                slices.Add(new PageSlice(new Rectangle(tx, 0, tw, header), new Rectangle(tx, y, tw, take)));
            }

            y += take;
            first = false;
        }

        if (slices.Count == 0)
        {
            foreach (var (tx, tw) in tilesX)
            {
                slices.Add(new PageSlice(new Rectangle(tx, 0, tw, header), Rectangle.Empty));
            }
        }

        return slices;
    }

    // the header / row sizes of the last render (pixels at the render DPI)
    private int _renderHeaderPx;

    private int _renderRowPx;

    private Bitmap RenderForPages(GanttExportOptions o)
    {
        float k = (float)Math.Round(96 * Math.Clamp(o.Scale, 0.5f, 4f)) / 96f;
        _renderHeaderPx = (int)Math.Round(48 * k);
        _renderRowPx = (int)Math.Round(_rowHeight * k);
        return RenderImage(o);
    }

    /// <summary>
    /// The project as a PDF: title, the time scale repeated on each page, page numbers.
    /// </summary>
    public byte[] ToPdf(GanttExportOptions? options = null)
    {
        var o = options ?? new GanttExportOptions();
        using var bmp = RenderForPages(o);
        float dpi = bmp.HorizontalResolution;
        var page = o.Landscape
            ? new SizeF(Math.Max(o.PageSize.Width, o.PageSize.Height), Math.Min(o.PageSize.Width, o.PageSize.Height))
            : o.PageSize;
        const float margin = 30f;
        const float footer = 18f;
        string title = o.Title.Length > 0 ? o.Title : FindForm()?.Text ?? "Project";
        float titleH = 28f;
        var printable = new SizeF(page.Width - margin * 2, page.Height - margin * 2 - footer);
        var plan = PlanPages(bmp, dpi, printable, titleH, out float scale);
        var pdf = new PdfBuilder { Title = title };
        float k = 72f / dpi * scale;
        for (int i = 0; i < plan.Count; i++)
        {
            var p = pdf.AddPage(page.Width, page.Height);
            float y = margin;
            if (i == 0)
            {
                p.Text(title, margin, y, printable.Width, 20, 14, Color.Black, bold: true);
                p.Text(
                    $"{ProjectStart:d} – {ProjectEnd.AddDays(-1):d}",
                    margin,
                    y,
                    printable.Width,
                    20,
                    9,
                    Color.DimGray,
                    align: HorizontalAlignment.Right);
                y += titleH;
            }

            var s = plan[i];
            using (var head = bmp.Clone(s.Header, bmp.PixelFormat))
            {
                p.Image(head, margin, y, s.Header.Width * k, s.Header.Height * k);
            }

            y += s.Header.Height * k;
            if (!s.Body.IsEmpty)
            {
                using (var body = bmp.Clone(s.Body, bmp.PixelFormat))
                {
                    p.Image(body, margin, y, s.Body.Width * k, s.Body.Height * k);
                }
            }

            p.Text(
                $"Page {i + 1} of {plan.Count}",
                margin,
                page.Height - margin - footer + 4,
                printable.Width,
                footer,
                8,
                Color.DimGray,
                align: HorizontalAlignment.Right);
        }

        return pdf.Build();
    }

    public void ExportPdf(string path, GanttExportOptions? options = null) => File.WriteAllBytes(path, ToPdf(options));

    /// <summary>
    /// A PrintDocument laid out like the PDF (use it with your own print UI).
    /// </summary>
    public PrintDocument CreatePrintDocument(GanttExportOptions? options = null)
    {
        var o = options ?? new GanttExportOptions();
        var doc = new PrintDocument { DocumentName = o.Title.Length > 0 ? o.Title : FindForm()?.Text ?? "Project" };
        doc.DefaultPageSettings.Landscape = o.Landscape;
        Bitmap? bmp = null;
        List<PageSlice>? plan = null;
        float scale = 1;
        int index = 0;
        doc.BeginPrint += (_, _) =>
        {
            bmp?.Dispose();
            bmp = RenderForPages(o);
            plan = null;
            index = 0;
        };
        doc.EndPrint += (_, _) =>
        {
            bmp?.Dispose();
            bmp = null;
        };
        doc.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            var m = e.MarginBounds; // hundredths of an inch
            float titleH = 40;
            if (plan == null)
            {
                // plan in points (1/72") from the margin bounds
                plan = PlanPages(
                    bmp!,
                    bmp!.HorizontalResolution,
                    new SizeF(m.Width * 0.72f, (m.Height - 20) * 0.72f),
                    titleH * 0.72f,
                    out scale);
            }

            float k = 100f / bmp!.HorizontalResolution * scale; // pixels → hundredths of an inch
            float y = m.Top;
            if (index == 0)
            {
                using var tf = new Font("Segoe UI", 14f, FontStyle.Bold);
                g.DrawString(doc.DocumentName, tf, Brushes.Black, m.Left, y);
                y += titleH;
            }

            var s = plan[index];
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(bmp, new RectangleF(m.Left, y, s.Header.Width * k, s.Header.Height * k), s.Header, GraphicsUnit.Pixel);
            y += s.Header.Height * k;
            if (!s.Body.IsEmpty)
            {
                g.DrawImage(bmp, new RectangleF(m.Left, y, s.Body.Width * k, s.Body.Height * k), s.Body, GraphicsUnit.Pixel);
            }

            using (var ff = new Font("Segoe UI", 8f))
            {
                string pg = $"Page {index + 1} of {plan.Count}";
                var sz = g.MeasureString(pg, ff);
                g.DrawString(pg, ff, Brushes.DimGray, m.Right - sz.Width, m.Bottom - sz.Height);
            }

            index++;
            e.HasMorePages = index < plan.Count;
        };
        return doc;
    }

    /// <summary>
    /// Prints the project, with a preview first by default.
    /// </summary>
    public void Print(bool preview = true, GanttExportOptions? options = null)
    {
        using var doc = CreatePrintDocument(options);
        if (preview)
        {
            using var dlg = new PrintPreviewDialog
            {
                Document = doc,
                Width = 1100,
                Height = 800,
                UseAntiAlias = true
            };
            XUI.Controls.ThemedScrollBars.Apply(dlg);
            dlg.ShowDialog(FindForm());
        }
        else
        {
            using var pd = new PrintDialog
            {
                Document = doc,
                UseEXDialog = true
            };
            if (pd.ShowDialog(FindForm()) == DialogResult.OK)
            {
                doc.Print();
            }
        }
    }

    #endregion
}
