using System.Globalization;
using System.Text;
using System.Xml.Linq;
using XUI.Spreadsheet;

namespace XUI.Pivot;

public partial class XPivotGrid
{
    #region Workbook / XLSX / CSV

    private static readonly Color XlHeader = Color.FromArgb(0xF2, 0xF3, 0xF5);

    private static readonly Color XlTotal = Color.FromArgb(0xE9, 0xEE, 0xFA);
    private static readonly Color XlGrand = Color.FromArgb(0xD6, 0xE0, 0xF6);

    /// <summary>
    /// An Excel number format for a data field (what its cells show).
    /// </summary>
    internal static string ExcelFormat(PivotField f)
    {
        if (f.ShowAs is PivotShowAs.PercentOfGrandTotal
            or PivotShowAs.PercentOfRowTotal
            or PivotShowAs.PercentOfColumnTotal
            or PivotShowAs.PercentDifferenceFromPrevious)
        {
            return "0.0%";
        }

        if (f.ShowAs == PivotShowAs.Rank)
        {
            return "0";
        }

        string fmt = f.Format;
        if (fmt.Length == 0)
        {
            bool whole = f.SummaryType is PivotSummaryType.Count or PivotSummaryType.CountDistinct
                || f.SummaryType != PivotSummaryType.Average && Type.GetTypeCode(f.DataType) is >= TypeCode.SByte and <= TypeCode.UInt64;
            return whole ? "#,##0" : "#,##0.00";
        }

        static string Dec(string s, int fallback) => new(
            '0',
            s.Length > 1 && int.TryParse(s[1..], out int n) ? Math.Clamp(n, 0, 10) : fallback);
        return char.ToUpperInvariant(fmt[0]) switch
        {
            'N' when fmt.Length <= 3 => Dec(fmt, 2) is { Length: > 0 } d ? "#,##0." + d : "#,##0",
            'C' when fmt.Length <= 3 => Dec(fmt, 2) is { Length: > 0 } d ? "$#,##0." + d : "$#,##0",
            'P' when fmt.Length <= 3 => Dec(fmt, 2) is { Length: > 0 } d ? "0." + d + "%" : "0%",
            'F' when fmt.Length <= 3 => Dec(fmt, 2) is { Length: > 0 } d ? "0." + d : "0",
            _ => fmt.Contains('0') || fmt.Contains('#') ? fmt : "General",
        };
    }

    /// <summary>
    /// The pivot as it is shown (expanded / collapsed, totals) on a new worksheet, with merged headers and number formats.
    /// </summary>
    public Workbook ToWorkbook(string sheetName = "Pivot")
    {
        EnsureLayout();
        var r = _result!;
        var book = new Workbook();
        book.BeginUpdate();
        var s = book.Sheets[0];
        s.Name = sheetName;
        bool compact = _rowLayout == PivotRowLayout.Compact;
        int hc = compact ? 1 : Math.Max(1, r.RowFields.Count);
        int nf = r.ColumnFields.Count;
        int bands = _bands;
        CellAddress A(int row, int col) => new(row, col);
        void Merge(int r0, int c0, int r1, int c1)
        {
            if (r1 > r0 || c1 > c0)
            {
                s.Merge(new CellRange(A(r0, c0), A(r1, c1)));
            }
        }

        void Style(int r0, int c0, int r1, int c1, Func<CellStyle, CellStyle> f) => s.SetStyle(new CellRange(A(r0, c0), A(r1, c1)), f);

        // corner: row field captions in the last header row
        if (compact)
        {
            s.SetValue(A(bands - 1, 0), r.RowFields.Count == 0 ? "" : string.Join(" / ", r.RowFields.Select(f => f.DisplayCaption)));
        }
        else
        {
            for (int k = 0; k < r.RowFields.Count; k++)
            {
                s.SetValue(A(bands - 1, k), r.RowFields[k].DisplayCaption);
            }
        }

        Style(0, 0, bands - 1, hc - 1, st => st with
        {
            Bold = true,
            BackColor = XlHeader,
            Border = true
        });

        // column headers
        int ColOf(int line) => hc + line * _nd;
        for (int k = 0; k < nf; k++)
        {
            int j = 0;
            while (j < _colLines.Count)
            {
                var line = _colLines[j];
                int m = line.IsGrandTotal ? 0 : line.Node.Level;
                if (k > m)
                {
                    j++;
                    continue;
                }

                if (k < m)
                {
                    var anc = Ancestor(line.Node, k);
                    int j2 = j;
                    while (j2 + 1 < _colLines.Count
                        && !_colLines[j2 + 1].IsGrandTotal
                        && _colLines[j2 + 1].Node.Level >= k
                        && Ancestor(_colLines[j2 + 1].Node, k) == anc
                        && !(_colLines[j2 + 1].IsTotal && _colLines[j2 + 1].Node == anc))
                    {
                        j2++;
                    }

                    s.SetValue(A(k, ColOf(j)), anc.Text);
                    Merge(k, ColOf(j), k, ColOf(j2) + _nd - 1);
                    j = j2 + 1;
                    continue;
                }

                s.SetValue(A(k, ColOf(j)), line.IsGrandTotal ? "Grand Total" : line.IsTotal ? line.Node.Text + " Total" : line.Node.Text);
                Merge(k, ColOf(j), nf - 1, ColOf(j) + _nd - 1);
                if (line.IsTotal)
                {
                    Style(k, ColOf(j), nf - 1, ColOf(j) + _nd - 1, st => st with { BackColor = line.IsGrandTotal ? XlGrand : XlTotal });
                }

                j++;
            }
        }

        if (bands > nf)
        {
            for (int c = 0; c < ColumnCount; c++)
            {
                s.SetValue(A(nf, hc + c), r.DataFields.Count > 0 ? r.DataFields[c % _nd].DataCaption : "Grand Total");
            }
        }

        if (ColumnCount > 0)
        {
            Style(0, hc, bands - 1, hc + ColumnCount - 1, st => st with
            {
                Bold = true,
                Border = true,
                HAlign = CellHAlign.Center,
                BackColor = st.BackColor.IsEmpty ? XlHeader : st.BackColor
            });
        }

        // body
        for (int i = 0; i < _rowLines.Count; i++)
        {
            var line = _rowLines[i];
            int row = bands + i;
            bool total = IsTotalRow(line);
            if (compact)
            {
                s.SetValue(
                    A(row, 0),
                    line.IsGrandTotal ? "Grand Total" : new string(' ', Math.Max(0, line.Node.Level) * 3) + line.Node.Text);
            }
            else
            {
                int m = line.IsGrandTotal ? 0 : line.Node.Level;
                for (int k = 0; k < Math.Min(m, hc); k++)
                {
                    var anc = Ancestor(line.Node, k);
                    bool first = i == 0
                        || _rowLines[i - 1].IsGrandTotal
                        || _rowLines[i - 1].Node.Level < k
                        || Ancestor(_rowLines[i - 1].Node, k) != anc
                        || (_rowLines[i - 1].IsTotal && _rowLines[i - 1].Node == anc);
                    if (!first)
                    {
                        continue;
                    }

                    int i2 = i;
                    while (i2 + 1 < _rowLines.Count
                        && !_rowLines[i2 + 1].IsGrandTotal
                        && _rowLines[i2 + 1].Node.Level >= k
                        && Ancestor(_rowLines[i2 + 1].Node, k) == anc
                        && !(_rowLines[i2 + 1].IsTotal && _rowLines[i2 + 1].Node == anc))
                    {
                        i2++;
                    }

                    s.SetValue(A(row, k), anc.Text);
                    Merge(row, k, bands + i2, k);
                    Style(row, k, bands + i2, k, st => st with { VAlign = CellVAlign.Top });
                }

                s.SetValue(A(row, m), line.IsGrandTotal ? "Grand Total" : line.IsTotal ? line.Node.Text + " Total" : line.Node.Text);
                if (line.IsTotal)
                {
                    Merge(row, m, row, hc - 1);
                }
            }

            Style(row, 0, row, hc - 1, st => st with
            {
                Border = true,
                BackColor = line.IsGrandTotal ? XlGrand : total ? XlTotal : XlHeader,
                Bold = st.Bold || total
            });
            for (int c = 0; c < ColumnCount; c++)
            {
                var cl = _colLines[c / _nd];
                int d = r.DataFields.Count == 0 ? -1 : c % _nd;
                if (d < 0)
                {
                    continue;
                }

                var v = r.Shown(line.Node, cl.Node, d);
                if (v is double x && !double.IsNaN(x) && !double.IsInfinity(x))
                {
                    s.SetValue(A(row, hc + c), x);
                }

                bool grand = line.IsGrandTotal || cl.IsGrandTotal;
                bool tot = total || cl.IsTotal;
                string nfmt = ExcelFormat(r.DataFields[d]);
                s.SetStyle(CellRange.Of(A(row, hc + c)), st => st with
                {
                    NumberFormat = nfmt,
                    Bold = tot || grand,
                    BackColor = grand ? XlGrand : tot ? XlTotal : Color.Empty
                });
            }
        }

        // widths from the screen layout (logical pixels)
        float k96 = 96f / DeviceDpi;
        for (int k = 0; k < hc; k++)
        {
            s.SetColumnWidth(
                k,
                Math.Max(
                    60,
                    (int)((_rowHeaderX[Math.Min(
                        k + 1,
                        _rowHeaderX.Length - 1)] - _rowHeaderX[Math.Min(k, _rowHeaderX.Length - 1)]) * k96)));
        }

        for (int c = 0; c < ColumnCount; c++)
        {
            s.SetColumnWidth(hc + c, Math.Max(60, (int)(ColWidth(c) * k96)));
        }

        s.FrozenRows = bands;
        s.FrozenColumns = hc;
        book.EndUpdate();
        return book;
    }

    public void ExportToXlsx(string path) => SpreadsheetIO.SaveXlsx(ToWorkbook(), path);
    public void ExportToXlsx(Stream stream) => SpreadsheetIO.SaveXlsx(ToWorkbook(), stream);

    /// <summary>
    /// CSV of the pivot as shown: header rows, then one line per row with its titles and values.
    /// </summary>
    public string ToCsv(char separator = ',')
    {
        var book = ToWorkbook();
        return SpreadsheetIO.ToCsv(book.Sheets[0], separator);
    }

    public void ExportToCsv(string path, char separator = ',') => File.WriteAllText(path, ToCsv(separator), new UTF8Encoding(true));

    #endregion

    #region Layout save / restore

    /// <summary>
    /// The field layout (areas, order, grouping, sorting, filters, summaries, Show-as, expand state, options) as XML.
    /// </summary>
    public string SaveLayout()
    {
        var root = new XElement("PivotLayout",
            new XAttribute("rowLayout", _rowLayout), new XAttribute("rowTotals", _rowTotals), new XAttribute("columnTotals", _colTotals),
            new XAttribute("rowGrandTotals", _rowGrand), new XAttribute("columnGrandTotals", _colGrand));
        foreach (var f in _fields)
        {
            var fe = new XElement("Field", new XAttribute("name", f.FieldName), new XAttribute("area", f.Area), new XAttribute(
                "index",
                f.AreaIndex),
                new XAttribute("summary", f.SummaryType), new XAttribute("group", f.GroupInterval), new XAttribute(
                    "range",
                    f.RangeSize.ToString("R", CultureInfo.InvariantCulture)),
                new XAttribute("sort", f.SortOrder), new XAttribute(
                    "sortBy",
                    f.SortBySummary), new XAttribute("top", f.TopCount), new XAttribute("showAs", f.ShowAs),
                new XAttribute("visual", f.Visualization), new XAttribute("format", f.Format), new XAttribute("caption", f.Caption));
            if (f.FilterValues is { } fv)
            {
                fe.Add(new XElement("Filter", fv.Select(v => new XElement("Value", v))));
            }

            root.Add(fe);
        }

        // paths are joined by a control character XML can't hold, so each part is its own element
        XElement Path(string axis, string p) => new(
            "Collapsed",
            new XAttribute("axis", axis),
            p.Split('\u001F', StringSplitOptions.RemoveEmptyEntries).Select(v => new XElement("Value", v)));
        foreach (var p in _collapsedRows)
        {
            root.Add(Path("row", p));
        }

        foreach (var p in _collapsedCols)
        {
            root.Add(Path("column", p));
        }

        return root.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>
    /// Applies a layout saved by <see cref="SaveLayout"/> (fields are matched by FieldName; unknown ones are skipped).
    /// </summary>
    public void RestoreLayout(string xml)
    {
        var root = XElement.Parse(xml);
        T E<T>(XElement e, string name, T fallback) where T : struct, Enum => Enum.TryParse<T>((string?)e.Attribute(name), out var v)
            ? v
            : fallback;
        bool B(string name, bool fallback) => bool.TryParse((string?)root.Attribute(name), out var b) ? b : fallback;
        BeginUpdate();
        _rowLayout = E(root, "rowLayout", PivotRowLayout.Tabular);
        _rowTotals = B("rowTotals", true);
        _colTotals = B("columnTotals", true);
        _rowGrand = B("rowGrandTotals", true);
        _colGrand = B("columnGrandTotals", true);
        // the same property can be in the pivot more than once: match the n-th field of each name
        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var fe in root.Elements("Field"))
        {
            string name = (string?)fe.Attribute("name") ?? "";
            int nth = seen[name] = seen.GetValueOrDefault(name) + 1;
            if (_fields
                .Where(x => string.Equals(x.FieldName, name, StringComparison.OrdinalIgnoreCase))
                .Skip(nth - 1)
                .FirstOrDefault() is not { } f)
            {
                continue;
            }

            f.Area = E(fe, "area", PivotArea.Hidden);
            f.AreaIndex = (int?)fe.Attribute("index") ?? -1;
            f.SummaryType = E(fe, "summary", PivotSummaryType.Sum);
            f.GroupInterval = E(fe, "group", PivotGroupInterval.None);
            if (double.TryParse((string?)fe.Attribute("range"), NumberStyles.Float, CultureInfo.InvariantCulture, out var rs))
            {
                f.RangeSize = rs;
            }

            f.SortOrder = E(fe, "sort", PivotSortOrder.Ascending);
            f.SortBySummary = (string?)fe.Attribute("sortBy") ?? "";
            f.TopCount = (int?)fe.Attribute("top") ?? 0;
            f.ShowAs = E(fe, "showAs", PivotShowAs.Value);
            f.Visualization = E(fe, "visual", PivotVisualization.None);
            f.Format = (string?)fe.Attribute("format") ?? "";
            f.Caption = (string?)fe.Attribute("caption") ?? "";
            f.FilterValues = fe.Element("Filter") is { } fl ? fl.Elements("Value").Select(v => v.Value).ToList() : null;
        }

        _collapsedRows.Clear();
        _collapsedCols.Clear();
        foreach (var c in root.Elements("Collapsed"))
        {
            ((string?)c.Attribute("axis") == "column"
                ? _collapsedCols
                : _collapsedRows).Add(string.Concat(c.Elements("Value").Select(v => "\u001F" + v.Value)));
        }

        _dirty = true;
        EndUpdate();
        MarkDirty();
    }

    #endregion
}
