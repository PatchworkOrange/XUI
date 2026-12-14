using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace XUI.Spreadsheet;

public static partial class SpreadsheetIO
{
    private static readonly XNamespace X = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    private static readonly XNamespace Pkg = "http://schemas.openxmlformats.org/package/2006/relationships";

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static readonly Dictionary<int, string> s_builtIn = new Dictionary<int, string>
    {
        [0] = "General",
        [1] = "0",
        [2] = "0.00",
        [3] = "#,##0",
        [4] = "#,##0.00",
        [9] = "0%",
        [10] = "0.00%",
        [11] = "0.00E+00",
        [12] = "# ?/?",
        [13] = "# ??/??",
        [14] = "m/d/yyyy",
        [15] = "d-mmm-yy",
        [16] = "d-mmm",
        [17] = "mmm-yy",
        [18] = "h:mm AM/PM",
        [19] = "h:mm:ss AM/PM",
        [20] = "h:mm",
        [21] = "h:mm:ss",
        [22] = "m/d/yyyy h:mm",
        [37] = "#,##0 ;(#,##0)",
        [38] = "#,##0 ;[Red](#,##0)",
        [39] = "#,##0.00;(#,##0.00)",
        [40] = "#,##0.00;[Red](#,##0.00)",
        [45] = "mm:ss",
        [46] = "[h]:mm:ss",
        [47] = "mmss.0",
        [48] = "##0.0E+0",
        [49] = "@"
    };

    public static void SaveXlsx(Workbook book, string path)
    {
        using FileStream stream = File.Create(path);
        SaveXlsx(book, stream);
    }

    public static void SaveXlsx(Workbook book, Stream stream)
    {
        List<CellStyle> list = new List<CellStyle> { CellStyle.Default };
        Dictionary<CellStyle, int> dictionary = new Dictionary<CellStyle, int> { [CellStyle.Default] = 0 };
        foreach (Worksheet sheet in book.Sheets)
        {
            foreach (var (_, cell2) in sheet.Cells)
            {
                if (!dictionary.ContainsKey(cell2.Style))
                {
                    dictionary[cell2.Style] = list.Count;
                    list.Add(cell2.Style);
                }
            }
        }

        List<Dxf> dxfs = CollectDxfs(book);
        ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
        try
        {
            XNamespace ct = "http://schemas.openxmlformats.org/package/2006/content-types";
            Write(
                "[Content_Types].xml",
                new XDocument(new XElement(
                    ct + "Types",
                    new XElement(
                        ct + "Default",
                        new XAttribute("Extension", "rels"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                    new XElement(ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                    new XElement(
                        ct + "Default",
                        new XAttribute("Extension", "vml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.vmlDrawing")),
                    book.Sheets.Select((Worksheet s, int i) => (s.Notes.Count == 0)
                        ? null
                        : new XElement(
                            ct + "Override",
                            new XAttribute("PartName", $"/xl/comments{i + 1}.xml"),
                            new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.comments+xml"))),
                    new XElement(
                        ct + "Override",
                        new XAttribute("PartName", "/xl/workbook.xml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                    new XElement(
                        ct + "Override",
                        new XAttribute("PartName", "/xl/styles.xml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")),
                    book.Sheets.Select((Worksheet _, int i) => new XElement(
                        ct + "Override",
                        new XAttribute("PartName", $"/xl/worksheets/sheet{i + 1}.xml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"))))));
            Write(
                "_rels/.rels",
                new XDocument(new XElement(
                    Pkg + "Relationships",
                    new XElement(
                        Pkg + "Relationship",
                        new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                        new XAttribute("Target", "xl/workbook.xml")))));
            Write(
                "xl/workbook.xml",
                new XDocument(new XElement(
                    X + "workbook",
                    new XAttribute(XNamespace.Xmlns + "r", R),
                    new XElement(
                        X + "sheets",
                        book.Sheets.Select((Worksheet s, int i) => new XElement(
                            X + "sheet",
                            new XAttribute("name", s.Name),
                            new XAttribute("sheetId", i + 1),
                            new XAttribute(R + "id", $"rId{i + 1}")))),
                    DefinedNamesXml(book),
                    new XElement(X + "calcPr", new XAttribute("calcId", 191029), new XAttribute("fullCalcOnLoad", 1)))));
            Write(
                "xl/_rels/workbook.xml.rels",
                new XDocument(new XElement(
                    Pkg + "Relationships",
                    book.Sheets.Select((Worksheet _, int i) => new XElement(
                        Pkg + "Relationship",
                        new XAttribute("Id", $"rId{i + 1}"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),
                        new XAttribute("Target", $"worksheets/sheet{i + 1}.xml"))),
                    new XElement(
                        Pkg + "Relationship",
                        new XAttribute("Id", $"rId{book.Sheets.Count + 1}"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"),
                        new XAttribute("Target", "styles.xml")))));
            XElement xElement = StylesXml(list);
            XElement xElement2 = DxfsXml(dxfs);
            if (xElement2 != null)
            {
                xElement.Add(xElement2);
            }

            Write("xl/styles.xml", new XDocument(xElement));
            for (int num = 0; num < book.Sheets.Count; num++)
            {
                Worksheet worksheet = book.Sheets[num];
                bool flag = worksheet.Notes.Count > 0;
                XElement xElement3 = SheetXml(worksheet, dictionary);
                xElement3.Add(FeatureXml(worksheet, dxfs, flag));
                Write($"xl/worksheets/sheet{num + 1}.xml", new XDocument(xElement3));
                if (flag)
                {
                    Write($"xl/comments{num + 1}.xml", CommentsXml(worksheet));
                    using (StreamWriter streamWriter = new StreamWriter(
                        zip.CreateEntry($"xl/drawings/vmlDrawing{num + 1}.vml", CompressionLevel.Optimal).Open(),
                        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
                    {
                        streamWriter.Write(VmlXml(worksheet, num + 1));
                    }

                    Write(
                        $"xl/worksheets/_rels/sheet{num + 1}.xml.rels",
                        new XDocument(new XElement(
                            Pkg + "Relationships",
                            new XElement(
                                Pkg + "Relationship",
                                new XAttribute("Id", "rIdCmt"),
                                new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/comments"),
                                new XAttribute("Target", $"../comments{num + 1}.xml")),
                            new XElement(
                                Pkg + "Relationship",
                                new XAttribute("Id", "rIdVml"),
                                new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/vmlDrawing"),
                                new XAttribute("Target", $"../drawings/vmlDrawing{num + 1}.vml")))));
                }
            }
        }
        finally
        {
            if (zip != null)
            {
                ((IDisposable)zip).Dispose();
            }
        }

        void Write(string name, XDocument doc)
        {
            using StreamWriter textWriter = new StreamWriter(
                zip.CreateEntry(name, CompressionLevel.Optimal).Open(),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            doc.Save(textWriter, SaveOptions.DisableFormatting);
        }
    }

    private static string Argb(Color c)
    {
        return $"FF{c.R:X2}{c.G:X2}{c.B:X2}";
    }

    private static XElement StylesXml(List<CellStyle> styles)
    {
        List<(bool, bool, bool, bool, float, Color)> list = new List<(bool, bool, bool, bool, float, Color)> { (false, false, false, false, 0f, Color.Empty) };
        List<Color> list2 = new List<Color>
        {
            Color.Empty,
            Color.Empty
        };
        Dictionary<string, int> dictionary = new Dictionary<string, int>();
        List<XElement> list3 = new List<XElement>();
        foreach (CellStyle s in styles)
        {
            (bool, bool, bool, bool, float, Color) item = (s.Bold, s.Italic, s.Underline, s.Strikeout, s.FontSize, s.ForeColor);
            int num = list.IndexOf(item);
            if (num < 0)
            {
                num = list.Count;
                list.Add(item);
            }

            int num2 = 0;
            if (!s.BackColor.IsEmpty)
            {
                num2 = list2.FindIndex(2, (Color c) => c.ToArgb() == s.BackColor.ToArgb());
                if (num2 < 0)
                {
                    num2 = list2.Count;
                    list2.Add(s.BackColor);
                }
            }

            int value = s_builtIn.FirstOrDefault(
                (KeyValuePair<int, string> kv) => kv.Value == s.NumberFormat,
                new KeyValuePair<int, string>(-1, "")).Key;
            if (value < 0 && !dictionary.TryGetValue(s.NumberFormat, out value))
            {
                value = 164 + dictionary.Count;
                dictionary[s.NumberFormat] = value;
            }

            XElement xElement = new XElement(
                X + "xf",
                new XAttribute("numFmtId", value),
                new XAttribute("fontId", num),
                new XAttribute("fillId", num2),
                new XAttribute("borderId", s.Border ? 1 : 0),
                new XAttribute("xfId", 0));
            if (value != 0)
            {
                xElement.Add(new XAttribute("applyNumberFormat", 1));
            }

            if (s.HAlign != CellHAlign.General || s.VAlign != CellVAlign.Center || s.Wrap)
            {
                XElement xElement2 = new XElement(X + "alignment");
                if (s.HAlign != CellHAlign.General)
                {
                    xElement2.Add(new XAttribute("horizontal", s.HAlign.ToString().ToLowerInvariant()));
                }

                xElement2.Add(new XAttribute(
                    "vertical",
                    (s.VAlign == CellVAlign.Center) ? "center" : s.VAlign.ToString().ToLowerInvariant()));
                if (s.Wrap)
                {
                    xElement2.Add(new XAttribute("wrapText", 1));
                }

                xElement.Add(new XAttribute("applyAlignment", 1), xElement2);
            }

            list3.Add(xElement);
        }

        return new XElement(X + "styleSheet", (dictionary.Count == 0)
            ? null
            : new XElement(
                X + "numFmts",
                new XAttribute("count", dictionary.Count),
                dictionary.Select((KeyValuePair<string, int> kv) => new XElement(
                    X + "numFmt",
                    new XAttribute("numFmtId", kv.Value),
                    new XAttribute("formatCode", kv.Key)))), new XElement(
            X + "fonts",
            new XAttribute("count", list.Count),
            list.Select(((bool B, bool I, bool U, bool S, float Size, Color C) f) => new XElement(
                X + "font",
                f.B ? new XElement(X + "b") : null,
                f.I ? new XElement(X + "i") : null,
                f.U ? new XElement(X + "u") : null,
                f.S ? new XElement(X + "strike") : null,
                new XElement(X + "sz", new XAttribute("val", ((f.Size > 0f) ? f.Size : 11f).ToString(Inv))),
                f.C.IsEmpty ? null : new XElement(X + "color", new XAttribute("rgb", Argb(f.C))),
                new XElement(
                    X + "name",
                    new XAttribute("val", "Calibri"))))), new XElement(X + "fills", new XAttribute("count", list2.Count), new XElement(
                    X + "fill",
                    new XElement(X + "patternFill", new XAttribute("patternType", "none"))), new XElement(
                    X + "fill",
                    new XElement(X + "patternFill", new XAttribute("patternType", "gray125"))), from c in list2.Skip(2)
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               select new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   X + "fill",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       X + "patternFill",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           "patternType",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           "solid"),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           X + "fgColor",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               "rgb",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               Argb(c))),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           X + "bgColor",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               "indexed",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               64))))), new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   X + "borders",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       "count",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       2),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       X + "border",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new XElement(X + "left"),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new XElement(X + "right"),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new XElement(X + "top"),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new XElement(X + "bottom"),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new XElement(X + "diagonal")),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       X + "border",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new string[4] {
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           "left",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           "right",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           "top",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           "bottom" }.Select((string side) => new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           X + side,
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               "style",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               "thin"),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               X + "color",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   "auto",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   1)))),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       new XElement(X + "diagonal"))), new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           X + "cellStyleXfs",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               "count",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               1),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               X + "xf",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   "numFmtId",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   0),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   "fontId",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   0),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   "fillId",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   0),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   "borderId",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   0))), new XElement(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   X + "cellXfs",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   new XAttribute(
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       "count",
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       list3.Count),
                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   list3));
    }

    private static XElement SheetXml(Worksheet s, Dictionary<CellStyle, int> styleIndex)
    {
        XElement xElement = new XElement(X + "worksheet", new XAttribute(XNamespace.Xmlns + "r", R));
        XElement xElement2 = new XElement(X + "sheetView", new XAttribute("workbookViewId", 0));
        if (!s.ShowGridLines)
        {
            xElement2.Add(new XAttribute("showGridLines", 0));
        }

        CellAddress key;
        if (s.FrozenRows > 0 || s.FrozenColumns > 0)
        {
            XName name = X + "pane";
            object[] array = new object[3];
            XName? name2 = "topLeftCell";
            key = new CellAddress(s.FrozenRows, s.FrozenColumns);
            array[0] = new XAttribute(name2, key.ToString());
            array[1] = new XAttribute("state", "frozen");
            ref object reference = ref array[2];
            XName? name3 = "activePane";
            string value;
            if (s.FrozenRows > 0 && s.FrozenColumns > 0)
            {
                value = "bottomRight";
            }
            else
            {
                value = ((s.FrozenRows > 0) ? "bottomLeft" : "topRight");
            }

            reference = new XAttribute(name3, value);
            XElement xElement3 = new XElement(name, array);
            if (s.FrozenColumns > 0)
            {
                xElement3.Add(new XAttribute("xSplit", s.FrozenColumns));
            }

            if (s.FrozenRows > 0)
            {
                xElement3.Add(new XAttribute("ySplit", s.FrozenRows));
            }

            xElement2.Add(xElement3);
        }

        xElement.Add(new XElement(X + "sheetViews", xElement2));
        xElement.Add(new XElement(
            X + "sheetFormatPr",
            new XAttribute("defaultRowHeight", ((double)s.DefaultRowHeight * 0.75).ToString("0.##", Inv)),
            new XAttribute("baseColWidth", 10)));
        List<int> list = (from k in s._colWidths.Keys.Union(s._hiddenCols)
                          orderby k
                          select k).ToList();
        if (list.Count > 0)
        {
            xElement.Add(new XElement(
                X + "cols",
                list.Select((int k) => new XElement(
                    X + "col",
                    new XAttribute("min", k + 1),
                    new XAttribute("max", k + 1),
                    new XAttribute("width", Math.Max(0.0, (double)(s.StoredColumnWidth(k) - 5) / 7.0).ToString("0.##", Inv)),
                    new XAttribute("customWidth", 1),
                    s._hiddenCols.Contains(k) ? new XAttribute("hidden", 1) : null))));
        }

        XElement xElement4 = new XElement(X + "sheetData");
        Dictionary<int, List<KeyValuePair<CellAddress, Cell>>> dictionary = (from kv in s.Cells
                                                                             group kv by kv.Key.Row).ToDictionary(
                                                                                 (IGrouping<int, KeyValuePair<CellAddress, Cell>> g) => g.Key,
                                                                                 (IGrouping<int, KeyValuePair<CellAddress, Cell>> g) => g.ToList());
        HashSet<int> hashSet = s.HiddenRowSet();
        foreach (int item in from k in dictionary.Keys.Union(hashSet).Union(s._rowHeights.Keys)
                             orderby k
                             select k)
        {
            XElement xElement5 = new XElement(X + "row", new XAttribute("r", item + 1));
            if (s._rowHeights.TryGetValue(item, out var value2))
            {
                xElement5.Add(new XAttribute("ht", ((double)value2 * 0.75).ToString("0.##", Inv)), new XAttribute("customHeight", 1));
            }

            if (hashSet.Contains(item))
            {
                xElement5.Add(new XAttribute("hidden", 1));
            }

            foreach (KeyValuePair<CellAddress, Cell> item2 in (dictionary.GetValueOrDefault(item) ?? new List<KeyValuePair<CellAddress, Cell>>()).OrderBy((KeyValuePair<CellAddress, Cell> kv) => kv.Key.Col))
            {
                item2.Deconstruct(out key, out var value3);
                CellAddress cellAddress = key;
                Cell cell = value3;
                XElement xElement6 = new XElement(X + "c", new XAttribute("r", cellAddress.ToString()));
                int valueOrDefault = styleIndex.GetValueOrDefault(cell.Style);
                if (valueOrDefault != 0)
                {
                    xElement6.Add(new XAttribute("s", valueOrDefault));
                }

                if (cell.Formula != null)
                {
                    xElement6.Add(new XElement(X + "f", cell.Formula));
                    object value4 = cell.Value;
                    object obj = value4;
                    if (!(obj is double num))
                    {
                        if (!(obj is string content))
                        {
                            if (!(obj is bool flag))
                            {
                                if (obj is CellError cellError)
                                {
                                    xElement6.Add(new XAttribute("t", "e"), new XElement(X + "v", cellError.Code));
                                }
                            }
                            else
                            {
                                xElement6.Add(new XAttribute("t", "b"), new XElement(X + "v", flag ? 1 : 0));
                            }
                        }
                        else
                        {
                            xElement6.Add(new XAttribute("t", "str"), new XElement(X + "v", content));
                        }
                    }
                    else
                    {
                        xElement6.Add(new XElement(X + "v", num.ToString("R", Inv)));
                    }
                }
                else
                {
                    object value5 = cell.Value;
                    object obj2 = value5;
                    if (!(obj2 is double num2))
                    {
                        if (!(obj2 is string text))
                        {
                            if (!(obj2 is bool flag2))
                            {
                                if (obj2 is CellError cellError2)
                                {
                                    xElement6.Add(new XAttribute("t", "e"), new XElement(X + "v", cellError2.Code));
                                }
                            }
                            else
                            {
                                xElement6.Add(new XAttribute("t", "b"), new XElement(X + "v", flag2 ? 1 : 0));
                            }
                        }
                        else
                        {
                            xElement6.Add(
                                new XAttribute("t", "inlineStr"),
                                new XElement(X + "is", new XElement(X + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text)));
                        }
                    }
                    else
                    {
                        xElement6.Add(new XElement(X + "v", num2.ToString("R", Inv)));
                    }
                }

                xElement5.Add(xElement6);
            }

            xElement4.Add(xElement5);
        }

        xElement.Add(xElement4);
        return xElement;
    }

    public static Workbook LoadXlsx(string path)
    {
        using FileStream stream = File.OpenRead(path);
        return LoadXlsx(stream);
    }

    public static Workbook LoadXlsx(Stream stream)
    {
        ZipArchive zip;
        try
        {
            zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        }
        catch (InvalidDataException innerException)
        {
            throw new FormatException("That isn't an .xlsx file.", innerException);
        }

        using (zip)
        {
            XDocument? Read(string text4)
            {
                ZipArchiveEntry zipArchiveEntry = zip.GetEntry(text4) ?? zip.Entries.FirstOrDefault((ZipArchiveEntry x) => x.FullName.Equals(
                    text4,
                    StringComparison.OrdinalIgnoreCase));
                if (zipArchiveEntry != null)
                {
                    using Stream stream2 = zipArchiveEntry.Open();
                    return XDocument.Load(stream2);
                }

                return null;
            }

            XDocument xDocument = Read("xl/workbook.xml") ?? throw new FormatException("The file has no workbook part.");
            Dictionary<string, string> dictionary = (Read("xl/_rels/workbook.xml.rels")?.Root?.Elements(Pkg + "Relationship") ?? Array.Empty<XElement>()).ToDictionary(
                (XElement r) => (string?)r.Attribute("Id"),
                (XElement r) => (string?)r.Attribute("Target"));
            List<string> shared = (Read("xl/sharedStrings.xml")?.Root?.Elements(X + "si") ?? Array.Empty<XElement>()).Select((XElement si) => string.Concat(from t in si.Descendants(X + "t")
                                                                                                                                                            select t.Value)).ToList();
            XDocument doc = Read("xl/styles.xml");
            List<CellStyle> styles = ReadStyles(doc);
            List<Dxf> dxfs = ReadDxfs(doc);
            Workbook workbook = new Workbook();
            workbook.BeginUpdate();
            bool flag = true;
            foreach (XElement item in xDocument.Root.Element(X + "sheets")?.Elements(X + "sheet") ?? Array.Empty<XElement>())
            {
                string name = ((string?)item.Attribute("name")) ?? "Sheet";
                string text = (string?)item.Attribute(R + "id");
                if (text == null || !dictionary.TryGetValue(text, out var value))
                {
                    continue;
                }

                value = value.TrimStart('/');
                if (!value.StartsWith("xl/", StringComparison.OrdinalIgnoreCase))
                {
                    value = "xl/" + value;
                }

                XDocument xDocument2 = Read(value);
                if (xDocument2 == null)
                {
                    continue;
                }

                Worksheet worksheet;
                if (flag)
                {
                    worksheet = workbook.Sheets[0];
                    worksheet.Name = name;
                    flag = false;
                }
                else
                {
                    worksheet = workbook.AddSheet(name);
                }

                ReadSheet(xDocument2, worksheet, shared, styles);
                ReadFeatures(xDocument2.Root, worksheet, dxfs);
                XDocument xDocument3 = Read(RelsPathFor(value));
                if (xDocument3 != null)
                {
                    foreach (XElement item2 in xDocument3.Root?.Elements(Pkg + "Relationship") ?? Array.Empty<XElement>())
                    {
                        string? text2 = (string?)item2.Attribute("Type");
                        if (text2 != null && text2.EndsWith("/comments"))
                        {
                            XDocument xDocument4 = Read(ResolveTarget(value, (string?)item2.Attribute("Target")));
                            if (xDocument4 != null)
                            {
                                ReadComments(xDocument4, worksheet);
                            }
                        }
                    }
                }

                worksheet.ApplyFilter();
                foreach (int filteredRow in worksheet._filteredRows)
                {
                    worksheet._hiddenRows.Remove(filteredRow);
                }

                worksheet._hiddenUnion = null;
            }

            List<DefinedName> list = new List<DefinedName>();
            foreach (XElement item3 in xDocument.Root.Element(X + "definedNames")?.Elements(X + "definedName") ?? Array.Empty<XElement>())
            {
                string text3 = ((string?)item3.Attribute("name")) ?? "";
                if (!text3.StartsWith("_xlnm.", StringComparison.OrdinalIgnoreCase)
                    && item3.Attribute("localSheetId") == null
                    && Workbook.IsValidName(text3))
                {
                    list.Add(new DefinedName(text3, item3.Value.TrimStart('=')));
                }
            }

            workbook.SetNamesSilently(list);
            workbook.EndUpdate();
            workbook.Recalculate();
            return workbook;
        }
    }

    private static List<CellStyle> ReadStyles(XDocument? doc)
    {
        List<CellStyle> list = new List<CellStyle>();
        XElement xElement = doc?.Root;
        if (xElement == null)
        {
            return list;
        }

        Dictionary<int, string> dictionary = new Dictionary<int, string>(s_builtIn) { [14] = Worksheet.DateFormat };
        foreach (XElement item in xElement.Element(X + "numFmts")?.Elements(X + "numFmt") ?? Array.Empty<XElement>())
        {
            dictionary[(int)item.Attribute("numFmtId")] = (string?)item.Attribute("formatCode");
        }

        List<(bool, bool, bool, bool, float, Color)> list2 = (xElement.Element(X + "fonts")?.Elements(X + "font") ?? Array.Empty<XElement>()).Select((XElement f) =>
        {
            XElement xElement3 = f.Element(X + "b");
            float result;
            return (B: xElement3 != null
                && (string?)xElement3.Attribute("val") != "0", I: f.Element(X + "i") != null, U: f.Element(X + "u") != null, S: f.Element(X + "strike") != null, Size: float.TryParse(
                (string?)f.Element(X + "sz")?.Attribute("val"),
                NumberStyles.Float,
                Inv,
                out result)
                ? result
                : 11f, C: Col(f.Element(X + "color")));
        }).ToList();
        List<Color> list3 = (xElement.Element(X + "fills")?.Elements(X + "fill") ?? Array.Empty<XElement>()).Select((XElement f) =>
        {
            XElement xElement3 = f.Element(X + "patternFill");
            return (xElement3 != null && (string?)xElement3.Attribute("patternType") == "solid")
                ? Col(xElement3.Element(X + "fgColor"))
                : Color.Empty;
        }).ToList();
        List<bool> list4 = (xElement.Element(X + "borders")?.Elements(X + "border") ?? Array.Empty<XElement>())
            .Select((XElement b) => b.Elements().Any((XElement side) => side.Attribute("style") != null))
            .ToList();
        foreach (XElement item2 in xElement.Element(X + "cellXfs")?.Elements(X + "xf") ?? Array.Empty<XElement>())
        {
            XElement xf = item2;
            (bool, bool, bool, bool, float, Color) tuple = ((I("fontId") < list2.Count)
                ? list2[I("fontId")]
                : default((bool, bool, bool, bool, float, Color)));
            XElement xElement2 = xf.Element(X + "alignment");
            CellStyle cellStyle = new CellStyle
            {
                NumberFormat = dictionary.GetValueOrDefault(I("numFmtId"), "General"),
                Bold = tuple.Item1,
                Italic = tuple.Item2,
                Underline = tuple.Item3,
                Strikeout = tuple.Item4,
                FontSize = ((Math.Abs(tuple.Item5 - 11f) < 0.1f || tuple.Item5 == 0f) ? 0f : tuple.Item5),
                ForeColor = tuple.Item6,
                BackColor = ((I("fillId") < list3.Count) ? list3[I("fillId")] : Color.Empty),
                Border = (I("borderId") < list4.Count && list4[I("borderId")])
            };
            CellStyle cellStyle2 = cellStyle;
            string text = (string?)xElement2?.Attribute("horizontal");
            if (1 == 0)
            {
            }

            CellHAlign hAlign;
            switch (text)
            {
                case "left":
                    hAlign = CellHAlign.Left;
                    break;
                case "center":
                case "centerContinuous":
                    hAlign = CellHAlign.Center;
                    break;
                case "right":
                    hAlign = CellHAlign.Right;
                    break;
                default:
                    hAlign = CellHAlign.General;
                    break;
            }

            if (1 == 0)
            {
            }

            cellStyle2.HAlign = hAlign;
            CellStyle cellStyle3 = cellStyle;
            string text2 = (string?)xElement2?.Attribute("vertical");
            if (1 == 0)
            {
            }

            CellVAlign vAlign = ((text2 == "top") ? CellVAlign.Top : ((text2 == "center") ? CellVAlign.Center : CellVAlign.Bottom));
            if (1 == 0)
            {
            }

            cellStyle3.VAlign = vAlign;
            string text3 = (string?)xElement2?.Attribute("wrapText");
            cellStyle.Wrap = text3 == "1" || text3 == "true";
            CellStyle cellStyle4 = cellStyle;
            list.Add((cellStyle4 == CellStyle.Default) ? CellStyle.Default : cellStyle4);
            int I(string n)
            {
                int result;
                return int.TryParse((string?)xf.Attribute(n), out result) ? result : 0;
            }
        }

        return list;
        static Color Col(XElement? c)
        {
            XAttribute xAttribute = c?.Attribute("rgb");
            Color result;
            if (xAttribute == null || xAttribute.Value.Length < 6)
            {
                result = Color.Empty;
            }
            else
            {
                string value = xAttribute.Value;
                result = Color.FromArgb(255, Color.FromArgb(int.Parse(value.Substring(value.Length - 6), NumberStyles.HexNumber)));
            }

            return result;
        }
    }

    private static void ReadSheet(XDocument doc, Worksheet sheet, List<string> shared, List<CellStyle> styles)
    {
        XElement root = doc.Root;
        XElement xElement = root.Element(X + "sheetViews")?.Element(X + "sheetView");
        if (xElement != null)
        {
            if ((string?)xElement.Attribute("showGridLines") == "0")
            {
                sheet.ShowGridLines = false;
            }

            XElement xElement2 = xElement.Element(X + "pane");
            if (xElement2 != null)
            {
                string text = (string?)xElement2.Attribute("state");
                if (text == "frozen" || text == "frozenSplit")
                {
                    sheet.FrozenColumns = (int)xElement2.Attribute("xSplit").AsDouble().GetValueOrDefault();
                    sheet.FrozenRows = (int)xElement2.Attribute("ySplit").AsDouble().GetValueOrDefault();
                }
            }
        }

        foreach (XElement item in root.Element(X + "cols")?.Elements(X + "col") ?? Array.Empty<XElement>())
        {
            int num = (int)item.Attribute("min");
            int num2 = Math.Min((int)item.Attribute("max"), num + 300);
            if (!double.TryParse((string?)item.Attribute("width"), NumberStyles.Float, Inv, out var result))
            {
                continue;
            }

            string text = (string?)item.Attribute("hidden");
            bool flag = text == "1" || text == "true";
            for (int i = num; i <= num2; i++)
            {
                if (flag)
                {
                    sheet._hiddenCols.Add(i - 1);
                }

                if (flag)
                {
                    text = (string?)item.Attribute("customWidth");
                    if (!(text == "1") && !(text == "true"))
                    {
                        continue;
                    }
                }

                int num3 = (int)Math.Round(result * 7.0 + 5.0);
                if (num3 != sheet.DefaultColumnWidth && result > 0.0)
                {
                    sheet._colWidths[i - 1] = num3;
                }
            }
        }

        Dictionary<string, (string, CellAddress)> dictionary = new Dictionary<string, (string, CellAddress)>();
        foreach (XElement item2 in root.Element(X + "sheetData")?.Elements(X + "row") ?? Array.Empty<XElement>())
        {
            XAttribute xAttribute = item2.Attribute("r");
            if (xAttribute != null && double.TryParse((string?)item2.Attribute("ht"), NumberStyles.Float, Inv, out var result2))
            {
                string text = (string?)item2.Attribute("customHeight");
                if (text == "1" || text == "true")
                {
                    sheet._rowHeights[(int)xAttribute - 1] = (int)Math.Round(result2 / 0.75);
                }
            }

            XAttribute xAttribute2 = item2.Attribute("r");
            if (xAttribute2 != null)
            {
                string text = (string?)item2.Attribute("hidden");
                if (text == "1" || text == "true")
                {
                    sheet._hiddenRows.Add((int)xAttribute2 - 1);
                }
            }

            foreach (XElement item3 in item2.Elements(X + "c"))
            {
                XAttribute xAttribute3 = item3.Attribute("r");
                if (xAttribute3 == null || !CellAddress.TryParse(xAttribute3.Value, out var a))
                {
                    continue;
                }

                int num4 = (int.TryParse((string?)item3.Attribute("s"), out var result3) ? result3 : 0);
                string text2 = ((string?)item3.Attribute("t")) ?? "n";
                string text3 = (string?)item3.Element(X + "v");
                Cell cell = new Cell
                {
                    Style = ((num4 < styles.Count) ? styles[num4] : CellStyle.Default)
                };
                XElement xElement3 = item3.Element(X + "f");
                if (xElement3 != null)
                {
                    string text4 = xElement3.Value;
                    if ((string?)xElement3.Attribute("t") == "shared")
                    {
                        XAttribute xAttribute4 = xElement3.Attribute("si");
                        if (xAttribute4 != null)
                        {
                            (string, CellAddress) value;
                            if (text4.Length > 0)
                            {
                                dictionary[xAttribute4.Value] = (text4, a);
                            }
                            else if (dictionary.TryGetValue(xAttribute4.Value, out value))
                            {
                                text4 = FormulaParser.Offset(value.Item1, a.Row - value.Item2.Row, a.Col - value.Item2.Col);
                            }
                        }
                    }

                    if (text4.Length > 0)
                    {
                        cell._formula = text4;
                        cell.Tree = Worksheet.Parse(text4);
                    }
                }

                Cell cell2 = cell;
                if (1 == 0)
                {
                }

                object value2 = text2 switch
                {
                    "s" => (int.TryParse(text3, out var result4) && result4 < shared.Count) ? shared[result4] : "",
                    "inlineStr" => string.Concat(item3.Element(X + "is")?.Descendants(X + "t").Select((XElement x) => x.Value) ?? Array.Empty<string>()),
                    "str" => text3,
                    "b" => text3 == "1",
                    "e" => CellError.FromCode(text3 ?? "") ?? CellError.Value,
                    _ => double.TryParse(text3, NumberStyles.Float, Inv, out var result5) ? ((object)result5) : null,
                };
                if (1 == 0)
                {
                }

                cell2._value = value2;
                if (cell._formula != null || cell._value != null || (object)cell.Style != CellStyle.Default)
                {
                    sheet._cells[a] = cell;
                }
            }
        }
    }

    private static double? AsDouble(this XAttribute? a)
    {
        double result;
        return (a != null && double.TryParse(a.Value, NumberStyles.Float, Inv, out result)) ? result : 0.0;
    }

    public static string ToCsv(Worksheet sheet, char separator = ',')
    {
        CellRange usedRange = sheet.UsedRange;
        StringBuilder stringBuilder = new StringBuilder();
        for (int i = 0; i <= usedRange.Bottom; i++)
        {
            for (int j = 0; j <= usedRange.Right; j++)
            {
                if (j > 0)
                {
                    stringBuilder.Append(separator);
                }

                string text = sheet.GetText(new CellAddress(i, j));
                stringBuilder.Append((text.IndexOfAny(new char[4] { separator, '"', '\n', '\r' }) >= 0)
                    ? ("\"" + text.Replace("\"", "\"\"") + "\"")
                    : text);
            }

            stringBuilder.Append("\r\n");
        }

        return stringBuilder.ToString();
    }

    public static void LoadCsv(Worksheet sheet, string csv, char? separator = null)
    {
        string firstLine = csv.Split('\n')[0];
        char sep = separator ?? new char[3] { ',', ';', '\t' }.OrderByDescending((char ch) => firstLine.Count((char x) => x == ch)).First();
        List<List<string>> list = XSpreadsheet.ParseTsv(csv, sep);
        sheet.Workbook.BeginUpdate();
        for (int num = 0; num < list.Count; num++)
        {
            for (int num2 = 0; num2 < list[num].Count; num2++)
            {
                if (list[num][num2].Length > 0)
                {
                    sheet.SetInput(new CellAddress(num, num2), list[num][num2]);
                }
            }
        }

        sheet.Workbook.EndUpdate();
    }

    private static Dxf? DxfOf(ConditionalFormat f)
    {
        ConditionType type = f.Type;
        return (type == ConditionType.ColorScale2
            || type == ConditionType.ColorScale3
            || type == ConditionType.DataBar
            || (f.BackColor.IsEmpty && f.ForeColor.IsEmpty && !f.Bold.HasValue && !f.Italic.HasValue))
            ? null
            : new Dxf(f.BackColor, f.ForeColor, f.Bold, f.Italic);
    }

    private static List<Dxf> CollectDxfs(Workbook book)
    {
        List<Dxf> list = new List<Dxf>();
        foreach (Worksheet sheet in book.Sheets)
        {
            foreach (ConditionalFormat conditionalFormat in sheet.ConditionalFormats)
            {
                Dxf dxf = DxfOf(conditionalFormat);
                if ((object)dxf != null && !list.Contains(dxf))
                {
                    list.Add(dxf);
                }
            }
        }

        return list;
    }

    private static XElement? DxfsXml(List<Dxf> dxfs)
    {
        return (dxfs.Count == 0) ? null : new XElement(X + "dxfs", new XAttribute("count", dxfs.Count), dxfs.Select((Dxf d) =>
        {
            XName name = X + "dxf";
            object[] array = new object[2];
            object obj;
            if (d.Bold.HasValue || d.Italic.HasValue || !d.Fore.IsEmpty)
            {
                XName name2 = X + "font";
                object[] array2 = new object[3];
                bool? bold = d.Bold;
                array2[0] = ((!bold.HasValue)
                    ? null
                    : new XElement(content: (bold == true) ? null : new XAttribute("val", 0), name: X + "b"));
                bold = d.Italic;
                array2[1] = ((!bold.HasValue)
                    ? null
                    : new XElement(content: (bold == true) ? null : new XAttribute("val", 0), name: X + "i"));
                array2[2] = (d.Fore.IsEmpty ? null : new XElement(X + "color", new XAttribute("rgb", Argb(d.Fore))));
                obj = new XElement(name2, array2);
            }
            else
            {
                obj = null;
            }

            array[0] = obj;
            array[1] = (d.Back.IsEmpty
                ? null
                : new XElement(
                    X + "fill",
                    new XElement(X + "patternFill", new XElement(X + "bgColor", new XAttribute("rgb", Argb(d.Back))))));
            return new XElement(name, array);
        }));
    }

    private static string Quote(string sheet)
    {
        return sheet.All((char ch) => char.IsLetterOrDigit(ch) || ch == '_') ? sheet : ("'" + sheet.Replace("'", "''") + "'");
    }

    private static string AbsRange(CellRange r)
    {
        return r.IsSingle ? AbsCell(r.TopLeft) : (AbsCell(r.TopLeft) + ":" + AbsCell(new CellAddress(r.Bottom, r.Right)));
    }

    private static string AbsCell(CellAddress a)
    {
        return $"${CellAddress.ColumnName(a.Col)}${a.Row + 1}";
    }

    private static string Ref(CellRange r)
    {
        return r.IsSingle ? r.TopLeft.ToString() : r.ToString();
    }

    private static XElement? DefinedNamesXml(Workbook book)
    {
        List<XElement> list = new List<XElement>();
        for (int i = 0; i < book.Sheets.Count; i++)
        {
            CellRange? autoFilterRange = book.Sheets[i].AutoFilterRange;
            if (autoFilterRange.HasValue)
            {
                CellRange valueOrDefault = autoFilterRange.GetValueOrDefault();
                if (true)
                {
                    list.Add(new XElement(
                        X + "definedName",
                        new XAttribute("name", "_xlnm._FilterDatabase"),
                        new XAttribute("localSheetId", i),
                        new XAttribute("hidden", 1),
                        Quote(book.Sheets[i].Name) + "!" + AbsRange(valueOrDefault)));
                }
            }
        }

        foreach (DefinedName name in book.Names)
        {
            list.Add(new XElement(X + "definedName", new XAttribute("name", name.Name), name.RefersTo));
        }

        return (list.Count == 0) ? null : new XElement(X + "definedNames", list);
    }

    private static string OperatorName(ValidationOperator op)
    {
        if (1 == 0)
        {
        }

        string result = op switch
        {
            ValidationOperator.Between => "between",
            ValidationOperator.NotBetween => "notBetween",
            ValidationOperator.Equal => "equal",
            ValidationOperator.NotEqual => "notEqual",
            ValidationOperator.Greater => "greaterThan",
            ValidationOperator.Less => "lessThan",
            ValidationOperator.GreaterOrEqual => "greaterThanOrEqual",
            _ => "lessThanOrEqual",
        };
        if (1 == 0)
        {
        }

        return result;
    }

    private static ValidationOperator ParseOperator(string? s, ValidationOperator fallback)
    {
        if (1 == 0)
        {
        }

        ValidationOperator result = s switch
        {
            "between" => ValidationOperator.Between,
            "notBetween" => ValidationOperator.NotBetween,
            "equal" => ValidationOperator.Equal,
            "notEqual" => ValidationOperator.NotEqual,
            "greaterThan" => ValidationOperator.Greater,
            "lessThan" => ValidationOperator.Less,
            "greaterThanOrEqual" => ValidationOperator.GreaterOrEqual,
            "lessThanOrEqual" => ValidationOperator.LessOrEqual,
            _ => fallback,
        };
        if (1 == 0)
        {
        }

        return result;
    }

    private static string ToXlOperand(string v, bool date = false)
    {
        if (v.StartsWith('='))
        {
            return v.Substring(1);
        }

        if (double.TryParse(v, NumberStyles.Any, CultureInfo.CurrentCulture, out var result))
        {
            return result.ToString("R", Inv);
        }

        if (date && DateTime.TryParse(v, CultureInfo.CurrentCulture, DateTimeStyles.None, out var result2))
        {
            return result2.ToOADate().ToString("R", Inv);
        }

        return "\"" + v.Replace("\"", "\"\"") + "\"";
    }

    private static string FromXlOperand(string f)
    {
        f = f.Trim();
        if (double.TryParse(f, NumberStyles.Float, Inv, out var result))
        {
            return result.ToString(CultureInfo.CurrentCulture);
        }

        if (f.Length >= 2 && f[0] == '"')
        {
            string text = f;
            if (text[text.Length - 1] == '"')
            {
                string text2 = f;
                return text2.Substring(1, text2.Length - 1 - 1).Replace("\"\"", "\"");
            }
        }

        return "=" + f;
    }

    private static IEnumerable<XElement> FeatureXml(Worksheet s, List<Dxf> dxfs, bool comments)
    {
        CellRange? autoFilterRange = s.AutoFilterRange;
        CellRange fr = default;
        int num;
        if (autoFilterRange.HasValue)
        {
            fr = autoFilterRange.GetValueOrDefault();
            num = 1;
        }
        else
        {
            num = 0;
        }

        if (num != 0)
        {
            XElement af = new XElement(X + "autoFilter", new XAttribute("ref", Ref(fr)));
            foreach (var (col, values) in s.ColumnFilters.OrderBy((KeyValuePair<int, HashSet<string>> kv) => kv.Key))
            {
                af.Add(new XElement(X + "filterColumn", new XAttribute(
                    "colId",
                    col - fr.Left), new XElement(X + "filters", values.Contains("")
                    ? new XAttribute("blank", 1)
                    : null, from value in values
                                                                                                                                                                                     where value.Length > 0
                                                                                                                                                                                     select new XElement(
                                                                                                                                                                                         X + "filter",
                                                                                                                                                                                         new XAttribute(
                                                                                                                                                                                             "val",
                                                                                                                                                                                             value)))));
            }

            yield return af;
        }

        if (s.MergedRanges.Count > 0)
        {
            yield return new XElement(
                X + "mergeCells",
                new XAttribute("count", s.MergedRanges.Count),
                s.MergedRanges.Select((CellRange m) => new XElement(X + "mergeCell", new XAttribute("ref", m.ToString()))));
        }

        int n = s.ConditionalFormats.Count;
        for (int i = 0; i < n; i++)
        {
            ConditionalFormat f = s.ConditionalFormats[i];
            XElement rule = new XElement(X + "cfRule", new XAttribute("priority", n - i));
            Dxf d = DxfOf(f);
            if ((object)d != null)
            {
                rule.Add(new XAttribute("dxfId", dxfs.IndexOf(d)));
            }

            if (f.StopIfTrue)
            {
                rule.Add(new XAttribute("stopIfTrue", 1));
            }

            string tl = f.Range.TopLeft.ToString();
            switch (f.Type)
            {
                case ConditionType.CellValue:
                    {
                        rule.Add(
                            new XAttribute("type", "cellIs"),
                            new XAttribute("operator", OperatorName(f.Operator)),
                            new XElement(X + "formula", ToXlOperand(f.Value1)));
                        ValidationOperator validationOperator = f.Operator;
                        if (validationOperator == ValidationOperator.Between || validationOperator == ValidationOperator.NotBetween)
                        {
                            rule.Add(new XElement(X + "formula", ToXlOperand(f.Value2)));
                        }

                        break;
                    }

                case ConditionType.TextContains:
                    rule.Add(
                        new XAttribute("type", "containsText"),
                        new XAttribute("operator", "containsText"),
                        new XAttribute("text", f.Value1),
                        new XElement(X + "formula", $"NOT(ISERROR(SEARCH(\"{f.Value1.Replace("\"", "\"\"")}\",{tl})))"));
                    break;
                case ConditionType.Top:
                case ConditionType.Bottom:
                    rule.Add(
                        new XAttribute("type", "top10"),
                        new XAttribute("rank", f.Rank),
                        f.Percent ? new XAttribute("percent", 1) : null,
                        (f.Type == ConditionType.Bottom) ? new XAttribute("bottom", 1) : null);
                    break;
                case ConditionType.AboveAverage:
                    rule.Add(new XAttribute("type", "aboveAverage"));
                    break;
                case ConditionType.BelowAverage:
                    rule.Add(new XAttribute("type", "aboveAverage"), new XAttribute("aboveAverage", 0));
                    break;
                case ConditionType.Duplicate:
                    rule.Add(new XAttribute("type", "duplicateValues"));
                    break;
                case ConditionType.Unique:
                    rule.Add(new XAttribute("type", "uniqueValues"));
                    break;
                case ConditionType.Blanks:
                    rule.Add(new XAttribute("type", "containsBlanks"), new XElement(X + "formula", "LEN(TRIM(" + tl + "))=0"));
                    break;
                case ConditionType.Errors:
                    rule.Add(new XAttribute("type", "containsErrors"), new XElement(X + "formula", "ISERROR(" + tl + ")"));
                    break;
                case ConditionType.Formula:
                    rule.Add(new XAttribute("type", "expression"), new XElement(X + "formula", f.Value1.TrimStart('=')));
                    break;
                case ConditionType.ColorScale2:
                case ConditionType.ColorScale3:
                    {
                        bool three = f.Type == ConditionType.ColorScale3;
                        rule.Add(
                            new XAttribute("type", "colorScale"),
                            new XElement(
                                X + "colorScale",
                                new XElement(X + "cfvo", new XAttribute("type", "min")),
                                three ? new XElement(X + "cfvo", new XAttribute("type", "percentile"), new XAttribute("val", 50)) : null,
                                new XElement(X + "cfvo", new XAttribute("type", "max")),
                                new XElement(X + "color", new XAttribute("rgb", Argb(f.MinColor))),
                                three ? new XElement(X + "color", new XAttribute("rgb", Argb(f.MidColor))) : null,
                                new XElement(X + "color", new XAttribute("rgb", Argb(f.MaxColor)))));
                        break;
                    }

                case ConditionType.DataBar:
                    rule.Add(
                        new XAttribute("type", "dataBar"),
                        new XElement(
                            X + "dataBar",
                            new XElement(X + "cfvo", new XAttribute("type", "min")),
                            new XElement(X + "cfvo", new XAttribute("type", "max")),
                            new XElement(X + "color", new XAttribute("rgb", Argb(f.BarColor)))));
                    break;
            }

            yield return new XElement(X + "conditionalFormatting", new XAttribute("sqref", Ref(f.Range)), rule);
        }

        if (s.Validations.Count > 0)
        {
            XElement dvs = new XElement(X + "dataValidations", new XAttribute("count", s.Validations.Count));
            foreach (DataValidation v in s.Validations)
            {
                ValidationType type = v.Type;
                if (1 == 0)
                {
                }

                string text = type switch
                {
                    ValidationType.List => "list",
                    ValidationType.WholeNumber => "whole",
                    ValidationType.Decimal => "decimal",
                    ValidationType.Date => "date",
                    ValidationType.TextLength => "textLength",
                    ValidationType.Custom => "custom",
                    _ => "none",
                };
                if (1 == 0)
                {
                }

                string type2 = text;
                XElement dv = new XElement(X + "dataValidation", new XAttribute("type", type2));
                ValidationType type3 = v.Type;
                bool flag = (uint)(type3 - 2) <= 3u;
                bool ranged = flag;
                if (ranged && v.Operator != ValidationOperator.Between)
                {
                    dv.Add(new XAttribute("operator", OperatorName(v.Operator)));
                }

                if (v.AllowBlank)
                {
                    dv.Add(new XAttribute("allowBlank", 1));
                }

                if (v.Type == ValidationType.List && !v.ShowDropDown)
                {
                    dv.Add(new XAttribute("showDropDown", 1));
                }

                if (v.InputMessage.Length > 0)
                {
                    dv.Add(new XAttribute("showInputMessage", 1));
                }

                dv.Add(new XAttribute("showErrorMessage", 1));
                if (v.ErrorTitle.Length > 0)
                {
                    dv.Add(new XAttribute("errorTitle", v.ErrorTitle));
                }

                if (v.ErrorMessage.Length > 0)
                {
                    dv.Add(new XAttribute("error", v.ErrorMessage));
                }

                if (v.InputMessage.Length > 0)
                {
                    dv.Add(new XAttribute("prompt", v.InputMessage));
                }

                dv.Add(new XAttribute("sqref", Ref(v.Range)));
                if (v.Type == ValidationType.List)
                {
                    dv.Add(new XElement(
                        X + "formula1",
                        v.Value1.StartsWith('=')
                            ? v.Value1.Substring(1)
                            : ("\"" + string.Join(
                                ",",
                                v.Value1.Split(
                                    new char[2] { ',', ';' },
                                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) + "\"")));
                }
                else if (v.Type == ValidationType.Custom)
                {
                    dv.Add(new XElement(X + "formula1", v.Value1.TrimStart('=')));
                }
                else if (ranged)
                {
                    dv.Add(new XElement(X + "formula1", ToXlOperand(v.Value1, v.Type == ValidationType.Date)));
                    ValidationOperator validationOperator = v.Operator;
                    if (validationOperator == ValidationOperator.Between || validationOperator == ValidationOperator.NotBetween)
                    {
                        dv.Add(new XElement(X + "formula2", ToXlOperand(v.Value2, v.Type == ValidationType.Date)));
                    }
                }

                dvs.Add(dv);
            }

            yield return dvs;
        }

        if (comments)
        {
            yield return new XElement(X + "legacyDrawing", new XAttribute(R + "id", "rIdVml"));
        }
    }

    private static XDocument CommentsXml(Worksheet s)
    {
        return new XDocument(new XElement(X + "comments", new XElement(
            X + "authors",
            new XElement(X + "author", "XUI")), new XElement(X + "commentList", from kv in s.Notes
                                                                                                                                                          orderby kv.Key.Row, kv.Key.Col
                                                                                                                                                          select new XElement(
                                                                                                                                                              X + "comment",
                                                                                                                                                              new XAttribute(
                                                                                                                                                                  "ref",
                                                                                                                                                                  kv.Key.ToString()),
                                                                                                                                                              new XAttribute(
                                                                                                                                                                  "authorId",
                                                                                                                                                                  0),
                                                                                                                                                              new XElement(
                                                                                                                                                                  X + "text",
                                                                                                                                                                  new XElement(
                                                                                                                                                                      X + "t",
                                                                                                                                                                      new XAttribute(
                                                                                                                                                                          XNamespace.Xml + "space",
                                                                                                                                                                          "preserve"),
                                                                                                                                                                      kv.Value))))));
    }

    private static string VmlXml(Worksheet s, int sheetNo)
    {
        StringBuilder stringBuilder = new StringBuilder();
        stringBuilder.Append("<xml xmlns:v=\"urn:schemas-microsoft-com:vml\" xmlns:o=\"urn:schemas-microsoft-com:office:office\" xmlns:x=\"urn:schemas-microsoft-com:office:excel\">");
        StringBuilder stringBuilder2 = stringBuilder;
        StringBuilder stringBuilder3 = stringBuilder2;
        StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(75, 1, stringBuilder2);
        handler.AppendLiteral("<o:shapelayout v:ext=\"edit\"><o:idmap v:ext=\"edit\" data=\"");
        handler.AppendFormatted(sheetNo);
        handler.AppendLiteral("\"/></o:shapelayout>");
        stringBuilder3.Append(ref handler);
        stringBuilder.Append("<v:shapetype id=\"_x0000_t202\" coordsize=\"21600,21600\" o:spt=\"202\" path=\"m,l,21600r21600,l21600,xe\"><v:stroke joinstyle=\"miter\"/><v:path gradientshapeok=\"t\" o:connecttype=\"rect\"/></v:shapetype>");
        int num = sheetNo * 1024 + 1;
        foreach (var (cellAddress2, _) in from kv in s.Notes
                                          orderby kv.Key.Row, kv.Key.Col
                                          select kv)
        {
            stringBuilder2 = stringBuilder;
            StringBuilder stringBuilder4 = stringBuilder2;
            handler = new StringBuilder.AppendInterpolatedStringHandler(192, 1, stringBuilder2);
            handler.AppendLiteral("<v:shape id=\"_x0000_s");
            handler.AppendFormatted(num++);
            handler.AppendLiteral("\" type=\"#_x0000_t202\" style=\"position:absolute;margin-left:80pt;margin-top:2pt;width:120pt;height:60pt;z-index:1;visibility:hidden\" fillcolor=\"#ffffe1\" o:insetmode=\"auto\">");
            stringBuilder4.Append(ref handler);
            stringBuilder.Append("<v:fill color2=\"#ffffe1\"/><v:shadow on=\"t\" color=\"black\" obscured=\"t\"/><v:path o:connecttype=\"none\"/><v:textbox style=\"mso-direction-alt:auto\"><div style=\"text-align:left\"></div></v:textbox>");
            stringBuilder2 = stringBuilder;
            StringBuilder stringBuilder5 = stringBuilder2;
            handler = new StringBuilder.AppendInterpolatedStringHandler(191, 6, stringBuilder2);
            handler.AppendLiteral("<x:ClientData ObjectType=\"Note\"><x:MoveWithCells/><x:SizeWithCells/><x:Anchor>");
            handler.AppendFormatted(cellAddress2.Col + 1);
            handler.AppendLiteral(", 15, ");
            handler.AppendFormatted(cellAddress2.Row);
            handler.AppendLiteral(", 2, ");
            handler.AppendFormatted(cellAddress2.Col + 3);
            handler.AppendLiteral(", 15, ");
            handler.AppendFormatted(cellAddress2.Row + 4);
            handler.AppendLiteral(", 16</x:Anchor><x:AutoFill>False</x:AutoFill><x:Row>");
            handler.AppendFormatted(cellAddress2.Row);
            handler.AppendLiteral("</x:Row><x:Column>");
            handler.AppendFormatted(cellAddress2.Col);
            handler.AppendLiteral("</x:Column></x:ClientData>");
            stringBuilder5.Append(ref handler);
            stringBuilder.Append("</v:shape>");
        }

        stringBuilder.Append("</xml>");
        return stringBuilder.ToString();
    }

    private static List<Dxf> ReadDxfs(XDocument? doc)
    {
        List<Dxf> list = new List<Dxf>();
        foreach (XElement item in doc?.Root?.Element(X + "dxfs")?.Elements(X + "dxf") ?? Array.Empty<XElement>())
        {
            XElement xElement = item.Element(X + "font");
            XElement xElement2 = item.Element(X + "fill")?.Element(X + "patternFill");
            Color back = Col(xElement2?.Element(X + "bgColor"));
            if (back.IsEmpty)
            {
                back = Col(xElement2?.Element(X + "fgColor"));
            }

            list.Add(new Dxf(
                back,
                Col(xElement?.Element(X + "color")),
                Flag(xElement?.Element(X + "b")),
                Flag(xElement?.Element(X + "i"))));
        }

        return list;
        static Color Col(XElement? c)
        {
            XAttribute xAttribute = c?.Attribute("rgb");
            Color result;
            if (xAttribute == null || xAttribute.Value.Length < 6)
            {
                result = Color.Empty;
            }
            else
            {
                string value = xAttribute.Value;
                result = Color.FromArgb(255, Color.FromArgb(int.Parse(value.Substring(value.Length - 6), NumberStyles.HexNumber)));
            }

            return result;
        }

        static bool? Flag(XElement? e)
        {
            bool? result;
            if (e != null)
            {
                string text = (string?)e.Attribute("val");
                result = !(text == "0") && !(text == "false");
            }
            else
            {
                result = null;
            }

            return result;
        }
    }

    private static IEnumerable<CellRange> Sqref(string? s)
    {
        string[] array = (s ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (string part in array)
        {
            if (CellRange.TryParse(part, out var r))
            {
                yield return r;
            }
        }
    }

    private static void ReadFeatures(XElement root, Worksheet sheet, List<Dxf> dxfs)
    {
        foreach (XElement item2 in root.Element(X + "mergeCells")?.Elements(X + "mergeCell") ?? Array.Empty<XElement>())
        {
            if (CellRange.TryParse(((string?)item2.Attribute("ref")) ?? "", out var r) && !r.IsSingle)
            {
                sheet._merges.Add(r);
            }
        }

        XElement xElement = root.Element(X + "autoFilter");
        if (xElement != null && CellRange.TryParse(((string?)xElement.Attribute("ref")) ?? "", out var r2))
        {
            sheet._filterRange = r2;
            foreach (XElement item3 in xElement.Elements(X + "filterColumn"))
            {
                if (!int.TryParse((string?)item3.Attribute("colId"), out var result))
                {
                    continue;
                }

                XElement xElement2 = item3.Element(X + "filters");
                if (xElement2 != null)
                {
                    HashSet<string> hashSet = new HashSet<string>(from x in xElement2.Elements(X + "filter")
                                                                  select ((string?)x.Attribute("val")) ?? "", StringComparer.CurrentCultureIgnoreCase);
                    string text = (string?)xElement2.Attribute("blank");
                    if (text == "1" || text == "true")
                    {
                        hashSet.Add("");
                    }

                    sheet._filters[r2.Left + result] = hashSet;
                }
            }
        }

        List<(int, ConditionalFormat)> list = new List<(int, ConditionalFormat)>();
        foreach (XElement item4 in root.Elements(X + "conditionalFormatting"))
        {
            List<CellRange> list2 = Sqref((string?)item4.Attribute("sqref")).ToList();
            foreach (XElement item5 in item4.Elements(X + "cfRule"))
            {
                int item = (int.TryParse((string?)item5.Attribute("priority"), out var result2) ? result2 : 0);
                Dxf dxf = ((int.TryParse((string?)item5.Attribute("dxfId"), out var result3) && result3 < dxfs.Count)
                    ? dxfs[result3]
                    : null);
                List<string> list3 = (from x in item5.Elements(X + "formula")
                                      select x.Value).ToList();
                ConditionalFormat conditionalFormat = new ConditionalFormat();
                string text = (string?)item5.Attribute("stopIfTrue");
                conditionalFormat.StopIfTrue = text == "1" || text == "true";
                ConditionalFormat conditionalFormat2 = conditionalFormat;
                if (dxf != null)
                {
                    conditionalFormat2 = conditionalFormat2 with
                    {
                        BackColor = dxf.Back,
                        ForeColor = dxf.Fore,
                        Bold = dxf.Bold,
                        Italic = dxf.Italic
                    };
                }

                switch ((string?)item5.Attribute("type"))
                {
                    case "cellIs":
                        conditionalFormat2 = conditionalFormat2 with
                        {
                            Type = ConditionType.CellValue,
                            Operator = ParseOperator((string?)item5.Attribute("operator"), ValidationOperator.Equal),
                            Value1 = ((list3.Count > 0) ? FromXlOperand(list3[0]) : ""),
                            Value2 = ((list3.Count > 1) ? FromXlOperand(list3[1]) : "")
                        };
                        break;
                    case "containsText":
                        conditionalFormat2 = conditionalFormat2 with
                        {
                            Type = ConditionType.TextContains,
                            Value1 = (((string?)item5.Attribute("text")) ?? "")
                        };
                        break;
                    case "top10":
                        {
                            ConditionalFormat conditionalFormat4 = conditionalFormat2 with
                            {
                            };
                            text = (string?)item5.Attribute("bottom");
                            conditionalFormat4.Type = ((text == "1" || text == "true") ? ConditionType.Bottom : ConditionType.Top);
                            conditionalFormat4.Rank = (int.TryParse((string?)item5.Attribute("rank"), out var result4) ? result4 : 10);
                            text = (string?)item5.Attribute("percent");
                            conditionalFormat4.Percent = text == "1" || text == "true";
                            conditionalFormat2 = conditionalFormat4;
                            break;
                        }

                    case "aboveAverage":
                        {
                            ConditionalFormat conditionalFormat5 = conditionalFormat2 with
                            {
                            };
                            text = (string?)item5.Attribute("aboveAverage");
                            conditionalFormat5.Type = ((text == "0" || text == "false")
                                ? ConditionType.BelowAverage
                                : ConditionType.AboveAverage);
                            conditionalFormat2 = conditionalFormat5;
                            break;
                        }

                    case "duplicateValues":
                        conditionalFormat2 = conditionalFormat2 with
                        {
                            Type = ConditionType.Duplicate
                        };
                        break;
                    case "uniqueValues":
                        conditionalFormat2 = conditionalFormat2 with
                        {
                            Type = ConditionType.Unique
                        };
                        break;
                    case "containsBlanks":
                        conditionalFormat2 = conditionalFormat2 with
                        {
                            Type = ConditionType.Blanks
                        };
                        break;
                    case "containsErrors":
                        conditionalFormat2 = conditionalFormat2 with
                        {
                            Type = ConditionType.Errors
                        };
                        break;
                    case "expression":
                        conditionalFormat2 = conditionalFormat2 with
                        {
                            Type = ConditionType.Formula,
                            Value1 = ((list3.Count > 0) ? ("=" + list3[0]) : "")
                        };
                        break;
                    case "colorScale":
                        {
                            List<Color> list4 = item5.Element(X + "colorScale")?.Elements(X + "color")
                                .Select(Col)
                                .ToList() ?? new List<Color>();
                            if (list4.Count == 3)
                            {
                                conditionalFormat2 = conditionalFormat2 with
                                {
                                    Type = ConditionType.ColorScale3,
                                    MinColor = list4[0],
                                    MidColor = list4[1],
                                    MaxColor = list4[2]
                                };
                                break;
                            }

                            if (list4.Count == 2)
                            {
                                conditionalFormat2 = conditionalFormat2 with
                                {
                                    Type = ConditionType.ColorScale2,
                                    MinColor = list4[0],
                                    MaxColor = list4[1]
                                };
                                break;
                            }

                            continue;
                        }

                    case "dataBar":
                        {
                            string text2 = item5.Element(X + "dataBar")?.Element(X + "color")?.Attribute("rgb")?.Value;
                            conditionalFormat2 = conditionalFormat2 with
                            {
                                Type = ConditionType.DataBar
                            };
                            if (text2 != null && text2.Length >= 6)
                            {
                                ConditionalFormat conditionalFormat3 = conditionalFormat2 with
                                {
                                };
                                conditionalFormat3.BarColor = Color.FromArgb(
                                    255,
                                    Color.FromArgb(int.Parse(text2.Substring(text2.Length - 6), NumberStyles.HexNumber)));
                                conditionalFormat2 = conditionalFormat3;
                            }

                            break;
                        }

                    default:
                        continue;
                }

                foreach (CellRange item6 in list2)
                {
                    list.Add((item, conditionalFormat2 with
                    {
                        Range = item6
                    }));
                }
            }
        }

        sheet._formats.AddRange(list
            .OrderByDescending(((int Priority, ConditionalFormat F) x) => x.Priority)
            .Select(((int Priority, ConditionalFormat F) x) => x.F));
        foreach (XElement item7 in root.Element(X + "dataValidations")?.Elements(X + "dataValidation") ?? Array.Empty<XElement>())
        {
            string text3 = (string?)item7.Attribute("type");
            if (1 == 0)
            {
            }

            ValidationType validationType = text3 switch
            {
                "list" => ValidationType.List,
                "whole" => ValidationType.WholeNumber,
                "decimal" => ValidationType.Decimal,
                "date" => ValidationType.Date,
                "textLength" => ValidationType.TextLength,
                "custom" => ValidationType.Custom,
                _ => ValidationType.Any,
            };
            if (1 == 0)
            {
            }

            ValidationType validationType2 = validationType;
            string text4 = ((string?)item7.Element(X + "formula1")) ?? "";
            string text5 = ((string?)item7.Element(X + "formula2")) ?? "";
            if (1 == 0)
            {
            }

            string text7;
            string text;
            switch (validationType2)
            {
                case ValidationType.List:
                    if (text4.Length >= 2 && text4[0] == '"')
                    {
                        if (text4[text4.Length - 1] == '"')
                        {
                            string text6 = text4;
                            text7 = string.Join(", ", text6.Substring(1, text6.Length - 1 - 1).Split(','));
                            goto IL_0c6b;
                        }
                    }

                    text7 = "=" + text4;
                    goto IL_0c6b;
                case ValidationType.Custom:
                    text = "=" + text4;
                    break;
                case ValidationType.Any:
                    text = "";
                    break;
                default:
                    {
                        text = FromXlOperand(text4);
                        break;
                    }

                IL_0c6b:
                    text = text7;
                    break;
            }

            if (1 == 0)
            {
            }

            string value = text;
            DataValidation dataValidation = new DataValidation
            {
                Type = validationType2,
                Operator = ParseOperator((string?)item7.Attribute("operator"), ValidationOperator.Between),
                Value1 = value,
                Value2 = ((text5.Length > 0) ? FromXlOperand(text5) : "")
            };
            text = (string?)item7.Attribute("allowBlank");
            dataValidation.AllowBlank = text == "1" || text == "true";
            text = (string?)item7.Attribute("showDropDown");
            dataValidation.ShowDropDown = !(text == "1") && !(text == "true");
            dataValidation.ErrorTitle = ((string?)item7.Attribute("errorTitle")) ?? "";
            dataValidation.ErrorMessage = ((string?)item7.Attribute("error")) ?? "";
            dataValidation.InputMessage = ((string?)item7.Attribute("prompt")) ?? "";
            DataValidation dataValidation2 = dataValidation;
            foreach (CellRange item8 in Sqref((string?)item7.Attribute("sqref")))
            {
                sheet._validations.Add(dataValidation2 with
                {
                    Range = item8
                });
            }
        }

        static Color Col(XElement c)
        {
            XAttribute xAttribute = c.Attribute("rgb");
            Color result5;
            if (xAttribute == null || xAttribute.Value.Length < 6)
            {
                result5 = Color.Gray;
            }
            else
            {
                string value2 = xAttribute.Value;
                result5 = Color.FromArgb(255, Color.FromArgb(int.Parse(value2.Substring(value2.Length - 6), NumberStyles.HexNumber)));
            }

            return result5;
        }
    }

    private static void ReadComments(XDocument doc, Worksheet sheet)
    {
        List<string> list = doc.Root?.Element(X + "authors")?.Elements(X + "author")
            .Select((XElement xElement) => xElement.Value)
            .ToList() ?? new List<string>();
        foreach (XElement item in doc.Root?.Element(X + "commentList")?.Elements(X + "comment") ?? Array.Empty<XElement>())
        {
            if (CellAddress.TryParse(((string?)item.Attribute("ref")) ?? "", out var a))
            {
                string text = string.Concat(item.Element(X + "text")?.Descendants(X + "t").Select((XElement t) => t.Value) ?? Array.Empty<string>());
                int num = (int.TryParse((string?)item.Attribute("authorId"), out var result) ? result : (-1));
                if (num >= 0 && num < list.Count && text.StartsWith(list[num] + ":"))
                {
                    text = text.Substring(list[num].Length + 1).TrimStart(new char[2] { '\r', '\n' });
                }

                text = text.Replace("\r\n", "\n").Trim();
                if (text.Length > 0)
                {
                    sheet._notes[a] = text;
                }
            }
        }
    }

    private static string RelsPathFor(string part)
    {
        int num = part.LastIndexOf('/');
        return part.Substring(0, num + 1) + "_rels/" + part.Substring(num + 1) + ".rels";
    }

    private static string ResolveTarget(string part, string target)
    {
        if (target.StartsWith('/'))
        {
            return target.TrimStart('/');
        }

        List<string> list = part.Split('/').SkipLast(1).ToList();
        string[] array = target.Split('/');
        foreach (string text in array)
        {
            if (text == "..")
            {
                if (list.Count > 0)
                {
                    list.RemoveAt(list.Count - 1);
                }
            }
            else if (text != ".")
            {
                list.Add(text);
            }
        }

        return string.Join("/", list);
    }
}
