using System.Drawing.Imaging;
using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Pdf;

internal sealed partial class PdfStructure
{
    private readonly PdfFile _file;

    private readonly List<PdfDict> _pages;

    private readonly List<PdfRef?> _pageRefs;

    private readonly Dictionary<int, PdfPageText> _text = new Dictionary<int, PdfPageText>();

    private readonly object _lock = new object();

    internal PdfFile File => _file;

    public int PageCount => _pages.Count;

    private static (double X, double Y) ToUser(PageGeometry g, PointF d)
    {
        double num = 1.3333333333333333;
        double num2 = g.W * num;
        double num3 = g.H * num;
        int rotate = g.Rotate;
        if (1 == 0)
        {
        }

        (double, double) tuple = rotate switch
        {
            90 => (d.Y, num3 - (double)d.X),
            180 => (num2 - (double)d.X, num3 - (double)d.Y),
            270 => (num2 - (double)d.Y, d.X),
            _ => (d.X, d.Y),
        };
        if (1 == 0)
        {
        }

        var (num4, num5) = tuple;
        return (X: num4 / num + g.X0, Y: g.Y0 + g.H - num5 / num);
    }

    private static double[] ToUserRect(PageGeometry g, RectangleF r)
    {
        (double, double) tuple = ToUser(g, new PointF(r.Left, r.Top));
        (double, double) tuple2 = ToUser(g, new PointF(r.Right, r.Bottom));
        return new double[4]
        {
            Math.Min(tuple.Item1, tuple2.Item1),
            Math.Min(tuple.Item2, tuple2.Item2),
            Math.Max(tuple.Item1, tuple2.Item1),
            Math.Max(tuple.Item2, tuple2.Item2)
        };
    }

    internal PdfRef? PageRef(int page)
    {
        return (page >= 0 && page < _pageRefs.Count) ? _pageRefs[page] : null;
    }

    public List<PdfAnnotation> Annotations(int page)
    {
        List<PdfAnnotation> list = new List<PdfAnnotation>();
        if (page < 0 || page >= _pages.Count || !(_file.Get(_pages[page], "Annots") is List<object> list2))
        {
            return list;
        }

        PageGeometry geo = Geometry(page);
        foreach (object item in list2)
        {
            if (!(_file.Resolve(item) is PdfDict d))
            {
                continue;
            }

            string text = (_file.Get(d, "Subtype") as PdfName)?.Value ?? "";
            if (!(text == "Popup") && ((int)PdfFile.Num(_file.Get(d, "F")) & 2) == 0)
            {
                try
                {
                    list.Add(ReadAnnotation(d, text, page, geo, item as PdfRef));
                }
                catch (Exception ex) when ((ex is FormatException
                    || ex is InvalidCastException
                    || ex is IndexOutOfRangeException
                    || ex is ArgumentException)
                    ? true
                    : false)
                {
                }
            }
        }

        return list;
    }

    private double[] Numbers(PdfDict d, string key)
    {
        return (_file.Get(d, key) is List<object> source)
            ? source.Select((object x) => PdfFile.Num(_file.Resolve(x))).ToArray()
            : Array.Empty<double>();
    }

    private PdfAnnotation ReadAnnotation(PdfDict d, string subtype, int page, PageGeometry geo, PdfRef? r)
    {
        double[] array = Numbers(d, "Rect");
        RectangleF bounds = ((array.Length >= 4)
            ? ToDisplay(
                geo,
                Math.Min(array[0], array[2]),
                Math.Min(array[1], array[3]),
                Math.Max(array[0], array[2]),
                Math.Max(array[1], array[3]))
            : RectangleF.Empty);
        List<RectangleF> list = new List<RectangleF>();
        double[] array2 = Numbers(d, "QuadPoints");
        for (int i = 0; i + 7 < array2.Length; i += 8)
        {
            double x = Math.Min(Math.Min(array2[i], array2[i + 2]), Math.Min(array2[i + 4], array2[i + 6]));
            double x2 = Math.Max(Math.Max(array2[i], array2[i + 2]), Math.Max(array2[i + 4], array2[i + 6]));
            double y = Math.Min(Math.Min(array2[i + 1], array2[i + 3]), Math.Min(array2[i + 5], array2[i + 7]));
            double y2 = Math.Max(Math.Max(array2[i + 1], array2[i + 3]), Math.Max(array2[i + 5], array2[i + 7]));
            list.Add(ToDisplay(geo, x, y, x2, y2));
        }

        List<IReadOnlyList<PointF>> list2 = new List<IReadOnlyList<PointF>>();
        if (_file.Get(d, "InkList") is List<object> list3)
        {
            foreach (object item in list3)
            {
                if (_file.Resolve(item) is List<object> source)
                {
                    double[] array3 = source.Select((object o) => PdfFile.Num(_file.Resolve(o))).ToArray();
                    List<PointF> list4 = new List<PointF>();
                    for (int num = 0; num + 1 < array3.Length; num += 2)
                    {
                        list4.Add(ToDisplay(geo, array3[num], array3[num + 1]));
                    }

                    list2.Add(list4);
                }
            }
        }

        double[] array4 = Numbers(d, "L");
        if (array4.Length >= 4)
        {
            list2.Add(new PointF[2]
            {
                ToDisplay(geo, array4[0], array4[1]),
                ToDisplay(geo, array4[2], array4[3])
            });
        }

        float num2 = 1f;
        PdfDict pdfDict = _file.Dict(d, "BS");
        if (pdfDict != null && pdfDict.ContainsKey("W"))
        {
            num2 = (float)PdfFile.Num(_file.Get(pdfDict, "W"));
        }
        else
        {
            double[] array5 = Numbers(d, "Border");
            if (array5 != null && array5.Length >= 3)
            {
                num2 = (float)array5[2];
            }
        }

        string text = PdfFile.TextString(_file.Get(d, "DA"));
        float fontSize = 12f;
        Match match = Regex.Match(text, "([\\d.]+)\\s+Tf");
        if (match.Success
            && float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            && result > 0f)
        {
            fontSize = result;
        }

        PdfAnnotationKind pdfAnnotationKind = PdfAnnotation.KindOf(subtype);
        Color? color = ColorOf(Numbers(d, "C"));
        if (pdfAnnotationKind == PdfAnnotationKind.FreeText && !color.HasValue)
        {
            color = ColorFromDA(text);
        }

        return new PdfAnnotation
        {
            Kind = pdfAnnotationKind,
            Subtype = subtype,
            Page = page,
            Bounds = bounds,
            Ref = r,
            Color = (color ?? ((pdfAnnotationKind == PdfAnnotationKind.FreeText) ? Color.Black : Color.FromArgb(255, 230, 0))),
            Opacity = (d.ContainsKey("CA") ? ((float)PdfFile.Num(_file.Get(d, "CA"))) : 1f),
            Contents = PdfFile.TextString(_file.Get(d, "Contents")),
            Author = PdfFile.TextString(_file.Get(d, "T")),
            Modified = ParseDate(PdfFile.TextString(_file.Get(d, "M"))),
            LineWidth = num2 * 96f / 72f,
            FontSize = fontSize,
            Quads = list,
            Paths = list2,
            Label = ((pdfAnnotationKind == PdfAnnotationKind.Stamp) ? StampLabelOf(d) : ""),
            Created = ParseDate(PdfFile.TextString(_file.Get(d, "CreationDate")))
        };
    }

    private string StampLabelOf(PdfDict d)
    {
        string text = PdfFile.TextString(_file.Get(d, "Subj"));
        if (text.Length > 0)
        {
            return text;
        }

        string input = (_file.Get(d, "Name") as PdfName)?.Value ?? "";
        return Regex.Replace(input, "(?<=[a-z])(?=[A-Z])", " ").ToUpperInvariant();
    }

    private static Color? ColorOf(double[] c)
    {
        int num = c.Length;
        if (1 == 0)
        {
        }

        Color? result = num switch
        {
            1 => (Color?)Rgb(c[0], c[0], c[0]),
            3 => Rgb(c[0], c[1], c[2]),
            4 => Rgb((1.0 - c[0]) * (1.0 - c[3]), (1.0 - c[1]) * (1.0 - c[3]), (1.0 - c[2]) * (1.0 - c[3])),
            _ => null,
        };
        if (1 == 0)
        {
        }

        return result;
    }

    private static Color Rgb(double r, double g, double b)
    {
        return Color.FromArgb(
            (int)Math.Round(Math.Clamp(r, 0.0, 1.0) * 255.0),
            (int)Math.Round(Math.Clamp(g, 0.0, 1.0) * 255.0),
            (int)Math.Round(Math.Clamp(b, 0.0, 1.0) * 255.0));
    }

    private static Color? ColorFromDA(string da)
    {
        Match match = Regex.Match(da, "([\\d.]+)\\s+([\\d.]+)\\s+([\\d.]+)\\s+rg");
        if (match.Success)
        {
            return Rgb(D(match.Groups[1].Value), D(match.Groups[2].Value), D(match.Groups[3].Value));
        }

        match = Regex.Match(da, "([\\d.]+)\\s+g\\b");
        return match.Success
            ? new Color?(Rgb(D(match.Groups[1].Value), D(match.Groups[1].Value), D(match.Groups[1].Value)))
            : ((Color?)null);
        static double D(string s)
        {
            double result;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out result) ? result : 0.0;
        }
    }

    internal static DateTime? ParseDate(string s)
    {
        if (s.StartsWith("D:", StringComparison.Ordinal))
        {
            s = s.Substring(2);
        }

        string text = new string(s.TakeWhile(char.IsDigit).ToArray());
        if (text.Length < 4)
        {
            return null;
        }

        text = text.PadRight(14, '0').Substring(0, 14);
        if (text.Substring(4, 2) == "00")
        {
            text = text.Substring(0, 4) + "01" + text.Substring(6);
        }

        if (text.Substring(6, 2) == "00")
        {
            text = text.Substring(0, 6) + "01" + text.Substring(8);
        }

        DateTime result;
        return DateTime.TryParseExact(text, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out result)
            ? new DateTime?(result)
            : ((DateTime?)null);
    }

    public PdfAnnotation AddAnnotation(PdfUpdate u, PdfAnnotation a)
    {
        PdfRef pageRef = PageRef(a.Page) ?? throw new InvalidOperationException("This page can't be annotated.");
        a = a with
        {
            Modified = (a.Modified ?? DateTime.Now)
        };
        PdfDict obj = BuildAnnotation(u, a, null, pageRef);
        PdfRef r = u.Add(obj);
        EditAnnots(u, a.Page, (List<object?> list) =>
        {
            list.Add(r);
        });
        return a with
        {
            Ref = r,
            Subtype = PdfAnnotation.SubtypeOf(a.Kind)
        };
    }

    public PdfAnnotation UpdateAnnotation(PdfUpdate u, PdfAnnotation a)
    {
        if (a.Ref == null)
        {
            throw new ArgumentException("The annotation isn't part of the document.", "a");
        }

        if (!(u.Current(a.Ref) is PdfDict old))
        {
            throw new ArgumentException("The annotation no longer exists.", "a");
        }

        a = a with
        {
            Modified = DateTime.Now
        };
        u.Set(a.Ref, BuildAnnotation(u, a, old, PageRef(a.Page)));
        return a;
    }

    public void RemoveAnnotation(PdfUpdate u, PdfAnnotation a)
    {
        if (a.Ref == null)
        {
            return;
        }

        PdfRef popup = ((u.Current(a.Ref) is PdfDict pdfDict && pdfDict.TryGetValue("Popup", out object value)) ? (value as PdfRef) : null);
        EditAnnots(u, a.Page, (List<object?> list) =>
        {
            list.RemoveAll((object? x) => x is PdfRef pdfRef && (pdfRef.Num == a.Ref.Num || (popup != null && pdfRef.Num == popup.Num)));
        });
    }

    private void EditAnnots(PdfUpdate u, int page, Action<List<object?>> edit)
    {
        PdfRef pdfRef = PageRef(page) ?? throw new InvalidOperationException("This page can't be annotated.");
        if (!(u.Current(pdfRef) is PdfDict pdfDict))
        {
            throw new InvalidOperationException("Page not found.");
        }

        if (pdfDict.TryGetValue("Annots", out object value) && value is PdfRef pdfRef2 && u.Current(pdfRef2) is List<object> collection)
        {
            List<object> obj = new List<object>(collection);
            edit(obj);
            u.Set(pdfRef2, obj);
            return;
        }

        List<object> list = ((u.Current(pdfDict.TryGetValue("Annots", out object value2) ? value2 : null) is List<object> collection2)
            ? new List<object>(collection2)
            : new List<object>());
        edit(list);
        PdfDict pdfDict2 = new PdfDict();
        foreach (KeyValuePair<string, object> item in pdfDict)
        {
            pdfDict2[item.Key] = item.Value;
        }

        pdfDict2["Annots"] = list;
        u.Set(pdfRef, pdfDict2);
    }

    private PdfDict BuildAnnotation(PdfUpdate u, PdfAnnotation a, PdfDict? old, PdfRef? pageRef)
    {
        PageGeometry g = Geometry(a.Page);
        PdfDict pdfDict = new PdfDict();
        if (old != null)
        {
            foreach (KeyValuePair<string, object> item7 in old)
            {
                pdfDict[item7.Key] = item7.Value;
            }
        }

        pdfDict["Type"] = new PdfName("Annot");
        pdfDict["Subtype"] = new PdfName(PdfAnnotation.SubtypeOf(a.Kind));
        if (pageRef != null)
        {
            pdfDict["P"] = pageRef;
        }

        if (!pdfDict.ContainsKey("NM"))
        {
            pdfDict["NM"] = PdfUpdate.Text("X-" + Guid.NewGuid().ToString("N"));
        }

        pdfDict["F"] = 4L;
        pdfDict["C"] = PdfUpdate.Nums((double)(int)a.Color.R / 255.0, (double)(int)a.Color.G / 255.0, (double)(int)a.Color.B / 255.0);
        if (a.Opacity < 1f)
        {
            pdfDict["CA"] = Math.Round(a.Opacity, 3);
        }
        else
        {
            pdfDict.Remove("CA");
        }

        pdfDict["Contents"] = PdfUpdate.Text(a.Contents);
        if (a.Author.Length > 0)
        {
            pdfDict["T"] = PdfUpdate.Text(a.Author);
        }

        pdfDict["M"] = PdfUpdate.Date(a.Modified ?? DateTime.Now);
        if (!pdfDict.ContainsKey("CreationDate"))
        {
            pdfDict["CreationDate"] = pdfDict["M"];
        }

        double num = (double)a.LineWidth * 0.75;
        StringBuilder stringBuilder = new StringBuilder();
        PdfDict pdfDict2 = null;
        double[] array;
        string text;
        bool flag;
        int num2;
        bool flag2;
        double num21;
        double num22;
        Bitmap image;
        double num23;
        double num24;
        string text3;
        double num25;
        double num26;
        StringBuilder stringBuilder15;
        StringBuilder stringBuilder16;
        double v;
        StringBuilder stringBuilder17;
        StringBuilder stringBuilder2;
        StringBuilder.AppendInterpolatedStringHandler handler;
        switch (a.Kind)
        {
            case PdfAnnotationKind.Highlight:
            case PdfAnnotationKind.Underline:
            case PdfAnnotationKind.StrikeOut:
            case PdfAnnotationKind.Squiggly:
                {
                    IReadOnlyList<RectangleF> readOnlyList3;
                    if (a.Quads.Count <= 0)
                    {
                        IReadOnlyList<RectangleF> readOnlyList2 = (new RectangleF[] { a.Bounds });
                        readOnlyList3 = readOnlyList2;
                    }
                    else
                    {
                        readOnlyList3 = a.Quads;
                    }

                    IReadOnlyList<RectangleF> readOnlyList4 = readOnlyList3;
                    List<double> list3 = new List<double>();
                    foreach (RectangleF item8 in readOnlyList4)
                    {
                        PointF[] array2 = new PointF[4]
                        {
                    new PointF(item8.Left, item8.Top),
                    new PointF(item8.Right, item8.Top),
                    new PointF(item8.Left, item8.Bottom),
                    new PointF(item8.Right, item8.Bottom)
                        };
                        foreach (PointF d in array2)
                        {
                            var (item5, item6) = ToUser(g, d);
                            list3.Add(item5);
                            list3.Add(item6);
                        }
                    }

                    pdfDict["QuadPoints"] = PdfUpdate.Nums(list3.ToArray());
                    RectangleF rect2 = readOnlyList4.Aggregate(RectangleF.Union);
                    array = ToUserRect(g, RectangleF.Inflate(rect2, 2f, 2f));
                    if (a.Kind == PdfAnnotationKind.Highlight)
                    {
                        double num14 = a.Opacity;
                        pdfDict2 = new PdfDict
                        {
                            ["ExtGState"] = new PdfDict
                            {
                                ["GS0"] = new PdfDict
                                {
                                    ["BM"] = new PdfName("Multiply"),
                                    ["CA"] = num14,
                                    ["ca"] = num14
                                }
                            }
                        };
                        stringBuilder.Append("/GS0 gs ").Append(Rgb(a.Color)).Append(" rg\n");
                        foreach (RectangleF item9 in readOnlyList4)
                        {
                            stringBuilder2 = stringBuilder;
                            StringBuilder stringBuilder12 = stringBuilder2;
                            handler = new StringBuilder.AppendInterpolatedStringHandler(16, 4, stringBuilder2);
                            handler.AppendFormatted(P(new PointF(item9.Left, item9.Top)));
                            handler.AppendLiteral(" m ");
                            handler.AppendFormatted(P(new PointF(item9.Right, item9.Top)));
                            handler.AppendLiteral(" l ");
                            handler.AppendFormatted(P(new PointF(item9.Right, item9.Bottom)));
                            handler.AppendLiteral(" l ");
                            handler.AppendFormatted(P(new PointF(item9.Left, item9.Bottom)));
                            handler.AppendLiteral(" l h f\n");
                            stringBuilder12.Append(ref handler);
                        }

                        break;
                    }

                    if (a.Opacity < 1f)
                    {
                        pdfDict2 = new PdfDict { ["ExtGState"] = new PdfDict { ["GS0"] = new PdfDict { ["CA"] = (double)a.Opacity } } };
                        stringBuilder.Append("/GS0 gs ");
                    }

                    stringBuilder.Append(Rgb(a.Color)).Append(" RG\n");
                    foreach (RectangleF item10 in readOnlyList4)
                    {
                        float num15 = Math.Max(1f, item10.Height / 14f);
                        stringBuilder.Append(PdfContent.N((double)num15 * 0.75)).Append(" w ");
                        if (a.Kind == PdfAnnotationKind.Squiggly)
                        {
                            float num16 = Math.Max(2f, item10.Height / 6f);
                            float num17 = item10.Bottom - num15 / 2f;
                            float num18 = num16 * 0.8f;
                            stringBuilder.Append(P(new PointF(item10.Left, num17))).Append(" m ");
                            int num19 = 0;
                            float num20 = item10.Left + num16;
                            while (num20 <= item10.Right + 0.01f)
                            {
                                stringBuilder.Append(P(new PointF(num20, (num19 % 2 == 0) ? (num17 - num18) : num17))).Append(" l ");
                                num20 += num16;
                                num19++;
                            }

                            stringBuilder.Append("S\n");
                        }
                        else
                        {
                            float y = ((a.Kind == PdfAnnotationKind.Underline)
                                ? (item10.Bottom - num15 / 2f)
                                : (item10.Top + item10.Height * 0.55f));
                            stringBuilder2 = stringBuilder;
                            StringBuilder stringBuilder13 = stringBuilder2;
                            handler = new StringBuilder.AppendInterpolatedStringHandler(8, 2, stringBuilder2);
                            handler.AppendFormatted(P(new PointF(item10.Left, y)));
                            handler.AppendLiteral(" m ");
                            handler.AppendFormatted(P(new PointF(item10.Right, y)));
                            handler.AppendLiteral(" l S\n");
                            stringBuilder13.Append(ref handler);
                        }
                    }

                    break;
                }

            case PdfAnnotationKind.Ink:
            case PdfAnnotationKind.Line:
                {
                    List<IReadOnlyList<PointF>> list = a.Paths
                        .Where((IReadOnlyList<PointF> readOnlyList5) => readOnlyList5.Count > 0)
                        .ToList();
                    List<PointF> list2 = list.SelectMany((IReadOnlyList<PointF> result) => result).ToList();
                    if (list2.Count == 0)
                    {
                        throw new ArgumentException("An ink annotation needs at least one point.", "a");
                    }

                    RectangleF rect = RectangleF.FromLTRB(
                        list2.Min((PointF pointF4) => pointF4.X),
                        list2.Min((PointF pointF4) => pointF4.Y),
                        list2.Max((PointF pointF4) => pointF4.X),
                        list2.Max((PointF pointF4) => pointF4.Y));
                    array = ToUserRect(g, RectangleF.Inflate(rect, a.LineWidth + 2f, a.LineWidth + 2f));
                    if (a.Kind == PdfAnnotationKind.Ink)
                    {
                        pdfDict["InkList"] = ((IEnumerable<IReadOnlyList<PointF>>)list).Select((Func<IReadOnlyList<PointF>, object>)((IReadOnlyList<PointF> source) => PdfUpdate.Nums(source.SelectMany((PointF pt) =>
                        {
                            var (num40, num41) = ToUser(g, pt);
                            return new double[2] { num40, num41 };
                        }).ToArray()))).ToList();
                    }
                    else
                    {
                        (double X, double Y) tuple = ToUser(g, list[0][0]);
                        double item = tuple.X;
                        double item2 = tuple.Y;
                        PageGeometry g2 = g;
                        IReadOnlyList<PointF> readOnlyList = list[0];
                        (double X, double Y) tuple2 = ToUser(g2, readOnlyList[readOnlyList.Count - 1]);
                        double item3 = tuple2.X;
                        double item4 = tuple2.Y;
                        pdfDict["L"] = PdfUpdate.Nums(item, item2, item3, item4);
                    }

                    pdfDict["BS"] = new PdfDict { ["W"] = Math.Round(num, 3) };
                    if (a.Opacity < 1f)
                    {
                        pdfDict2 = new PdfDict { ["ExtGState"] = new PdfDict { ["GS0"] = new PdfDict { ["CA"] = (double)a.Opacity } } };
                        stringBuilder.Append("/GS0 gs ");
                    }

                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder10 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(15, 2, stringBuilder2);
                    handler.AppendFormatted(Rgb(a.Color));
                    handler.AppendLiteral(" RG ");
                    handler.AppendFormatted(PdfContent.N(num));
                    handler.AppendLiteral(" w 1 J 1 j\n");
                    stringBuilder10.Append(ref handler);
                    foreach (IReadOnlyList<PointF> item11 in list)
                    {
                        stringBuilder.Append(P(item11[0])).Append(" m ");
                        if (item11.Count == 1)
                        {
                            stringBuilder.Append(P(new PointF(item11[0].X + 0.01f, item11[0].Y))).Append(" l ");
                        }
                        else if (item11.Count == 2)
                        {
                            stringBuilder.Append(P(item11[1])).Append(" l ");
                        }
                        else
                        {
                            for (int num12 = 1; num12 < item11.Count - 1; num12++)
                            {
                                PointF pointF = item11[num12];
                                PointF pointF2 = ((num12 == 1) ? item11[0] : Mid(item11[num12 - 1], pointF));
                                PointF pointF3;
                                if (num12 != item11.Count - 2)
                                {
                                    pointF3 = Mid(pointF, item11[num12 + 1]);
                                }
                                else
                                {
                                    pointF3 = item11[item11.Count - 1];
                                }

                                PointF p = pointF3;
                                PointF p2 = new PointF(
                                    pointF2.X + (pointF.X - pointF2.X) * 2f / 3f,
                                    pointF2.Y + (pointF.Y - pointF2.Y) * 2f / 3f);
                                PointF p3 = new PointF(p.X + (pointF.X - p.X) * 2f / 3f, p.Y + (pointF.Y - p.Y) * 2f / 3f);
                                stringBuilder2 = stringBuilder;
                                StringBuilder stringBuilder11 = stringBuilder2;
                                handler = new StringBuilder.AppendInterpolatedStringHandler(5, 3, stringBuilder2);
                                handler.AppendFormatted(P(p2));
                                handler.AppendLiteral(" ");
                                handler.AppendFormatted(P(p3));
                                handler.AppendLiteral(" ");
                                handler.AppendFormatted(P(p));
                                handler.AppendLiteral(" c ");
                                stringBuilder11.Append(ref handler);
                            }
                        }

                        stringBuilder.Append("S\n");
                    }

                    break;
                }

            case PdfAnnotationKind.Rectangle:
            case PdfAnnotationKind.Ellipse:
                {
                    array = ToUserRect(g, a.Bounds);
                    pdfDict["BS"] = new PdfDict { ["W"] = Math.Round(num, 3) };
                    if (a.Opacity < 1f)
                    {
                        pdfDict2 = new PdfDict { ["ExtGState"] = new PdfDict { ["GS0"] = new PdfDict { ["CA"] = (double)a.Opacity } } };
                        stringBuilder.Append("/GS0 gs ");
                    }

                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder3 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(7, 2, stringBuilder2);
                    handler.AppendFormatted(Rgb(a.Color));
                    handler.AppendLiteral(" RG ");
                    handler.AppendFormatted(PdfContent.N(num));
                    handler.AppendLiteral(" w\n");
                    stringBuilder3.Append(ref handler);
                    double num3 = array[0] + num / 2.0;
                    double num4 = array[1] + num / 2.0;
                    double num5 = array[2] - num / 2.0;
                    double num6 = array[3] - num / 2.0;
                    if (a.Kind == PdfAnnotationKind.Rectangle)
                    {
                        stringBuilder2 = stringBuilder;
                        StringBuilder stringBuilder4 = stringBuilder2;
                        handler = new StringBuilder.AppendInterpolatedStringHandler(9, 4, stringBuilder2);
                        handler.AppendFormatted(PdfContent.N(num3));
                        handler.AppendLiteral(" ");
                        handler.AppendFormatted(PdfContent.N(num4));
                        handler.AppendLiteral(" ");
                        handler.AppendFormatted(PdfContent.N(num5 - num3));
                        handler.AppendLiteral(" ");
                        handler.AppendFormatted(PdfContent.N(num6 - num4));
                        handler.AppendLiteral(" re S\n");
                        stringBuilder4.Append(ref handler);
                        break;
                    }

                    double num7 = (num3 + num5) / 2.0;
                    double num8 = (num4 + num6) / 2.0;
                    double num9 = (num5 - num3) / 2.0;
                    double num10 = (num6 - num4) / 2.0;
                    double num11 = 0.5523;
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder5 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(4, 2, stringBuilder2);
                    handler.AppendFormatted(PdfContent.N(num7 + num9));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8));
                    handler.AppendLiteral(" m ");
                    stringBuilder5.Append(ref handler);
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder6 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(8, 6, stringBuilder2);
                    handler.AppendFormatted(PdfContent.N(num7 + num9));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 + num10 * num11));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num7 + num9 * num11));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 + num10));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num7));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 + num10));
                    handler.AppendLiteral(" c ");
                    stringBuilder6.Append(ref handler);
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder7 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(8, 6, stringBuilder2);
                    handler.AppendFormatted(PdfContent.N(num7 - num9 * num11));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 + num10));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num7 - num9));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 + num10 * num11));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num7 - num9));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8));
                    handler.AppendLiteral(" c ");
                    stringBuilder7.Append(ref handler);
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder8 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(8, 6, stringBuilder2);
                    handler.AppendFormatted(PdfContent.N(num7 - num9));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 - num10 * num11));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num7 - num9 * num11));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 - num10));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num7));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 - num10));
                    handler.AppendLiteral(" c ");
                    stringBuilder8.Append(ref handler);
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder9 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(10, 6, stringBuilder2);
                    handler.AppendFormatted(PdfContent.N(num7 + num9 * num11));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 - num10));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num7 + num9));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8 - num10 * num11));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num7 + num9));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num8));
                    handler.AppendLiteral(" c S\n");
                    stringBuilder9.Append(ref handler);
                    break;
                }

            case PdfAnnotationKind.Note:
                {
                    array = ToUserRect(g, a.Bounds);
                    pdfDict["Name"] = new PdfName("Comment");
                    pdfDict["Open"] = false;
                    double num32 = array[0] + 0.5;
                    double num33 = array[1] + 0.5;
                    double num34 = array[2] - 0.5;
                    double num35 = array[3] - 0.5;
                    double num36 = num34 - num32;
                    double num37 = num35 - num33;
                    double num38 = num33 + num37 * 0.22;
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder21 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(32, 1, stringBuilder2);
                    handler.AppendFormatted(Rgb(a.Color));
                    handler.AppendLiteral(" rg 0.25 0.25 0.25 RG 0.6 w 1 j\n");
                    stringBuilder21.Append(ref handler);
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder22 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(32, 14, stringBuilder2);
                    handler.AppendFormatted(PdfContent.N(num32));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num38));
                    handler.AppendLiteral(" m ");
                    handler.AppendFormatted(PdfContent.N(num32));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num35));
                    handler.AppendLiteral(" l ");
                    handler.AppendFormatted(PdfContent.N(num34));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num35));
                    handler.AppendLiteral(" l ");
                    handler.AppendFormatted(PdfContent.N(num34));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num38));
                    handler.AppendLiteral(" l ");
                    handler.AppendFormatted(PdfContent.N(num32 + num36 * 0.45));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num38));
                    handler.AppendLiteral(" l ");
                    handler.AppendFormatted(PdfContent.N(num32 + num36 * 0.22));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num33));
                    handler.AppendLiteral(" l ");
                    handler.AppendFormatted(PdfContent.N(num32 + num36 * 0.25));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num38));
                    handler.AppendLiteral(" l h B\n");
                    stringBuilder22.Append(ref handler);
                    stringBuilder.Append("0.25 0.25 0.25 RG 0.8 w ");
                    for (int num39 = 1; num39 <= 3; num39++)
                    {
                        double v2 = num38 + (num35 - num38) * (double)num39 / 4.0;
                        stringBuilder2 = stringBuilder;
                        StringBuilder stringBuilder23 = stringBuilder2;
                        handler = new StringBuilder.AppendInterpolatedStringHandler(10, 4, stringBuilder2);
                        handler.AppendFormatted(PdfContent.N(num32 + num36 * 0.2));
                        handler.AppendLiteral(" ");
                        handler.AppendFormatted(PdfContent.N(v2));
                        handler.AppendLiteral(" m ");
                        handler.AppendFormatted(PdfContent.N(num34 - num36 * 0.2));
                        handler.AppendLiteral(" ");
                        handler.AppendFormatted(PdfContent.N(v2));
                        handler.AppendLiteral(" l S ");
                        stringBuilder23.Append(ref handler);
                    }

                    stringBuilder.Append('\n');
                    break;
                }

            case PdfAnnotationKind.FreeText:
                {
                    array = ToUserRect(g, a.Bounds);
                    double num28 = a.FontSize;
                    pdfDict["DA"] = PdfUpdate.Text($"/Helv {PdfContent.N(num28)} Tf {Rgb(a.Color)} rg");
                    pdfDict["Q"] = 0L;
                    pdfDict2 = new PdfDict { ["Font"] = new PdfDict { ["Helv"] = u.Helvetica } };
                    double num29 = 2.0;
                    double num30 = num28 * 1.15;
                    List<string> list4 = PdfContent.Wrap(a.Contents, num28, Math.Max(10.0, array[2] - array[0] - num29 * 2.0));
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder19 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(17, 2, stringBuilder2);
                    handler.AppendLiteral("BT /Helv ");
                    handler.AppendFormatted(PdfContent.N(num28));
                    handler.AppendLiteral(" Tf ");
                    handler.AppendFormatted(Rgb(a.Color));
                    handler.AppendLiteral(" rg\n");
                    stringBuilder19.Append(ref handler);
                    double num31 = array[3] - num29 - num28 * 0.9;
                    foreach (string item12 in list4)
                    {
                        if (num31 < array[1] - num28)
                        {
                            break;
                        }

                        stringBuilder2 = stringBuilder;
                        StringBuilder stringBuilder20 = stringBuilder2;
                        handler = new StringBuilder.AppendInterpolatedStringHandler(17, 3, stringBuilder2);
                        handler.AppendLiteral("1 0 0 1 ");
                        handler.AppendFormatted(PdfContent.N(array[0] + num29));
                        handler.AppendLiteral(" ");
                        handler.AppendFormatted(PdfContent.N(num31));
                        handler.AppendLiteral(" Tm ");
                        handler.AppendFormatted(PdfContent.Literal(item12));
                        handler.AppendLiteral(" Tj\n");
                        stringBuilder20.Append(ref handler);
                        num31 -= num30;
                    }

                    stringBuilder.Append("ET\n");
                    break;
                }

            case PdfAnnotationKind.Stamp:
                {
                    array = ToUserRect(g, a.Bounds);
                    text = ((a.Label.Length > 0) ? a.Label : "APPROVED");
                    pdfDict["Subj"] = PdfUpdate.Text(text);
                    string text2 = new string(text.Where(char.IsLetterOrDigit).ToArray());
                    pdfDict["Name"] = new PdfName((text2 != null && text2.Length > 0) ? text2 : "Stamp");
                    DateTime? created = a.Created;
                    if (created.HasValue)
                    {
                        DateTime valueOrDefault = created.GetValueOrDefault();
                        if (true)
                        {
                            pdfDict["CreationDate"] = PdfUpdate.Date(valueOrDefault);
                        }
                    }

                    flag = old == null
                        || PdfFile
                            .TextString(old.TryGetValue("NM", out object value) ? value : null)
                            .StartsWith("X-", StringComparison.Ordinal);
                    if (old != null && PdfFile.TextString(old.TryGetValue("Subj", out object value2) ? value2 : null) == text)
                    {
                        Color? color = ColorOf(Numbers(old, "C"));
                        if (color.HasValue)
                        {
                            num2 = ((color.GetValueOrDefault().ToArgb() == Color.FromArgb(a.Color.R, a.Color.G, a.Color.B).ToArgb())
                                ? 1
                                : 0);
                            goto IL_1b49;
                        }
                    }

                    num2 = 0;
                    goto IL_1b49;
                }

            default:
                {
                    array = ToUserRect(g, a.Bounds);
                    break;
                }

            IL_1b49:
                flag2 = (byte)num2 != 0;
                if (a.Image == null && old != null && old.ContainsKey("AP") && (flag2 || !flag))
                {
                    break;
                }

                num21 = array[2] - array[0];
                num22 = array[3] - array[1];
                image = a.Image;
                if (image != null)
                {
                    PdfRef value3 = u.Add(ImageXObject(u, image));
                    pdfDict2 = new PdfDict { ["XObject"] = new PdfDict { ["Im0"] = value3 } };
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder14 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(23, 4, stringBuilder2);
                    handler.AppendLiteral("q ");
                    handler.AppendFormatted(PdfContent.N(num21));
                    handler.AppendLiteral(" 0 0 ");
                    handler.AppendFormatted(PdfContent.N(num22));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(array[0]));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(array[1]));
                    handler.AppendLiteral(" cm /Im0 Do Q\n");
                    stringBuilder14.Append(ref handler);
                    break;
                }

                pdfDict2 = new PdfDict
                {
                    ["Font"] = new PdfDict
                    {
                        ["HeBo"] = u.HelveticaBold,
                        ["Helv"] = u.Helvetica
                    }
                };
                if (a.Opacity < 1f)
                {
                    pdfDict2["ExtGState"] = new PdfDict
                    {
                        ["GS0"] = new PdfDict
                        {
                            ["CA"] = (double)a.Opacity,
                            ["ca"] = (double)a.Opacity
                        }
                    };
                    stringBuilder.Append("/GS0 gs ");
                }

                num23 = Math.Max(1.2, Math.Min(num21, num22) * 0.045);
                num24 = Math.Min(num22 * 0.18, 8.0);
                text3 = (a.ShowDetail ? string.Join(" · ", new string[2]
                {
                a.Author,
                (a.Created ?? a.Modified ?? DateTime.Now).ToString("d MMM yyyy, HH:mm", CultureInfo.CurrentCulture)
                }.Where((string s) => s.Length > 0)) : "");
                num25 = ((text3.Length > 0) ? (num22 * 0.58) : (num22 * 0.72));
                num26 = Math.Min(num25 * 0.66, (num21 - num23 * 8.0) / Math.Max(1.0, PdfContent.Width(text, 1.0, bold: true)));
                stringBuilder2 = stringBuilder;
                stringBuilder15 = stringBuilder2;
                handler = new StringBuilder.AppendInterpolatedStringHandler(11, 3, stringBuilder2);
                handler.AppendFormatted(Rgb(a.Color));
                handler.AppendLiteral(" RG ");
                handler.AppendFormatted(Rgb(a.Color));
                handler.AppendLiteral(" rg ");
                handler.AppendFormatted(PdfContent.N(num23));
                handler.AppendLiteral(" w\n");
                stringBuilder15.Append(ref handler);
                RoundRect(stringBuilder, array[0] + num23 / 2.0, array[1] + num23 / 2.0, num21 - num23, num22 - num23, num24);
                stringBuilder.Append("S\n");
                RoundRect(
                    stringBuilder,
                    array[0] + num23 * 2.2,
                    array[1] + num23 * 2.2,
                    num21 - num23 * 4.4,
                    num22 - num23 * 4.4,
                    Math.Max(0.0, num24 - num23 * 1.5));
                stringBuilder2 = stringBuilder;
                stringBuilder16 = stringBuilder2;
                handler = new StringBuilder.AppendInterpolatedStringHandler(5, 1, stringBuilder2);
                handler.AppendFormatted(PdfContent.N(num23 * 0.45));
                handler.AppendLiteral(" w S\n");
                stringBuilder16.Append(ref handler);
                v = ((text3.Length > 0) ? (array[1] + num22 * 0.42) : (array[1] + (num22 - num26 * 0.72) / 2.0));
                stringBuilder2 = stringBuilder;
                stringBuilder17 = stringBuilder2;
                handler = new StringBuilder.AppendInterpolatedStringHandler(25, 4, stringBuilder2);
                handler.AppendLiteral("BT /HeBo ");
                handler.AppendFormatted(PdfContent.N(num26));
                handler.AppendLiteral(" Tf ");
                handler.AppendFormatted(PdfContent.N(array[0] + (num21 - PdfContent.Width(text, num26, bold: true)) / 2.0));
                handler.AppendLiteral(" ");
                handler.AppendFormatted(PdfContent.N(v));
                handler.AppendLiteral(" Td ");
                handler.AppendFormatted(PdfContent.Literal(text));
                handler.AppendLiteral(" Tj ET\n");
                stringBuilder17.Append(ref handler);
                if (text3.Length > 0)
                {
                    double num27 = Math.Min(num22 * 0.16, (num21 - num23 * 8.0) / Math.Max(1.0, PdfContent.Width(text3, 1.0)));
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder18 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(25, 4, stringBuilder2);
                    handler.AppendLiteral("BT /Helv ");
                    handler.AppendFormatted(PdfContent.N(num27));
                    handler.AppendLiteral(" Tf ");
                    handler.AppendFormatted(PdfContent.N(array[0] + (num21 - PdfContent.Width(text3, num27)) / 2.0));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(array[1] + num22 * 0.15));
                    handler.AppendLiteral(" Td ");
                    handler.AppendFormatted(PdfContent.Literal(text3));
                    handler.AppendLiteral(" Tj ET\n");
                    stringBuilder18.Append(ref handler);
                }

                break;
        }

        pdfDict["Rect"] = PdfUpdate.Nums(array);
        if (stringBuilder.Length > 0)
        {
            pdfDict["AP"] = new PdfDict { ["N"] = u.Add(PdfUpdate.Form(array, stringBuilder.ToString(), pdfDict2)) };
        }

        return pdfDict;
        string P(PointF d2)
        {
            var (v3, v4) = ToUser(g, d2);
            return PdfContent.N(v3) + " " + PdfContent.N(v4);
        }

        static string Rgb(Color c)
        {
            return $"{PdfContent.N((double)(int)c.R / 255.0)} {PdfContent.N((double)(int)c.G / 255.0)} {PdfContent.N((double)(int)c.B / 255.0)}";
        }
    }

    private static PointF Mid(PointF a, PointF b)
    {
        return new PointF((a.X + b.X) / 2f, (a.Y + b.Y) / 2f);
    }

    private static void RoundRect(StringBuilder sb, double x, double y, double w, double h, double r)
    {
        r = Math.Max(0.0, Math.Min(r, Math.Min(w, h) / 2.0));
        double num = r * 0.5523;
        StringBuilder stringBuilder = sb;
        StringBuilder stringBuilder2 = stringBuilder;
        StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(16, 10, stringBuilder);
        handler.AppendFormatted(PdfContent.N(x + r));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y));
        handler.AppendLiteral(" m ");
        handler.AppendFormatted(PdfContent.N(x + w - r));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y));
        handler.AppendLiteral(" l ");
        handler.AppendFormatted(PdfContent.N(x + w - r + num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(x + w));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + r - num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(x + w));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + r));
        handler.AppendLiteral(" c ");
        stringBuilder2.Append(ref handler);
        stringBuilder = sb;
        StringBuilder stringBuilder3 = stringBuilder;
        handler = new StringBuilder.AppendInterpolatedStringHandler(12, 8, stringBuilder);
        handler.AppendFormatted(PdfContent.N(x + w));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + h - r));
        handler.AppendLiteral(" l ");
        handler.AppendFormatted(PdfContent.N(x + w));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + h - r + num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(x + w - r + num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + h));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(x + w - r));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + h));
        handler.AppendLiteral(" c ");
        stringBuilder3.Append(ref handler);
        stringBuilder = sb;
        StringBuilder stringBuilder4 = stringBuilder;
        handler = new StringBuilder.AppendInterpolatedStringHandler(12, 8, stringBuilder);
        handler.AppendFormatted(PdfContent.N(x + r));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + h));
        handler.AppendLiteral(" l ");
        handler.AppendFormatted(PdfContent.N(x + r - num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + h));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(x));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + h - r + num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(x));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + h - r));
        handler.AppendLiteral(" c ");
        stringBuilder4.Append(ref handler);
        stringBuilder = sb;
        StringBuilder stringBuilder5 = stringBuilder;
        handler = new StringBuilder.AppendInterpolatedStringHandler(14, 8, stringBuilder);
        handler.AppendFormatted(PdfContent.N(x));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + r));
        handler.AppendLiteral(" l ");
        handler.AppendFormatted(PdfContent.N(x));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y + r - num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(x + r - num));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(x + r));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(y));
        handler.AppendLiteral(" c h ");
        stringBuilder5.Append(ref handler);
    }

    internal static PdfStream ImageXObject(PdfUpdate u, Bitmap bmp)
    {
        int width = bmp.Width;
        int height = bmp.Height;
        BitmapData bitmapData = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] array = new byte[width * height * 3];
        byte[] array2 = new byte[width * height];
        bool flag = false;
        try
        {
            byte[] array3 = new byte[width * 4];
            for (int i = 0; i < height; i++)
            {
                Marshal.Copy(bitmapData.Scan0 + i * bitmapData.Stride, array3, 0, array3.Length);
                for (int j = 0; j < width; j++)
                {
                    int num = j * 4;
                    int num2 = (i * width + j) * 3;
                    array[num2] = array3[num + 2];
                    array[num2 + 1] = array3[num + 1];
                    array[num2 + 2] = array3[num];
                    array2[i * width + j] = array3[num + 3];
                    if (array3[num + 3] != byte.MaxValue)
                    {
                        flag = true;
                    }
                }
            }
        }
        finally
        {
            bmp.UnlockBits(bitmapData);
        }

        PdfDict pdfDict = new PdfDict
        {
            ["Type"] = new PdfName("XObject"),
            ["Subtype"] = new PdfName("Image"),
            ["Width"] = (long)width,
            ["Height"] = (long)height,
            ["ColorSpace"] = new PdfName("DeviceRGB"),
            ["BitsPerComponent"] = 8L,
            ["Filter"] = new PdfName("FlateDecode")
        };
        if (flag)
        {
            pdfDict["SMask"] = u.Add(new PdfStream(new PdfDict
            {
                ["Type"] = new PdfName("XObject"),
                ["Subtype"] = new PdfName("Image"),
                ["Width"] = (long)width,
                ["Height"] = (long)height,
                ["ColorSpace"] = new PdfName("DeviceGray"),
                ["BitsPerComponent"] = 8L,
                ["Filter"] = new PdfName("FlateDecode")
            }, Deflate(array2)));
        }

        return new PdfStream(pdfDict, Deflate(array));
        static byte[] Deflate(byte[] b)
        {
            using MemoryStream memoryStream = new MemoryStream();
            using (ZLibStream zLibStream = new ZLibStream(memoryStream, CompressionLevel.Optimal, leaveOpen: true))
            {
                zLibStream.Write(b);
            }

            return memoryStream.ToArray();
        }
    }

    public List<PdfFormField> Fields()
    {
        List<PdfFormField> result = new List<PdfFormField>();
        PdfDict d = _file.Get(_file.Trailer, "Root") as PdfDict;
        PdfDict d2 = _file.Dict(d, "AcroForm");
        if (!(_file.Get(d2, "Fields") is List<object> list))
        {
            return result;
        }

        string defaultDA = PdfFile.TextString(_file.Get(d2, "DA"));
        Dictionary<int, int> widgetPage = new Dictionary<int, int>();
        for (int i = 0; i < _pages.Count; i++)
        {
            if (!(_file.Get(_pages[i], "Annots") is List<object> list2))
            {
                continue;
            }

            foreach (object item in list2)
            {
                if (item is PdfRef pdfRef)
                {
                    widgetPage.TryAdd(pdfRef.Num, i);
                }
            }
        }

        HashSet<int> visited = new HashSet<int>();
        foreach (object item2 in list)
        {
            Walk(item2, "", new Inherited("", 0L, null, null, "", 0L, null, 0L), 0);
        }

        return result;
        void Walk(object? node, string parent, Inherited inh, int depth)
        {
            if (depth <= 32 && (!(node is PdfRef pdfRef2) || visited.Add(pdfRef2.Num)) && _file.Resolve(node) is PdfDict pdfDict)
            {
                string text = PdfFile.TextString(_file.Get(pdfDict, "T"));
                string text2;
                if (text.Length != 0)
                {
                    text2 = ((parent.Length == 0) ? text : (parent + "." + text));
                }
                else
                {
                    text2 = parent;
                }

                Inherited inh2 = inh with
                {
                    FT = ((_file.Get(pdfDict, "FT") as PdfName)?.Value ?? inh.FT),
                    Ff = (pdfDict.ContainsKey("Ff") ? ((long)PdfFile.Num(_file.Get(pdfDict, "Ff"))) : inh.Ff),
                    V = (pdfDict.ContainsKey("V") ? _file.Get(pdfDict, "V") : inh.V),
                    DV = (pdfDict.ContainsKey("DV") ? _file.Get(pdfDict, "DV") : inh.DV),
                    DA = (pdfDict.ContainsKey("DA") ? PdfFile.TextString(_file.Get(pdfDict, "DA")) : inh.DA),
                    Q = (pdfDict.ContainsKey("Q") ? ((long)PdfFile.Num(_file.Get(pdfDict, "Q"))) : inh.Q),
                    Opt = (pdfDict.ContainsKey("Opt") ? _file.Get(pdfDict, "Opt") : inh.Opt),
                    MaxLen = (pdfDict.ContainsKey("MaxLen") ? ((long)PdfFile.Num(_file.Get(pdfDict, "MaxLen"))) : inh.MaxLen)
                };
                List<object> list3 = _file.Get(pdfDict, "Kids") as List<object>;
                if (list3 != null && list3.Any((object k) => _file.Resolve(k) is PdfDict pdfDict4 && pdfDict4.ContainsKey("T")))
                {
                    foreach (object item3 in list3)
                    {
                        Walk(item3, text2, inh2, depth + 1);
                    }

                    return;
                }

                List<object> list4 = list3;
                if (list4 == null)
                {
                    int num = 1;
                    list4 = new List<object>(num);
                    CollectionsMarshal.SetCount(list4, num);
                    CollectionsMarshal.AsSpan(list4)[0] = node;
                }

                List<object> list5 = list4;
                List<PdfFieldWidget> list6 = new List<PdfFieldWidget>();
                foreach (object item4 in list5)
                {
                    if (_file.Resolve(item4) is PdfDict pdfDict2)
                    {
                        int num2 = ((item4 is PdfRef pdfRef3 && widgetPage.TryGetValue(pdfRef3.Num, out var value))
                            ? value
                            : PageOf((_file.Get(pdfDict2, "P") == null) ? null : pdfDict2["P"]));
                        if (num2 >= 0)
                        {
                            double[] array = Numbers(pdfDict2, "Rect");
                            if (array.Length >= 4)
                            {
                                RectangleF bounds = ToDisplay(
                                    Geometry(num2),
                                    Math.Min(array[0], array[2]),
                                    Math.Min(array[1], array[3]),
                                    Math.Max(array[0], array[2]),
                                    Math.Max(array[1], array[3]));
                                string onState = "";
                                if (_file.Get(pdfDict2, "AP") is PdfDict d3 && _file.Get(d3, "N") is PdfDict { Keys: var keys })
                                {
                                    onState = keys.FirstOrDefault((string k) => k != "Off") ?? "";
                                }

                                list6.Add(new PdfFieldWidget(num2, bounds, onState)
                                {
                                    Ref = (item4 as PdfRef)
                                });
                            }
                        }
                    }
                }

                result.Add(MakeField(text2, inh2, list6, pdfDict, node as PdfRef, defaultDA));
            }
        }
    }

    private int PageOf(object? pageRef)
    {
        if (!(pageRef is PdfRef pdfRef))
        {
            return -1;
        }

        for (int i = 0; i < _pageRefs.Count; i++)
        {
            if (_pageRefs[i]?.Num == pdfRef.Num)
            {
                return i;
            }
        }

        return -1;
    }

    private PdfFormField MakeField(string name, Inherited inh, List<PdfFieldWidget> widgets, PdfDict d, PdfRef? r, string defaultDA)
    {
        long ff = inh.Ff;
        string fT = inh.FT;
        if (1 == 0)
        {
        }

        PdfFieldKind pdfFieldKind = fT switch
        {
            "Btn" => ((ff & 0x10000) != 0L)
                ? PdfFieldKind.PushButton
                : (((ff & 0x8000) == 0L) ? PdfFieldKind.CheckBox : PdfFieldKind.RadioButton),
            "Ch" => ((ff & 0x20000) != 0L) ? PdfFieldKind.ComboBox : PdfFieldKind.ListBox,
            "Sig" => PdfFieldKind.Signature,
            _ => PdfFieldKind.Text,
        };
        if (1 == 0)
        {
        }

        PdfFieldKind pdfFieldKind2 = pdfFieldKind;
        List<string> list = new List<string>();
        List<string> list2 = new List<string>();
        if (inh.Opt is List<object> list3)
        {
            foreach (object item2 in list3)
            {
                object obj = _file.Resolve(item2);
                if (obj is List<object> { Count: >= 2 } list4)
                {
                    list2.Add(PdfFile.TextString(_file.Resolve(list4[0])));
                    list.Add(PdfFile.TextString(_file.Resolve(list4[1])));
                }
                else
                {
                    string item = PdfFile.TextString(obj);
                    list2.Add(item);
                    list.Add(item);
                }
            }
        }

        string text = Val(inh.V);
        if (pdfFieldKind2 == PdfFieldKind.CheckBox || pdfFieldKind2 == PdfFieldKind.RadioButton)
        {
            list = (from w in widgets
                    select w.OnState into s
                    where s.Length > 0
                    select s).Distinct().ToList();
            list2 = list.ToList();
            if (text.Length == 0)
            {
                foreach (PdfFieldWidget widget in widgets)
                {
                    if (widget.Ref != null
                        && _file.Resolve(widget.Ref) is PdfDict d2
                        && _file.Get(d2, "AS") is PdfName { Value: not "Off" } pdfName)
                    {
                        text = pdfName.Value;
                    }
                    else if (widget.Ref == null && _file.Get(d, "AS") is PdfName { Value: not "Off" } pdfName2)
                    {
                        text = pdfName2.Value;
                    }
                }
            }

            if (text.Length == 0)
            {
                text = "Off";
            }
        }

        string text2 = ((inh.DA.Length > 0) ? inh.DA : defaultDA);
        Match match = Regex.Match(text2, "([\\d.]+)\\s+Tf");
        float fontSize = ((match.Success
            && float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
            ? result
            : 0f);
        PdfFormField pdfFormField = new PdfFormField
        {
            Name = name,
            Kind = pdfFieldKind2,
            Value = text,
            DefaultValue = Val(inh.DV),
            Options = list,
            ExportValues = list2,
            IsReadOnly = ((ff & 1) != 0),
            IsRequired = ((ff & 2) != 0),
            IsMultiline = (pdfFieldKind2 == PdfFieldKind.Text && (ff & 0x1000) != 0),
            IsPassword = (pdfFieldKind2 == PdfFieldKind.Text && (ff & 0x2000) != 0),
            IsEditable = (pdfFieldKind2 == PdfFieldKind.ComboBox && (ff & 0x40000) != 0),
            MaxLength = (int)inh.MaxLen,
            FontSize = fontSize
        };
        PdfFormField pdfFormField2 = pdfFormField;
        long q = inh.Q;
        if (1 == 0)
        {
        }

        HorizontalAlignment alignment = q switch
        {
            1L => HorizontalAlignment.Center,
            2L => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Left,
        };
        if (1 == 0)
        {
        }

        pdfFormField2.Alignment = alignment;
        pdfFormField.ToolTip = PdfFile.TextString(_file.Get(d, "TU"));
        pdfFormField.Widgets = widgets;
        pdfFormField.Ref = r;
        pdfFormField.DA = text2;
        return pdfFormField;
        string Val(object? v)
        {
            if (1 == 0)
            {
            }

            string result2;
            if (v is PdfName pdfName3)
            {
                result2 = pdfName3.Value;
            }
            else if (v is PdfString)
            {
                result2 = PdfFile.TextString(v);
            }
            else
            {
                result2 = ((!(v is List<object> { Count: > 0 } list5)) ? "" : Val(_file.Resolve(list5[0])));
            }

            if (1 == 0)
            {
            }

            return result2;
        }
    }

    public void SetFieldValue(PdfUpdate u, PdfFormField field, string value)
    {
        if (field.Ref == null)
        {
            throw new ArgumentException("The field isn't part of the document.", "field");
        }

        PdfDict pdfDict = u.Edit(field.Ref);
        switch (field.Kind)
        {
            case PdfFieldKind.CheckBox:
            case PdfFieldKind.RadioButton:
                {
                    string text = ((value.Length == 0) ? "Off" : value);
                    pdfDict["V"] = new PdfName(text);
                    {
                        foreach (PdfFieldWidget widget in field.Widgets)
                        {
                            PdfDict pdfDict2 = ((widget.Ref != null) ? u.Edit(widget.Ref) : pdfDict);
                            bool flag = text != "Off" && widget.OnState == text;
                            if (widget.OnState.Length == 0 && text != "Off")
                            {
                                EnsureCheckAppearance(u, pdfDict2, "Yes");
                                flag = true;
                                text = "Yes";
                                pdfDict["V"] = new PdfName("Yes");
                            }

                            PdfDict pdfDict3 = pdfDict2;
                            string value2;
                            if (flag)
                            {
                                value2 = ((widget.OnState.Length > 0) ? widget.OnState : text);
                            }
                            else
                            {
                                value2 = "Off";
                            }

                            pdfDict3["AS"] = new PdfName(value2);
                        }

                        return;
                    }
                }

            case PdfFieldKind.PushButton:
            case PdfFieldKind.Signature:
                throw new InvalidOperationException($"{field.Kind} fields have no value to set.");
        }

        if (field.MaxLength > 0 && value.Length > field.MaxLength)
        {
            value = value.Substring(0, field.MaxLength);
        }

        pdfDict["V"] = PdfUpdate.Text(value);
        foreach (PdfFieldWidget widget2 in field.Widgets)
        {
            PdfDict pdfDict4 = ((widget2.Ref != null) ? u.Edit(widget2.Ref) : pdfDict);
            PdfStream obj = TextAppearance(u, field, pdfDict4, value);
            pdfDict4["AP"] = new PdfDict { ["N"] = u.Add(obj) };
        }
    }

    private PdfStream TextAppearance(PdfUpdate u, PdfFormField field, PdfDict wd, string value)
    {
        double[] array = Numbers(wd, "Rect");
        double num = Math.Abs(array[2] - array[0]);
        double num2 = Math.Abs(array[3] - array[1]);
        PdfDict mk = _file.Dict(wd, "MK");
        StringBuilder stringBuilder = new StringBuilder();
        double num3 = 1.0;
        PdfDict pdfDict = _file.Dict(wd, "BS");
        if (pdfDict != null && pdfDict.ContainsKey("W"))
        {
            num3 = PdfFile.Num(_file.Get(pdfDict, "W"));
        }

        string text = Col("BG", fill: true);
        StringBuilder stringBuilder2;
        StringBuilder.AppendInterpolatedStringHandler handler;
        if (text != null)
        {
            stringBuilder2 = stringBuilder;
            StringBuilder stringBuilder3 = stringBuilder2;
            handler = new StringBuilder.AppendInterpolatedStringHandler(12, 3, stringBuilder2);
            handler.AppendFormatted(text);
            handler.AppendLiteral(" 0 0 ");
            handler.AppendFormatted(PdfContent.N(num));
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(num2));
            handler.AppendLiteral(" re f\n");
            stringBuilder3.Append(ref handler);
        }

        string text2 = Col("BC", fill: false);
        if (text2 != null && num3 > 0.0)
        {
            stringBuilder2 = stringBuilder;
            StringBuilder stringBuilder4 = stringBuilder2;
            handler = new StringBuilder.AppendInterpolatedStringHandler(13, 6, stringBuilder2);
            handler.AppendFormatted(text2);
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(num3));
            handler.AppendLiteral(" w ");
            handler.AppendFormatted(PdfContent.N(num3 / 2.0));
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(num3 / 2.0));
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(num - num3));
            handler.AppendLiteral(" ");
            handler.AppendFormatted(PdfContent.N(num2 - num3));
            handler.AppendLiteral(" re S\n");
            stringBuilder4.Append(ref handler);
        }

        string value2 = TextColor(field.DA);
        double num4 = Math.Max(2.0, num3 * 2.0);
        stringBuilder2 = stringBuilder;
        StringBuilder stringBuilder5 = stringBuilder2;
        handler = new StringBuilder.AppendInterpolatedStringHandler(21, 4, stringBuilder2);
        handler.AppendLiteral("/Tx BMC q ");
        handler.AppendFormatted(PdfContent.N(num3));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num3));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num - num3 * 2.0));
        handler.AppendLiteral(" ");
        handler.AppendFormatted(PdfContent.N(num2 - num3 * 2.0));
        handler.AppendLiteral(" re W n\n");
        stringBuilder5.Append(ref handler);
        if (field.Kind == PdfFieldKind.ListBox)
        {
            double num5 = ((field.FontSize > 0f) ? field.FontSize : 12f);
            double num6 = num5 * 1.15;
            double num7 = num2 - num3 - num6;
            int num8 = 0;
            while (num8 < field.Options.Count && num7 > 0.0 - num6)
            {
                if (((num8 < field.ExportValues.Count) ? field.ExportValues[num8] : field.Options[num8]) == value)
                {
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder6 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(26, 4, stringBuilder2);
                    handler.AppendLiteral("0.6 0.75 0.86 rg ");
                    handler.AppendFormatted(PdfContent.N(num3));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num7));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num - num3 * 2.0));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num6));
                    handler.AppendLiteral(" re f\n");
                    stringBuilder6.Append(ref handler);
                }

                stringBuilder2 = stringBuilder;
                StringBuilder stringBuilder7 = stringBuilder2;
                handler = new StringBuilder.AppendInterpolatedStringHandler(35, 5, stringBuilder2);
                handler.AppendLiteral("BT /XHelv ");
                handler.AppendFormatted(PdfContent.N(num5));
                handler.AppendLiteral(" Tf ");
                handler.AppendFormatted(value2);
                handler.AppendLiteral(" 1 0 0 1 ");
                handler.AppendFormatted(PdfContent.N(num4));
                handler.AppendLiteral(" ");
                handler.AppendFormatted(PdfContent.N(num7 + num6 * 0.25));
                handler.AppendLiteral(" Tm ");
                handler.AppendFormatted(PdfContent.Literal(field.Options[num8]));
                handler.AppendLiteral(" Tj ET\n");
                stringBuilder7.Append(ref handler);
                num8++;
                num7 -= num6;
            }
        }
        else
        {
            string text3 = value;
            if (field.Kind == PdfFieldKind.ComboBox)
            {
                int num9 = field.ExportValues.ToList().IndexOf(value);
                if (num9 >= 0 && num9 < field.Options.Count)
                {
                    text3 = field.Options[num9];
                }
            }

            if (field.IsPassword)
            {
                text3 = new string('*', text3.Length);
            }

            double num10 = num - num4 * 2.0;
            if (field.IsMultiline)
            {
                double num11 = ((field.FontSize > 0f) ? field.FontSize : 12f);
                List<string> list;
                while (true)
                {
                    list = PdfContent.Wrap(text3, num11, num10);
                    if (field.FontSize > 0f || num11 <= 4.0 || (double)list.Count * num11 * 1.15 <= num2 - num4 * 2.0)
                    {
                        break;
                    }

                    num11 -= 0.5;
                }

                double num12 = num2 - num4 - num11 * 0.9;
                stringBuilder2 = stringBuilder;
                StringBuilder stringBuilder8 = stringBuilder2;
                handler = new StringBuilder.AppendInterpolatedStringHandler(15, 2, stringBuilder2);
                handler.AppendLiteral("BT /XHelv ");
                handler.AppendFormatted(PdfContent.N(num11));
                handler.AppendLiteral(" Tf ");
                handler.AppendFormatted(value2);
                handler.AppendLiteral("\n");
                stringBuilder8.Append(ref handler);
                foreach (string item in list)
                {
                    stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder9 = stringBuilder2;
                    handler = new StringBuilder.AppendInterpolatedStringHandler(17, 3, stringBuilder2);
                    handler.AppendLiteral("1 0 0 1 ");
                    handler.AppendFormatted(PdfContent.N(AlignX(field.Alignment, item, num11, num4, num10)));
                    handler.AppendLiteral(" ");
                    handler.AppendFormatted(PdfContent.N(num12));
                    handler.AppendLiteral(" Tm ");
                    handler.AppendFormatted(PdfContent.Literal(item));
                    handler.AppendLiteral(" Tj\n");
                    stringBuilder9.Append(ref handler);
                    num12 -= num11 * 1.15;
                }

                stringBuilder.Append("ET\n");
            }
            else
            {
                double num13 = ((field.FontSize > 0f)
                    ? ((double)field.FontSize)
                    : Math.Min(12.0, Math.Max(4.0, (num2 - num3 * 2.0) * 0.72)));
                if (field.FontSize <= 0f)
                {
                    while (num13 > 4.0 && PdfContent.Width(text3, num13) > num10)
                    {
                        num13 -= 0.5;
                    }
                }

                double v = (num2 - num13 * 0.72) / 2.0;
                stringBuilder2 = stringBuilder;
                StringBuilder stringBuilder10 = stringBuilder2;
                handler = new StringBuilder.AppendInterpolatedStringHandler(35, 5, stringBuilder2);
                handler.AppendLiteral("BT /XHelv ");
                handler.AppendFormatted(PdfContent.N(num13));
                handler.AppendLiteral(" Tf ");
                handler.AppendFormatted(value2);
                handler.AppendLiteral(" 1 0 0 1 ");
                handler.AppendFormatted(PdfContent.N(AlignX(field.Alignment, text3, num13, num4, num10)));
                handler.AppendLiteral(" ");
                handler.AppendFormatted(PdfContent.N(v));
                handler.AppendLiteral(" Tm ");
                handler.AppendFormatted(PdfContent.Literal(text3));
                handler.AppendLiteral(" Tj ET\n");
                stringBuilder10.Append(ref handler);
            }
        }

        stringBuilder.Append("Q EMC\n");
        PdfDict resources = new PdfDict { ["Font"] = new PdfDict { ["XHelv"] = u.Helvetica } };
        return PdfUpdate.Form(new double[4] { 0.0, 0.0, num, num2 }, stringBuilder.ToString(), resources);
        string? Col(string key, bool fill)
        {
            object result;
            if (mk != null)
            {
                double[] array2 = Numbers(mk, key);
                if (array2 != null && array2.Length > 0)
                {
                    result = ColorOps(array2, fill);
                    goto IL_0029;
                }
            }

            result = null;
            goto IL_0029;
        IL_0029:
            return (string?)result;
        }
    }

    private static double AlignX(HorizontalAlignment a, string s, double size, double pad, double avail)
    {
        if (1 == 0)
        {
        }

        double result = a switch
        {
            HorizontalAlignment.Center => pad + (avail - PdfContent.Width(s, size)) / 2.0,
            HorizontalAlignment.Right => pad + avail - PdfContent.Width(s, size),
            _ => pad,
        };
        if (1 == 0)
        {
        }

        return result;
    }

    private static string ColorOps(double[] c, bool fill)
    {
        int num = c.Length;
        if (1 == 0)
        {
        }

        string result = num switch
        {
            1 => PdfContent.N(c[0]) + " " + (fill ? "g" : "G"),
            3 => $"{PdfContent.N(c[0])} {PdfContent.N(c[1])} {PdfContent.N(c[2])} {(fill ? "rg" : "RG")}",
            4 => $"{PdfContent.N(c[0])} {PdfContent.N(c[1])} {PdfContent.N(c[2])} {PdfContent.N(c[3])} {(fill ? "k" : "K")}",
            _ => fill ? "1 g" : "0 G",
        };
        if (1 == 0)
        {
        }

        return result;
    }

    private static string TextColor(string da)
    {
        Match match = Regex.Match(da, "((?:[\\d.]+\\s+){3})rg|((?:[\\d.]+\\s+){1})g\\b|((?:[\\d.]+\\s+){4})k");
        return match.Success ? match.Value : "0 g";
    }

    private void EnsureCheckAppearance(PdfUpdate u, PdfDict wd, string on)
    {
        double[] array = Numbers(wd, "Rect");
        double num = Math.Abs(array[2] - array[0]);
        double num2 = Math.Abs(array[3] - array[1]);
        double num3 = Math.Min(num, num2) * 0.8;
        PdfDict resources = new PdfDict { ["Font"] = new PdfDict { ["ZaDb"] = u.ZapfDingbats } };
        PdfStream obj = PdfUpdate.Form(
            new double[4] { 0.0, 0.0, num, num2 },
            $"q BT /ZaDb {PdfContent.N(num3)} Tf 0 g 1 0 0 1 {PdfContent.N((num - num3 * 0.78) / 2.0)} {PdfContent.N((num2 - num3 * 0.7) / 2.0)} Tm (4) Tj ET Q\n",
            resources);
        PdfStream obj2 = PdfUpdate.Form(new double[4] { 0.0, 0.0, num, num2 }, "", null);
        wd["AP"] = new PdfDict
        {
            ["N"] = new PdfDict
            {
                [on] = u.Add(obj),
                ["Off"] = u.Add(obj2)
            }
        };
    }

    public PdfStructure(byte[] data, string? password, PdfStructure? previous = null)
    {
        _file = new PdfFile(data, password);
        (_pages, _pageRefs) = PageList();
        if (previous == null || previous.PageCount != PageCount)
        {
            return;
        }

        lock (previous._lock)
        {
            foreach (KeyValuePair<int, PdfPageText> item in previous._text)
            {
                _text[item.Key] = item.Value;
            }
        }
    }

    private (List<PdfDict>, List<PdfRef?>) PageList()
    {
        List<PdfDict> pages = new List<PdfDict>();
        List<PdfRef?> refs = new List<PdfRef>();
        PdfDict pdfDict = _file.Get(_file.Trailer, "Root") as PdfDict;
        HashSet<object> visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        if (pdfDict != null && pdfDict.TryGetValue("Pages", out object value))
        {
            Walk(value, new PdfDict(), 0);
        }

        return (pages, refs);
        void Walk(object? nodeRef, PdfDict inherited, int depth)
        {
            if (_file.Resolve(nodeRef) is PdfDict pdfDict2 && depth <= 64 && visited.Add(pdfDict2))
            {
                PdfDict pdfDict3 = new PdfDict();
                foreach (KeyValuePair<string, object> item in inherited)
                {
                    pdfDict3[item.Key] = item.Value;
                }

                string[] array = new string[4] { "Resources", "MediaBox", "CropBox", "Rotate" };
                foreach (string key in array)
                {
                    if (pdfDict2.ContainsKey(key))
                    {
                        pdfDict3[key] = pdfDict2[key];
                    }
                }

                if (_file.Get(pdfDict2, "Kids") is List<object> list)
                {
                    {
                        foreach (object item2 in list)
                        {
                            Walk(item2, pdfDict3, depth + 1);
                        }

                        return;
                    }
                }

                PdfDict pdfDict4 = new PdfDict();
                foreach (KeyValuePair<string, object> item3 in pdfDict2)
                {
                    pdfDict4[item3.Key] = item3.Value;
                }

                foreach (KeyValuePair<string, object> item4 in pdfDict3)
                {
                    pdfDict4.TryAdd(item4.Key, item4.Value);
                }

                pages.Add(pdfDict4);
                refs.Add(nodeRef as PdfRef);
            }
        }
    }

    private PageGeometry Geometry(int page)
    {
        PdfDict pdfDict = _pages[page];
        double[] array = _file.Box(pdfDict, "CropBox");
        double[] array2 = _file.Box(pdfDict, "MediaBox");
        double num = Math.Max(array[0], array2[0]);
        double num2 = Math.Max(array[1], array2[1]);
        double num3 = Math.Min(array[2], array2[2]);
        double num4 = Math.Min(array[3], array2[3]);
        if (num3 <= num || num4 <= num2)
        {
            double num5 = array2[0];
            double num6 = array2[1];
            double num7 = array2[2];
            num4 = array2[3];
            num3 = num7;
            num2 = num6;
            num = num5;
        }

        int rotate = ((int)PdfFile.Num(_file.Get(pdfDict, "Rotate")) % 360 + 360) % 360;
        return new PageGeometry(num, num2, num3 - num, num4 - num2, rotate);
    }

    private static PointF ToDisplay(PageGeometry g, double x, double y)
    {
        double num = 1.3333333333333333;
        double num2 = (x - g.X0) * num;
        double num3 = (g.Y0 + g.H - y) * num;
        double num4 = g.W * num;
        double num5 = g.H * num;
        int rotate = g.Rotate;
        if (1 == 0)
        {
        }

        PointF result = rotate switch
        {
            90 => new PointF((float)(num5 - num3), (float)num2),
            180 => new PointF((float)(num4 - num2), (float)(num5 - num3)),
            270 => new PointF((float)num3, (float)(num4 - num2)),
            _ => new PointF((float)num2, (float)num3),
        };
        if (1 == 0)
        {
        }

        return result;
    }

    private static RectangleF ToDisplay(PageGeometry g, double x0, double y0, double x1, double y1)
    {
        PointF pointF = ToDisplay(g, x0, y0);
        PointF pointF2 = ToDisplay(g, x1, y1);
        return RectangleF.FromLTRB(
            Math.Min(pointF.X, pointF2.X),
            Math.Min(pointF.Y, pointF2.Y),
            Math.Max(pointF.X, pointF2.X),
            Math.Max(pointF.Y, pointF2.Y));
    }

    public PdfPageText GetText(int page)
    {
        lock (_lock)
        {
            if (_text.TryGetValue(page, out PdfPageText value))
            {
                return value;
            }

            try
            {
                value = Extract(page);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                value = PdfPageText.Empty(page);
            }

            _text[page] = value;
            return value;
        }
    }

    private PdfPageText Extract(int page)
    {
        if (page < 0 || page >= _pages.Count)
        {
            return PdfPageText.Empty(page);
        }

        PdfDict pdfDict = _pages[page];
        List<Glyph> list = new List<Glyph>();
        ContentInterpreter contentInterpreter = new ContentInterpreter(_file, list);
        PdfDict resources = _file.Dict(pdfDict, "Resources");
        foreach (byte[] item in ContentStreams(pdfDict))
        {
            contentInterpreter.Run(item, resources, Matrix.Identity, 0);
        }

        return Build(page, list, Geometry(page));
    }

    private IEnumerable<byte[]> ContentStreams(PdfDict page)
    {
        object c = _file.Get(page, "Contents");
        if (c is PdfStream s)
        {
            yield return _file.Decode(s);
            yield break;
        }

        List<object?> list = c as List<object>;
        if (list == null)
        {
            yield break;
        }

        using MemoryStream ms = new MemoryStream();
        foreach (object item in list)
        {
            object obj = _file.Resolve(item);
            if (obj is PdfStream ps)
            {
                byte[] d = _file.Decode(ps);
                ms.Write(d);
                ms.WriteByte(10);
            }
        }

        yield return ms.ToArray();
    }

    private static PdfPageText Build(int page, List<Glyph> glyphs, PageGeometry geo)
    {
        StringBuilder text = new StringBuilder();
        List<RectangleF> bounds = new List<RectangleF>();
        List<int> lines = new List<int>();
        int line = 0;
        Glyph glyph = null;
        foreach (Glyph glyph2 in glyphs)
        {
            if (glyph2.Text.Length == 0)
            {
                continue;
            }

            RectangleF rectangleF = ToDisplay(geo, glyph2.Box.Left, glyph2.Box.Top, glyph2.Box.Right, glyph2.Box.Bottom);
            if (glyph != null)
            {
                if (glyph.Text == glyph2.Text
                    && Math.Abs(glyph.Ox - glyph2.Ox) < glyph2.Size * 0.05
                    && Math.Abs(glyph.Oy - glyph2.Oy) < glyph2.Size * 0.05)
                {
                    continue;
                }

                double num = glyph.Ox + glyph.Dx * glyph.Advance;
                double num2 = glyph.Oy + glyph.Dy * glyph.Advance;
                double num3 = (glyph2.Ox - num) * glyph.Dx + (glyph2.Oy - num2) * glyph.Dy;
                double value = (0.0 - (glyph2.Ox - glyph.Ox)) * glyph.Dy + (glyph2.Oy - glyph.Oy) * glyph.Dx;
                double num4 = Math.Max(1E-06, Math.Max(glyph.Size, glyph2.Size));
                bool flag = Math.Abs(glyph.Dx * glyph2.Dx + glyph.Dy * glyph2.Dy) > 0.95
                    && Math.Abs(value) < num4 * 0.5
                    && num3 > (0.0 - num4) * 1.5;
                int num5;
                if (text.Length <= 0)
                {
                    num5 = 32;
                }
                else
                {
                    StringBuilder stringBuilder = text;
                    num5 = stringBuilder[stringBuilder.Length - 1];
                }

                char c = (char)num5;
                if (flag)
                {
                    if (num3 > num4 * 0.18 && !char.IsWhiteSpace(c) && !char.IsWhiteSpace(glyph2.Text[0]))
                    {
                        List<RectangleF> list = bounds;
                        Add(" ", GapBox(list[list.Count - 1], rectangleF));
                    }
                }
                else
                {
                    line++;
                    if (!char.IsWhiteSpace(c) || c == ' ')
                    {
                        if (c == ' ' && text.Length > 0)
                        {
                            text.Length--;
                            bounds.RemoveAt(bounds.Count - 1);
                            lines.RemoveAt(lines.Count - 1);
                        }

                        Add("\n", RectangleF.Empty);
                    }
                }
            }

            int length = glyph2.Text.Length;
            for (int i = 0; i < length; i++)
            {
                RectangleF item = ((length == 1) ? rectangleF : SplitBox(rectangleF, glyph2, i, length));
                text.Append(glyph2.Text[i]);
                bounds.Add(item);
                lines.Add(line);
            }

            glyph = glyph2;
        }

        return new PdfPageText(page, text.ToString(), bounds.ToArray(), lines.ToArray());
        void Add(string s, RectangleF r)
        {
            text.Append(s);
            bounds.Add(r);
            lines.Add(line);
        }
    }

    private static RectangleF GapBox(RectangleF a, RectangleF b)
    {
        if (a.IsEmpty)
        {
            return RectangleF.Empty;
        }

        float left = Math.Min(a.Right, b.Left);
        float right = Math.Max(a.Right, b.Left);
        return RectangleF.FromLTRB(left, Math.Min(a.Top, b.Top), right, Math.Max(a.Bottom, b.Bottom));
    }

    private static RectangleF SplitBox(RectangleF box, Glyph g, int i, int n)
    {
        return ((double)box.Width >= (double)box.Height * 0.5 || Math.Abs(g.Dx) > Math.Abs(g.Dy))
            ? new RectangleF(box.Left + box.Width * (float)i / (float)n, box.Top, box.Width / (float)n, box.Height)
            : new RectangleF(box.Left, box.Top + box.Height * (float)i / (float)n, box.Width, box.Height / (float)n);
    }

    public List<PdfSearchResult> Search(string query, bool matchCase, bool wholeWord, CancellationToken cancel, IProgress<int>? progress)
    {
        List<PdfSearchResult> list = new List<PdfSearchResult>();
        if (string.IsNullOrWhiteSpace(query))
        {
            return list;
        }

        StringComparison comparisonType = ((!matchCase) ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture);
        string text = Normalize(query);
        for (int i = 0; i < _pages.Count; i++)
        {
            cancel.ThrowIfCancellationRequested();
            PdfPageText text2 = GetText(i);
            string text3 = Normalize(text2.Text);
            for (int num = text3.IndexOf(text, comparisonType); num >= 0; num = ((num + 1 < text3.Length)
                ? text3.IndexOf(text, num + 1, comparisonType)
                : (-1)))
            {
                if (!wholeWord
                    || ((num <= 0 || !char.IsLetterOrDigit(text3[num - 1]))
                        && (num + text.Length >= text3.Length || !char.IsLetterOrDigit(text3[num + text.Length]))))
                {
                    list.Add(new PdfSearchResult(i, num, text.Length, text2.RangeBounds(num, text.Length)));
                }
            }

            progress?.Report(i);
        }

        return list;
    }

    private static string Normalize(string s)
    {
        char[] array = s.ToCharArray();
        for (int i = 0; i < array.Length; i++)
        {
            char[] array2 = array;
            int num = i;
            char c = array[i];
            if (1 == 0)
            {
            }

            char c2;
            switch (c)
            {
                case '\t':
                case '\n':
                case '\r':
                case '\u00a0':
                    c2 = ' ';
                    break;
                case '‘':
                case '’':
                case '‚':
                    c2 = '\'';
                    break;
                case '“':
                case '”':
                case '„':
                    c2 = '"';
                    break;
                case '–':
                case '—':
                case '−':
                    c2 = '-';
                    break;
                default:
                    c2 = array[i];
                    break;
            }

            if (1 == 0)
            {
            }

            array2[num] = c2;
        }

        return new string(array);
    }

    private int PageIndexOf(object? pageObj)
    {
        if (pageObj is long num)
        {
            return (int)num;
        }

        PdfRef r = pageObj as PdfRef;
        if ((object)r != null)
        {
            int num2 = _pageRefs.FindIndex((PdfRef? x) => x != null && x.Num == r.Num);
            if (num2 >= 0)
            {
                return num2;
            }
        }

        if (_file.Resolve(pageObj) is PdfDict pdfDict)
        {
            for (int num3 = 0; num3 < _pages.Count; num3++)
            {
                if (_pageRefs[num3] != null && _file.Resolve(_pageRefs[num3]) == pdfDict)
                {
                    return num3;
                }
            }
        }

        return -1;
    }

    private (int Page, float? Top) ResolveDest(object? dest, int depth = 0)
    {
        dest = _file.Resolve(dest);
        if (depth > 8)
        {
            return (Page: -1, Top: null);
        }

        if (dest is PdfName pdfName)
        {
            return ResolveDest(NamedDest(pdfName.Value), depth + 1);
        }

        if (dest is PdfString o)
        {
            return ResolveDest(NamedDest(PdfFile.TextString(o)), depth + 1);
        }

        if (dest is PdfDict pdfDict && pdfDict.ContainsKey("D"))
        {
            return ResolveDest(pdfDict["D"], depth + 1);
        }

        if (!(dest is List<object> { Count: not 0 } list))
        {
            return (Page: -1, Top: null);
        }

        int num = PageIndexOf(list[0]);
        if (num < 0)
        {
            return (Page: -1, Top: null);
        }

        float? item = null;
        string text = (_file.Resolve((list.Count > 1) ? list[1] : null) as PdfName)?.Value;
        string text2 = text;
        if (1 == 0)
        {
        }

        double? num2;
        switch (text2)
        {
            case "XYZ":
                if (list.Count > 3)
                {
                    object obj = _file.Resolve(list[3]);
                    if (obj is long || obj is double)
                    {
                        num2 = PdfFile.Num(_file.Resolve(list[3]));
                        break;
                    }
                }

                goto default;
            case "FitH":
            case "FitBH":
                if (list.Count > 2)
                {
                    object obj = _file.Resolve(list[2]);
                    if (obj is long || obj is double)
                    {
                        num2 = PdfFile.Num(_file.Resolve(list[2]));
                        break;
                    }
                }

                goto default;
            case "FitR":
                if (list.Count <= 5)
                {
                    goto default;
                }

                num2 = PdfFile.Num(_file.Resolve(list[5]));
                break;
            default:
                num2 = null;
                break;
        }

        if (1 == 0)
        {
        }

        double? num3 = num2;
        if (num3.HasValue)
        {
            PageGeometry pageGeometry = Geometry(num);
            item = ToDisplay(pageGeometry, pageGeometry.X0, num3.Value).Y;
        }

        return (Page: num, Top: item);
    }

    private object? NamedDest(string name)
    {
        PdfDict d = _file.Get(_file.Trailer, "Root") as PdfDict;
        PdfDict pdfDict = _file.Dict(d, "Dests");
        if (pdfDict != null && pdfDict.TryGetValue(name, out object value))
        {
            return value;
        }

        PdfDict pdfDict2 = _file.Dict(_file.Dict(d, "Names"), "Dests");
        if (pdfDict2 != null)
        {
            return NameTree(pdfDict2, name, 0);
        }

        return null;
    }

    private object? NameTree(PdfDict node, string name, int depth)
    {
        if (depth > 32)
        {
            return null;
        }

        if (_file.Get(node, "Names") is List<object> list)
        {
            for (int i = 0; i + 1 < list.Count; i += 2)
            {
                if (PdfFile.TextString(_file.Resolve(list[i])) == name)
                {
                    return list[i + 1];
                }
            }
        }

        if (_file.Get(node, "Kids") is List<object> list2)
        {
            foreach (object item in list2)
            {
                if (_file.Resolve(item) is PdfDict pdfDict
                    && (!(_file.Get(pdfDict, "Limits") is List<object> { Count: 2 } list3)
                        || (string.CompareOrdinal(name, PdfFile.TextString(_file.Resolve(list3[0]))) >= 0
                            && string.CompareOrdinal(name, PdfFile.TextString(_file.Resolve(list3[1]))) <= 0)))
                {
                    object obj = NameTree(pdfDict, name, depth + 1);
                    if (obj != null)
                    {
                        return obj;
                    }
                }
            }
        }

        return null;
    }

    public List<PdfOutlineItem> Outline()
    {
        PdfDict d = _file.Get(_file.Trailer, "Root") as PdfDict;
        PdfDict pdfDict = _file.Dict(d, "Outlines");
        HashSet<object> visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        try
        {
            return (pdfDict != null && pdfDict.ContainsKey("First")) ? Level(pdfDict["First"], 0) : new List<PdfOutlineItem>();
        }
        catch (Exception ex) when (!(ex is OutOfMemoryException))
        {
            return new List<PdfOutlineItem>();
        }

        List<PdfOutlineItem> Level(object? first, int depth)
        {
            List<PdfOutlineItem> list = new List<PdfOutlineItem>();
            PdfDict pdfDict2 = _file.Resolve(first) as PdfDict;
            while (pdfDict2 != null && depth < 32 && visited.Add(pdfDict2) && list.Count < 10000)
            {
                string title = PdfFile.TextString(_file.Get(pdfDict2, "Title")).Trim();
                int page;
                float? top;
                if (!pdfDict2.ContainsKey("Dest"))
                {
                    (page, top) = ActionTarget(_file.Dict(pdfDict2, "A"));
                }
                else
                {
                    (page, top) = ResolveDest(pdfDict2["Dest"]);
                }

                list.Add(new PdfOutlineItem(
                    title,
                    page,
                    top,
                    pdfDict2.ContainsKey("First") ? Level(pdfDict2["First"], depth + 1) : new List<PdfOutlineItem>()));
                pdfDict2 = _file.Resolve(pdfDict2.TryGetValue("Next", out object value) ? value : null) as PdfDict;
            }

            return list;
        }
    }

    private (int, float?) ActionTarget(PdfDict? a)
    {
        if (a == null)
        {
            return (-1, null);
        }

        return ((_file.Get(a, "S") as PdfName)?.Value == "GoTo" && a.ContainsKey("D")) ? ResolveDest(a["D"]) : (-1, null);
    }

    public List<PdfLink> Links(int page)
    {
        List<PdfLink> list = new List<PdfLink>();
        if (page < 0 || page >= _pages.Count)
        {
            return list;
        }

        if (!(_file.Get(_pages[page], "Annots") is List<object> list2))
        {
            return list;
        }

        PageGeometry g = Geometry(page);
        foreach (object item in list2)
        {
            if (!(_file.Resolve(item) is PdfDict pdfDict)
                || (_file.Get(pdfDict, "Subtype") as PdfName)?.Value != "Link"
                || !(_file.Get(pdfDict, "Rect") is List<object> { Count: >= 4 } list3))
            {
                continue;
            }

            double[] array = list3.Select((object x) => PdfFile.Num(_file.Resolve(x))).ToArray();
            RectangleF bounds = ToDisplay(
                g,
                Math.Min(array[0], array[2]),
                Math.Min(array[1], array[3]),
                Math.Max(array[0], array[2]),
                Math.Max(array[1], array[3]));
            PdfDict pdfDict2 = _file.Dict(pdfDict, "A");
            string text = (_file.Get(pdfDict2, "S") as PdfName)?.Value;
            if (text == "URI")
            {
                list.Add(new PdfLink(bounds, PdfFile.TextString(_file.Get(pdfDict2, "URI")), -1, null));
                continue;
            }

            int num;
            float? top;
            if (pdfDict.ContainsKey("Dest"))
            {
                (num, top) = ResolveDest(pdfDict["Dest"]);
            }
            else
            {
                (num, top) = ActionTarget(pdfDict2);
            }

            if (num >= 0)
            {
                list.Add(new PdfLink(bounds, null, num, top));
            }
        }

        return list;
    }
}
