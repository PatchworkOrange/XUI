using System.Globalization;
using XUI.Charts;
using XUI.Pdf;
using XUI.Theming;

namespace XUI.Grid;

public partial class XGrid
{
    /// <summary>
    /// Exports the visible rows (current sort, filter, grouping and formatting) as a PDF document.
    /// </summary>
    public void ExportToPdf(string path, GridPdfOptions? options = null) => File.WriteAllBytes(path, ToPdf(options));

    public void ExportToPdf(Stream stream, GridPdfOptions? options = null) => stream.Write(ToPdf(options));

    public byte[] ToPdf(GridPdfOptions? options = null)
    {
        var o = options ?? new GridPdfOptions();
        var cols = _visibleColumns.Select(l => l.Column).Where(c => c.EffectiveKind != GridColumnKind.Button).ToList();
        var (pw, ph) = o.PageSize switch
        {
            GridPdfPageSize.A4 => (595.0, 842.0),
            GridPdfPageSize.Legal => (612.0, 1008.0),
            GridPdfPageSize.A3 => (842.0, 1191.0),
            _ => (612.0, 792.0)
        };
        double naturalW = cols.Sum(c => c.Width * 0.75);
        bool landscape = o.Landscape ?? naturalW > pw - o.Margin * 2;
        if (landscape)
        {
            (pw, ph) = (ph, pw);
        }

        double m = o.Margin;
        double printW = pw - m * 2;
        double scale = naturalW > 0 ? printW / naturalW : 1;
        var widths = cols.Select(c => c.Width * 0.75 * scale).ToArray();
        double fs = o.FontSize;
        double rowH = fs * 2.0;
        double headH = fs * 2.3;
        double bandH = fs * 2.0;
        double pad = fs * 0.55;
        int bandDepth = cols.Count == 0 ? 0 : cols.Max(c => c.BandPath.Length);
        double tableHead = bandDepth * bandH + headH;

        var rows = o.SelectedRowsOnly
            ? _view.Where(v => v.IsData && _selected.Contains(v.DataIndex)).ToList()
            : _view.Where(v => !v.IsDetail).ToList();
        bool footer = o.IncludeSummaries && cols.Any(c => c.Summary != GridSummaryType.None);
        if (footer)
        {
            EnsureSummaries();
        }

        string title = o.Title ?? "";
        double titleH = title.Length > 0 ? fs * 2.6 + 6 : 0;
        double pageNumH = fs * 2;

        // pass 1: page breaks (header repeats on every page)
        var pages = new List<(int From, int To)>();
        int start = 0;
        while (start < rows.Count || pages.Count == 0)
        {
            double y = m + (pages.Count == 0 ? titleH : 0) + tableHead;
            double bottom = ph - m - pageNumH;
            int i = start;
            while (i < rows.Count && y + rowH <= bottom)
            {
                y += rowH;
                i++;
            }

            if (i == start && start < rows.Count)
            {
                i++; // a page always takes at least one row
            }

            pages.Add((start, i));
            start = i;
            if (start >= rows.Count)
            {
                break;
            }
        }

        bool footerFits = !footer
            || (pages[^1].To - pages[^1].From) * rowH + m + (pages.Count == 1 ? titleH : 0) + tableHead + rowH <= ph - m - pageNumH;
        if (footer && !footerFits)
        {
            pages.Add((rows.Count, rows.Count));
        }

        var ink = Color.FromArgb(28, 28, 32);
        var muted = Color.FromArgb(105, 105, 115);
        var grid = Color.FromArgb(214, 214, 220);
        var headBack = Color.FromArgb(236, 236, 241);
        var altBack = Color.FromArgb(247, 247, 250);
        var groupBack = Color.FromArgb(230, 232, 238);
        var pdf = new PdfBuilder { Title = title.Length > 0 ? title : FindForm()?.Text ?? "Grid" };

        for (int p = 0; p < pages.Count; p++)
        {
            var page = pdf.AddPage(pw, ph);
            double y = m;
            if (p == 0 && title.Length > 0)
            {
                page.Text(title, m, y, printW, fs * 2.6, fs * 1.7, ink, bold: true);
                y += titleH;
            }

            // bands + header
            double x0 = m;
            if (bandDepth > 0)
            {
                foreach (var (caption, level, first, last) in BandRuns(cols))
                {
                    double bx = m + widths.Take(first).Sum();
                    double bw = widths.Skip(first).Take(last - first + 1).Sum();
                    double by = y + level * bandH;
                    page.FillRect(bx, by, bw, bandH, Color.FromArgb(226 - level * 8, 228 - level * 8, 236 - level * 6));
                    page.Text(caption, bx + pad, by, bw - pad * 2, bandH, fs, ink, bold: true, align: HorizontalAlignment.Center);
                    page.Line(bx, by + bandH, bx + bw, by + bandH, grid);
                    page.Line(bx + bw, by, bx + bw, by + bandH, grid);
                }
            }

            double hx = x0;
            for (int c = 0; c < cols.Count; c++)
            {
                double top = y + cols[c].BandPath.Length * bandH;
                page.FillRect(hx, top, widths[c], y + tableHead - top, headBack);
                page.Text(
                    cols[c].DisplayCaption,
                    hx + pad,
                    top,
                    widths[c] - pad * 2,
                    y + tableHead - top,
                    fs,
                    ink,
                    bold: true,
                    align: cols[c].HeaderAlignment);
                if (c > 0)
                {
                    page.Line(hx, top + 3, hx, y + tableHead - 3, grid);
                }

                hx += widths[c];
            }

            y += tableHead;
            page.Line(m, y, m + printW, y, Color.FromArgb(150, 150, 160), 0.8);

            var (from, to) = pages[p];
            for (int ri = from; ri < to; ri++)
            {
                var vr = rows[ri];
                if (vr.IsGroup)
                {
                    var gn = vr.Group!;
                    page.FillRect(m, y, printW, rowH, groupBack);
                    double indent = gn.Level * fs * 1.6;
                    page.Text(
                        $"{gn.Column.DisplayCaption}: {gn.Column.GroupKeyText(gn.Key)}  ({gn.Rows.Count})",
                        m + pad + indent,
                        y,
                        printW - pad * 2 - indent,
                        rowH,
                        fs,
                        ink,
                        bold: true);
                }
                else
                {
                    if (o.AlternatingRows && ri % 2 == 1)
                    {
                        page.FillRect(m, y, printW, rowH, altBack);
                    }

                    double cx = m;
                    for (int c = 0; c < cols.Count; c++)
                    {
                        PdfCell(page, vr.DataIndex, cols[c], cx, y, widths[c], rowH, fs, pad, o.ApplyFormatting, ink);
                        cx += widths[c];
                    }
                }

                y += rowH;
                page.Line(m, y, m + printW, y, grid, 0.4);
            }

            if (p == pages.Count - 1 && footer)
            {
                page.Line(m, y, m + printW, y, Color.FromArgb(150, 150, 160), 0.8);
                double fx = m;
                for (int c = 0; c < cols.Count; c++)
                {
                    if (cols[c].Summary != GridSummaryType.None)
                    {
                        page.Text(
                            SummaryText(cols[c], GetSummaryValue(cols[c])),
                            fx + pad,
                            y,
                            widths[c] - pad * 2,
                            rowH,
                            fs,
                            ink,
                            bold: true,
                            align: cols[c].Alignment);
                    }

                    fx += widths[c];
                }
            }

            page.Text(
                $"Page {p + 1} of {pages.Count}",
                m,
                ph - m - pageNumH + fs * 0.6,
                printW,
                pageNumH,
                fs * 0.9,
                muted,
                align: HorizontalAlignment.Right);
            if (title.Length > 0 && p > 0)
            {
                page.Text(title, m, ph - m - pageNumH + fs * 0.6, printW / 2, pageNumH, fs * 0.9, muted);
            }
        }

        return pdf.Build();
    }

    private void PdfCell(
        PdfPageCanvas page,
        int dataIndex,
        XGridColumn col,
        double x,
        double y,
        double w,
        double h,
        double fs,
        double pad,
        bool formatting,
        Color ink)
    {
        object? value = GetCellValue(dataIndex, col);
        var rs = formatting && _rules is { Count: > 0 } ? EvaluateRules(dataIndex, col, light: true) : GridCellStyle.None;
        var back = formatting ? rs.Back.Or(col.BackColor) : Color.Empty;
        var fore = formatting ? rs.Fore.Or(col.ForeColor.Or(ink)) : ink;
        if (!back.IsEmpty)
        {
            page.FillRect(x, y, w, h, back);
        }

        double ix = x + pad;
        double iw = w - pad * 2;
        if (rs.Icon >= 0)
        {
            PdfIcon(page, rs, ix + fs * 0.6, y + h / 2, fs * 0.6);
            ix += fs * 1.6;
            iw -= fs * 1.6;
        }

        if (!double.IsNaN(rs.Bar))
        {
            double ax = ix + rs.BarAxis * iw;
            double bw = rs.Bar * iw;
            var barFill = ChartPalette.Lerp(Color.White, rs.BarColor, 0.45);
            page.FillRect(Math.Min(ax, ax + bw), y + h * 0.18, Math.Abs(bw), h * 0.64, barFill);
            page.Line(bw >= 0 ? ax + bw : ax + bw, y + h * 0.18, bw >= 0 ? ax + bw : ax + bw, y + h * 0.82, rs.BarColor, 0.7);
        }

        switch (col.EffectiveKind)
        {
            case GridColumnKind.CheckBox:
                {
                    double s = fs * 1.05;
                    double bx = col.Alignment == HorizontalAlignment.Center ? x + (w - s) / 2 : ix;
                    double by = y + (h - s) / 2;
                    if (value is true)
                    {
                        page.FillRect(bx, by, s, s, ChartPalette.Series(0, false));
                        page.Polyline(
                            [
                                new PointF((float)(bx + s * .22), (float)(by + s * .52)),
                                new PointF((float)(bx + s * .42), (float)(by + s * .72)),
                                new PointF((float)(bx + s * .78), (float)(by + s * .3))],
                            Color.White,
                            s / 7);
                    }
                    else
                    {
                        page.StrokeRect(bx, by, s, s, Color.FromArgb(130, 130, 140), 0.7);
                    }

                    return;
                }

            case GridColumnKind.Progress:
                {
                    double v = value is IConvertible ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : 0;
                    double f = Math.Clamp(v / col.ProgressMaximum, 0, 1);
                    double tw = iw - fs * 3;
                    page.FillRect(ix, y + h / 2 - fs * 0.25, tw, fs * 0.5, Color.FromArgb(225, 225, 232));
                    page.FillRect(ix, y + h / 2 - fs * 0.25, tw * f, fs * 0.5, ChartPalette.Series(0, false));
                    page.Text($"{f * 100:0}%", ix + tw, y, fs * 3, h, fs, fore, align: HorizontalAlignment.Right);
                    return;
                }

            case GridColumnKind.Image:
                return;
            case GridColumnKind.Color when value is Color c:
                page.FillRect(ix, y + h / 2 - fs * 0.45, fs * 1.4, fs * 0.9, c);
                page.StrokeRect(ix, y + h / 2 - fs * 0.45, fs * 1.4, fs * 0.9, Color.FromArgb(160, 160, 170), 0.4);
                ix += fs * 1.9;
                iw -= fs * 1.9;
                break;
        }

        if (rs.HideText)
        {
            return;
        }

        page.Text(
            col.FormatValue(value),
            ix,
            y,
            iw,
            h,
            fs,
            fore,
            bold: rs.Font.HasFlag(FontStyle.Bold),
            align: col.Alignment,
            strike: rs.Font.HasFlag(FontStyle.Strikeout));
    }

    private static void PdfIcon(PdfPageCanvas page, GridCellStyle st, double cx, double cy, double r)
    {
        Color c = st.Icon == 0 ? ChartPalette.Good : st.Icon == 1 ? ChartPalette.Warning : ChartPalette.Critical;
        PointF P(double x, double y) => new((float)x, (float)y);
        switch (st.IconSet)
        {
            case GridIconSet.Arrows:
                if (st.Icon == 0)
                {
                    page.Line(cx, cy + r, cx, cy - r, c, r / 3, true);
                    page.Polyline([P(cx - r * .7, cy - r * .3), P(cx, cy - r), P(cx + r * .7, cy - r * .3)], c, r / 3);
                }
                else if (st.Icon == 1)
                {
                    page.Line(cx - r, cy, cx + r, cy, c, r / 3, true);
                    page.Polyline([P(cx + r * .3, cy - r * .7), P(cx + r, cy), P(cx + r * .3, cy + r * .7)], c, r / 3);
                }
                else
                {
                    page.Line(cx, cy - r, cx, cy + r, c, r / 3, true);
                    page.Polyline([P(cx - r * .7, cy + r * .3), P(cx, cy + r), P(cx + r * .7, cy + r * .3)], c, r / 3);
                }

                break;
            case GridIconSet.Triangles:
                if (st.Icon == 0)
                {
                    page.Polygon([P(cx, cy - r), P(cx + r, cy + r * .7), P(cx - r, cy + r * .7)], c);
                }
                else if (st.Icon == 1)
                {
                    page.FillRect(cx - r, cy - r * .2, r * 2, r * .4, c);
                }
                else
                {
                    page.Polygon([P(cx, cy + r), P(cx + r, cy - r * .7), P(cx - r, cy - r * .7)], c);
                }

                break;
            case GridIconSet.TrafficLights:
                page.FillEllipse(cx, cy, r, r, c);
                var mark = st.Icon == 1 ? Color.FromArgb(40, 30, 0) : Color.White;
                if (st.Icon == 0)
                {
                    page.Polyline([P(cx - r * .5, cy), P(cx - r * .1, cy + r * .35), P(cx + r * .5, cy - r * .3)], mark, r / 4);
                }
                else if (st.Icon == 1)
                {
                    page.Line(cx, cy - r * .5, cx, cy + r * .1, mark, r / 4, true);
                    page.Line(cx, cy + r * .38, cx, cy + r * .4, mark, r / 4, true);
                }
                else
                {
                    page.Line(cx - r * .35, cy - r * .35, cx + r * .35, cy + r * .35, mark, r / 4, true);
                    page.Line(cx + r * .35, cy - r * .35, cx - r * .35, cy + r * .35, mark, r / 4, true);
                }

                break;
            case GridIconSet.Signal:
                {
                    int filled = 4 - st.Icon;
                    double bw = r * 0.38;
                    double gap = r * 0.16;
                    double x = cx - (4 * bw + 3 * gap) / 2;
                    for (int i = 0; i < 4; i++)
                    {
                        double hh = r * (0.6 + 0.4 * i);
                        page.FillRect(
                            x + i * (bw + gap),
                            cy + r - hh,
                            bw,
                            hh,
                            i < filled ? ChartPalette.Series(0, false) : Color.FromArgb(215, 215, 222));
                    }

                    break;
                }

            case GridIconSet.Stars:
                {
                    var pts = Enumerable.Range(0, 10).Select(i =>
                    {
                        double a = -Math.PI / 2 + i * Math.PI / 5;
                        double rr = i % 2 == 0 ? r : r * .45;
                        return P(cx + Math.Cos(a) * rr, cy + Math.Sin(a) * rr);
                    }).ToList();
                    page.Polygon(
                        pts,
                        st.Icon == 0
                            ? ChartPalette.Warning
                            : st.Icon == 1 ? ChartPalette.Lerp(Color.White, ChartPalette.Warning, 0.5) : Color.FromArgb(220, 220, 226));
                    break;
                }
        }
    }
}
