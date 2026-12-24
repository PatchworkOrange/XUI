using System.Drawing.Printing;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace XUI.Grid;

public partial class XGrid
{
    #region XLSX

    /// <summary>
    /// Writes the visible rows/columns (current sort and filter) to a real .xlsx workbook: typed numbers, dates and
    /// booleans, bold header, frozen header row, auto-filter, column widths, and group rows as section headers.
    /// </summary>
    public void ExportToXlsx(string path, string sheetName = "Sheet1", bool selectedOnly = false)
    {
        using var fs = File.Create(path);
        ExportToXlsx(fs, sheetName, selectedOnly);
    }

    public void ExportToXlsx(Stream stream, string sheetName = "Sheet1", bool selectedOnly = false)
    {
        var cols = _visibleColumns
            .Select(l => l.Column)
            .Where(c => c.EffectiveKind is not (GridColumnKind.Button or GridColumnKind.Image))
            .ToArray();
        sheetName = new string(sheetName.Where(ch => ch is not ('\\' or '/' or '?' or '*' or '[' or ']' or ':')).ToArray());
        if (sheetName.Length == 0)
        {
            sheetName = "Sheet1";
        }

        if (sheetName.Length > 31)
        {
            sheetName = sheetName[..31];
        }

        using var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
        void Part(string name, string xml)
        {
            var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
            using var w = new StreamWriter(entry.Open(), new UTF8Encoding(false));
            w.Write(xml);
        }

        Part("[Content_Types].xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/></Types>");
        Part("_rels/.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
        Part("xl/workbook.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
            $"<sheets><sheet name=\"{System.Security.SecurityElement.Escape(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
            (cols.Length > 0
                ? $"<definedNames><definedName name=\"_xlnm._FilterDatabase\" localSheetId=\"0\" hidden=\"1\">'{sheetName.Replace("'", "''")}'!$A$1:${ColName(cols.Length - 1)}$1</definedName></definedNames>"
                : "") +
            "</workbook>");
        Part("xl/_rels/workbook.xml.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");
        // styles: 0 normal, 1 header, 2 date, 3 date-time, 4 group row (bold), 5 number with 2 decimals
        Part("xl/styles.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
            "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>" +
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFE7E6F0\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>" +
            "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"6\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +
            "<xf numFmtId=\"14\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "<xf numFmtId=\"22\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
            "<xf numFmtId=\"4\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/></cellXfs>" +
            "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles></styleSheet>");

        var sheet = zip.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Optimal);
        using var s = sheet.Open();
        using var x = XmlWriter.Create(s, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        x.WriteStartDocument(true);
        x.WriteStartElement("worksheet", ns);
        x.WriteStartElement("sheetViews", ns);
        x.WriteStartElement("sheetView", ns);
        x.WriteAttributeString("workbookViewId", "0");
        x.WriteStartElement("pane", ns);
        x.WriteAttributeString("ySplit", "1");
        x.WriteAttributeString("topLeftCell", "A2");
        x.WriteAttributeString("activePane", "bottomLeft");
        x.WriteAttributeString("state", "frozen");
        x.WriteEndElement();
        x.WriteEndElement();
        x.WriteEndElement();
        if (cols.Length > 0)
        {
            x.WriteStartElement("cols", ns);
            for (int i = 0; i < cols.Length; i++)
            {
                x.WriteStartElement("col", ns);
                x.WriteAttributeString("min", (i + 1).ToString(CultureInfo.InvariantCulture));
                x.WriteAttributeString("max", (i + 1).ToString(CultureInfo.InvariantCulture));
                x.WriteAttributeString("width", Math.Max(8, cols[i].Width / 7.0).ToString("0.##", CultureInfo.InvariantCulture));
                x.WriteAttributeString("customWidth", "1");
                x.WriteEndElement();
            }

            x.WriteEndElement();
        }

        x.WriteStartElement("sheetData", ns);
        int rowNum = 1;
        void Cell(int col, object? value, int style)
        {
            string r = ColName(col) + rowNum.ToString(CultureInfo.InvariantCulture);
            if (value is null or DBNull)
            {
                if (style != 0)
                {
                    x.WriteStartElement("c", ns);
                    x.WriteAttributeString("r", r);
                    x.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
                    x.WriteEndElement();
                }

                return;
            }

            x.WriteStartElement("c", ns);
            x.WriteAttributeString("r", r);
            switch (value)
            {
                case bool b:
                    x.WriteAttributeString("t", "b");
                    x.WriteElementString("v", ns, b ? "1" : "0");
                    break;
                case DateTime d when d.Year >= 1900:
                    x.WriteAttributeString("s", d.TimeOfDay == TimeSpan.Zero ? "2" : "3");
                    x.WriteElementString("v", ns, d.ToOADate().ToString("R", CultureInfo.InvariantCulture));
                    break;
                case DateOnly d:
                    x.WriteAttributeString("s", "2");
                    x.WriteElementString("v", ns, d.ToDateTime(TimeOnly.MinValue).ToOADate().ToString("R", CultureInfo.InvariantCulture));
                    break;
                case IConvertible when XGridColumn.IsNumeric(value.GetType()):
                    if (style != 0)
                    {
                        x.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
                    }

                    x.WriteElementString("v", ns, Convert.ToString(value, CultureInfo.InvariantCulture));
                    break;
                default:
                    x.WriteAttributeString("t", "inlineStr");
                    if (style != 0)
                    {
                        x.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
                    }

                    x.WriteStartElement("is", ns);
                    x.WriteStartElement("t", ns);
                    x.WriteAttributeString("xml", "space", null, "preserve");
                    x.WriteString(CleanXml(value is string str
                        ? str
                        : value is Enum ? value.ToString()! : Convert.ToString(value, CultureInfo.CurrentCulture) ?? ""));
                    x.WriteEndElement();
                    x.WriteEndElement();
                    break;
            }

            x.WriteEndElement();
        }

        void BeginRow()
        {
            x.WriteStartElement("row", ns);
            x.WriteAttributeString("r", rowNum.ToString(CultureInfo.InvariantCulture));
        }

        void EndRow()
        {
            x.WriteEndElement();
            rowNum++;
        }

        BeginRow();
        for (int i = 0; i < cols.Length; i++)
        {
            Cell(i, cols[i].DisplayCaption, 1);
        }

        EndRow();
        foreach (var vr in _view)
        {
            if (vr.IsDetail)
            {
                continue;
            }

            if (vr.IsGroup)
            {
                if (selectedOnly)
                {
                    continue;
                }

                var gnode = vr.Group!;
                BeginRow();
                Cell(
                    0,
                    new string(
                        ' ',
                        gnode.Level * 2) + $"{gnode.Column.DisplayCaption}: {gnode.Column.GroupKeyText(gnode.Key)} ({gnode.Rows.Count})",
                    4);
                EndRow();
                continue;
            }

            if (selectedOnly && !_selected.Contains(vr.DataIndex))
            {
                continue;
            }

            BeginRow();
            for (int i = 0; i < cols.Length; i++)
            {
                var v = GetCellValue(vr.DataIndex, cols[i]);
                if (v is Enum or System.Drawing.Color)
                {
                    v = cols[i].FormatValue(v);
                }

                Cell(i, v, v is decimal ? 5 : 0);
            }

            EndRow();
        }

        x.WriteEndElement(); // sheetData
        if (cols.Length > 0)
        {
            x.WriteStartElement("autoFilter", ns);
            x.WriteAttributeString("ref", $"A1:{ColName(cols.Length - 1)}{Math.Max(1, rowNum - 1)}");
            x.WriteEndElement();
        }

        x.WriteEndElement(); // worksheet
        x.WriteEndDocument();
    }

    private static string ColName(int index)
    {
        var sb = new StringBuilder();
        for (int n = index + 1; n > 0; n = (n - 1) / 26)
        {
            sb.Insert(0, (char)('A' + (n - 1) % 26));
        }

        return sb.ToString();
    }

    private static string CleanXml(string s) =>
        s.Any(ch => ch < 0x20 && ch is not ('\t' or '\n' or '\r'))
            ? new string(s.Where(ch => ch >= 0x20 || ch is '\t' or '\n' or '\r').ToArray())
            : s;

    #endregion

    #region Printing

    /// <summary>
    /// Prints the visible rows (current sort, filter and grouping). Shows a preview first by default.
    /// </summary>
    public void Print(bool preview = true, string? title = null)
    {
        using var doc = CreatePrintDocument(title);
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

    /// <summary>
    /// A PrintDocument that renders the grid; use it with your own print UI.
    /// </summary>
    public PrintDocument CreatePrintDocument(string? title = null)
    {
        var doc = new PrintDocument { DocumentName = title ?? FindForm()?.Text ?? "Grid" };
        doc.DefaultPageSettings.Landscape = _totalW > 900;
        var cols = _visibleColumns.Select(l => l.Column).Where(c => c.EffectiveKind != GridColumnKind.Button).ToArray();
        var rows = _view.Where(v => !v.IsDetail).ToList();
        int next = 0;
        int page = 0;
        doc.BeginPrint += (_, _) =>
        {
            next = 0;
            page = 0;
        };
        doc.PrintPage += (_, e) =>
        {
            var g = e.Graphics!;
            var m = e.MarginBounds;
            page++;
            using var font = new Font(Font.FontFamily, 9f);
            using var bold = new Font(font, FontStyle.Bold);
            using var titleFont = new Font(Font.FontFamily, 14f, FontStyle.Bold);
            float y = m.Top;
            if (page == 1 && !string.IsNullOrEmpty(doc.DocumentName))
            {
                g.DrawString(doc.DocumentName, titleFont, Brushes.Black, m.Left, y);
                y += titleFont.GetHeight(g) + 8;
            }

            float total = cols.Sum(c => (float)c.Width);
            float scale = Math.Min(1f, m.Width / Math.Max(1f, total));
            float rowH = font.GetHeight(g) + 6;
            var fmt = new StringFormat
            {
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap,
                LineAlignment = StringAlignment.Center
            };

            // header
            float x = m.Left;
            g.FillRectangle(Brushes.Gainsboro, m.Left, y, total * scale, rowH);
            foreach (var c in cols)
            {
                float w = c.Width * scale;
                g.DrawString(c.DisplayCaption, bold, Brushes.Black, new RectangleF(x + 3, y, w - 6, rowH), fmt);
                x += w;
            }

            y += rowH;
            using var line = new Pen(Color.FromArgb(210, 210, 210));
            while (next < rows.Count && y + rowH <= m.Bottom - rowH)
            {
                var vr = rows[next++];
                x = m.Left;
                if (vr.IsGroup)
                {
                    var gn = vr.Group!;
                    g.FillRectangle(Brushes.WhiteSmoke, m.Left, y, total * scale, rowH);
                    g.DrawString(
                        new string(' ', gn.Level * 4) + $"{gn.Column.DisplayCaption}: {gn.Column.GroupKeyText(gn.Key)}  ({gn.Rows.Count})",
                        bold,
                        Brushes.Black,
                        new RectangleF(x + 3, y, total * scale, rowH),
                        fmt);
                }
                else
                {
                    foreach (var c in cols)
                    {
                        float w = c.Width * scale;
                        var v = GetCellValue(vr.DataIndex, c);
                        string text = c.EffectiveKind switch
                        {
                            GridColumnKind.CheckBox => v is true ? "☑" : "☐",
                            GridColumnKind.Progress => $"{Convert.ToDouble(v ?? 0, CultureInfo.InvariantCulture) / c.ProgressMaximum:P0}",
                            _ => c.FormatValue(v),
                        };
                        fmt.Alignment = c.Alignment switch
                        {
                            HorizontalAlignment.Right => StringAlignment.Far,
                            HorizontalAlignment.Center => StringAlignment.Center,
                            _ => StringAlignment.Near
                        };
                        g.DrawString(text, font, Brushes.Black, new RectangleF(x + 3, y, w - 6, rowH), fmt);
                        x += w;
                    }

                    fmt.Alignment = StringAlignment.Near;
                }

                y += rowH;
                g.DrawLine(line, m.Left, y, m.Left + total * scale, y);
            }

            if (next >= rows.Count && _showFooter)
            {
                x = m.Left;
                foreach (var c in cols)
                {
                    float w = c.Width * scale;
                    if (c.Summary != GridSummaryType.None)
                    {
                        g.DrawString(
                            SummaryText(c, GetSummaryValue(c)),
                            bold,
                            Brushes.Black,
                            new RectangleF(x + 3, y + 2, w - 6, rowH),
                            fmt);
                    }

                    x += w;
                }
            }

            g.DrawString($"Page {page}", font, Brushes.Gray, m.Right - 60, m.Bottom + 10);
            e.HasMorePages = next < rows.Count;
        };
        return doc;
    }

    #endregion
}
