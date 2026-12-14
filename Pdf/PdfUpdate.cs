using System.Globalization;
using System.Text;

namespace XUI.Pdf;

internal sealed class PdfUpdate(PdfFile file)
{
    private readonly SortedDictionary<int, (int Gen, object Obj)> _objs = new SortedDictionary<int, (int, object)>();

    private int _next = file.NextObjectNumber;

    private PdfRef? _helvetica;

    private PdfRef? _zapf;

    private PdfRef? _helveticaBold;

    public PdfFile File => file;

    public bool IsEmpty => _objs.Count == 0;

    public PdfRef Helvetica => _helvetica ?? (_helvetica = Add(new PdfDict
    {
        ["Type"] = new PdfName("Font"),
        ["Subtype"] = new PdfName("Type1"),
        ["BaseFont"] = new PdfName("Helvetica"),
        ["Encoding"] = new PdfName("WinAnsiEncoding")
    }));

    public PdfRef HelveticaBold => _helveticaBold ?? (_helveticaBold = Add(new PdfDict
    {
        ["Type"] = new PdfName("Font"),
        ["Subtype"] = new PdfName("Type1"),
        ["BaseFont"] = new PdfName("Helvetica-Bold"),
        ["Encoding"] = new PdfName("WinAnsiEncoding")
    }));

    public PdfRef ZapfDingbats => _zapf ?? (_zapf = Add(new PdfDict
    {
        ["Type"] = new PdfName("Font"),
        ["Subtype"] = new PdfName("Type1"),
        ["BaseFont"] = new PdfName("ZapfDingbats")
    }));

    public PdfRef Add(object obj)
    {
        PdfRef pdfRef = new PdfRef(_next++, 0);
        _objs[pdfRef.Num] = (0, obj);
        return pdfRef;
    }

    public void Set(PdfRef r, object obj)
    {
        _objs[r.Num] = (r.Gen, obj);
    }

    public PdfDict Edit(PdfRef r)
    {
        if (_objs.TryGetValue(r.Num, out (int, object) value) && value.Item2 is PdfDict result)
        {
            return result;
        }

        PdfDict pdfDict = new PdfDict();
        if (file.Resolve(r) is PdfDict pdfDict2)
        {
            foreach (KeyValuePair<string, object> item in pdfDict2)
            {
                pdfDict[item.Key] = item.Value;
            }
        }

        _objs[r.Num] = (r.Gen, pdfDict);
        return pdfDict;
    }

    public object? Current(object? o)
    {
        (int, object) value;
        return (o is PdfRef pdfRef && _objs.TryGetValue(pdfRef.Num, out value)) ? value.Item2 : file.Resolve(o);
    }

    public byte[] Write()
    {
        byte[] data = file.Data;
        MemoryStream ms = new MemoryStream(data.Length + 4096);
        try
        {
            ms.Write(data);
            if (data.Length != 0)
            {
                byte b = data[^1];
                if (b != 10 && b != 13)
                {
                    W("\n");
                }
            }

            SortedDictionary<int, (long, int)> sortedDictionary = new SortedDictionary<int, (long, int)>();
            foreach (KeyValuePair<int, (int, object)> obj in _objs)
            {
                obj.Deconstruct(out var key, out var value);
                (int, object) tuple = value;
                int num = key;
                int item = tuple.Item1;
                object item2 = tuple.Item2;
                sortedDictionary[num] = (ms.Position, item);
                W($"{num} {item} obj\n");
                if (item2 is PdfStream pdfStream)
                {
                    byte[] array = ((file.Crypt != null) ? file.Crypt.EncryptStream(pdfStream.Raw, num, item) : pdfStream.Raw);
                    PdfDict pdfDict = (PdfDict)Prepare(pdfStream.Dict, num, item);
                    pdfDict["Length"] = (long)array.Length;
                    W(PdfFile.Serialize(pdfDict));
                    W("\nstream\n");
                    ms.Write(array);
                    W("\nendstream");
                }
                else
                {
                    W(PdfFile.Serialize(Prepare(item2, num, item)));
                }

                W("\nendobj\n");
            }

            PdfDict pdfDict2 = new PdfDict();
            string[] array2 = new string[4] { "Root", "Info", "ID", "Encrypt" };
            foreach (string key2 in array2)
            {
                if (file.Trailer.TryGetValue(key2, out object value2))
                {
                    pdfDict2[key2] = value2;
                }
            }

            if (file.LastXref >= 0)
            {
                pdfDict2["Prev"] = file.LastXref;
            }

            long position = ms.Position;
            if (file.LastXrefIsStream)
            {
                int num2 = _next++;
                sortedDictionary[num2] = (position, 0);
                int num3 = Math.Max(num2 + 1, file.NextObjectNumber);
                List<byte> list = new List<byte>();
                List<object> list2 = new List<object>();
                foreach (var item3 in Runs(sortedDictionary.Keys))
                {
                    list2.Add((long)item3.Start);
                    list2.Add((long)item3.Count);
                    var (j, _) = item3;
                    for (; j < item3.Start + item3.Count; j++)
                    {
                        var (num4, num5) = sortedDictionary[j];
                        list.Add(1);
                        list.AddRange(new byte[4]
                        {
                            (byte)(num4 >> 24),
                            (byte)(num4 >> 16),
                            (byte)(num4 >> 8),
                            (byte)num4
                        });
                        list.AddRange(new byte[2]
                        {
                            (byte)(num5 >> 8),
                            (byte)num5
                        });
                    }
                }

                pdfDict2["Type"] = new PdfName("XRef");
                pdfDict2["Size"] = (long)num3;
                pdfDict2["W"] = new List<object> { 1L, 4L, 2L };
                pdfDict2["Index"] = list2;
                pdfDict2["Length"] = (long)list.Count;
                W($"{num2} 0 obj\n{PdfFile.Serialize(pdfDict2)}\nstream\n");
                ms.Write(list.ToArray());
                W("\nendstream\nendobj\n");
            }
            else
            {
                int num6 = Math.Max(_next, file.NextObjectNumber);
                W("xref\n");
                foreach (var item4 in Runs(sortedDictionary.Keys))
                {
                    W($"{item4.Start} {item4.Count}\n");
                    var (k, _) = item4;
                    for (; k < item4.Start + item4.Count; k++)
                    {
                        W($"{sortedDictionary[k].Item1:D10} {sortedDictionary[k].Item2:D5} n \n");
                    }
                }

                pdfDict2["Size"] = (long)num6;
                W("trailer\n" + PdfFile.Serialize(pdfDict2) + "\n");
            }

            W($"startxref\n{position}\n%%EOF\n");
            return ms.ToArray();
        }
        finally
        {
            if (ms != null)
            {
                ((IDisposable)ms).Dispose();
            }
        }

        void W(string s)
        {
            ms.Write(Encoding.Latin1.GetBytes(s));
        }
    }

    private static IEnumerable<(int Start, int Count)> Runs(IEnumerable<int> sorted)
    {
        int start = -1;
        int count = 0;
        foreach (int n in sorted)
        {
            if (count > 0 && n == start + count)
            {
                count++;
                continue;
            }

            if (count > 0)
            {
                yield return (Start: start, Count: count);
            }

            start = n;
            count = 1;
        }

        if (count > 0)
        {
            yield return (Start: start, Count: count);
        }
    }

    private object? Prepare(object? o, int num, int gen)
    {
        if (1 == 0)
        {
        }

        object result;
        if (o is PdfString pdfString)
        {
            result = new PdfString((file.Crypt != null) ? file.Crypt.EncryptString(pdfString.Bytes, num, gen) : pdfString.Bytes);
        }
        else if (o is List<object> source)
        {
            result = source.Select((object x) => Prepare(x, num, gen)).ToList();
        }
        else
        {
            result = ((!(o is PdfDict d)) ? o : Copy(d, (object? x) => Prepare(x, num, gen)));
        }

        if (1 == 0)
        {
        }

        return result;
    }

    private static PdfDict Copy(PdfDict d, Func<object?, object?> map)
    {
        PdfDict pdfDict = new PdfDict();
        foreach (KeyValuePair<string, object> item in d)
        {
            pdfDict[item.Key] = map(item.Value);
        }

        return pdfDict;
    }

    public static PdfString Text(string s)
    {
        if (s.All((char ch) =>
        {
            bool flag;
            switch (ch)
            {
                case '\t':
                case '\n':
                case '\r':
                case ' ':
                case '!':
                case '"':
                case '#':
                case '$':
                case '%':
                case '&':
                case '\'':
                case '(':
                case ')':
                case '*':
                case '+':
                case ',':
                case '-':
                case '.':
                case '/':
                case '0':
                case '1':
                case '2':
                case '3':
                case '4':
                case '5':
                case '6':
                case '7':
                case '8':
                case '9':
                case ':':
                case ';':
                case '<':
                case '=':
                case '>':
                case '?':
                case '@':
                case 'A':
                case 'B':
                case 'C':
                case 'D':
                case 'E':
                case 'F':
                case 'G':
                case 'H':
                case 'I':
                case 'J':
                case 'K':
                case 'L':
                case 'M':
                case 'N':
                case 'O':
                case 'P':
                case 'Q':
                case 'R':
                case 'S':
                case 'T':
                case 'U':
                case 'V':
                case 'W':
                case 'X':
                case 'Y':
                case 'Z':
                case '[':
                case '\\':
                case ']':
                case '^':
                case '_':
                case '`':
                case 'a':
                case 'b':
                case 'c':
                case 'd':
                case 'e':
                case 'f':
                case 'g':
                case 'h':
                case 'i':
                case 'j':
                case 'k':
                case 'l':
                case 'm':
                case 'n':
                case 'o':
                case 'p':
                case 'q':
                case 'r':
                case 's':
                case 't':
                case 'u':
                case 'v':
                case 'w':
                case 'x':
                case 'y':
                case 'z':
                case '{':
                case '|':
                case '}':
                case '~':
                    flag = true;
                    break;
                default:
                    flag = false;
                    break;
            }

            return flag || (ch >= '\u00a0' && ch <= 'ÿ');
        }))
        {
            return new PdfString(Encoding.Latin1.GetBytes(s));
        }

        byte b = 254;
        byte b2 = byte.MaxValue;
        byte[] bytes = Encoding.BigEndianUnicode.GetBytes(s);
        int num = 0;
        byte[] array = new byte[2 + bytes.Length];
        array[num] = b;
        num++;
        array[num] = b2;
        num++;
        ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(bytes);
        readOnlySpan.CopyTo(new Span<byte>(array).Slice(num, readOnlySpan.Length));
        num += readOnlySpan.Length;
        return new PdfString(array);
    }

    public static PdfString Date(DateTime t)
    {
        TimeSpan utcOffset = TimeZoneInfo.Local.GetUtcOffset(t);
        string text = ((utcOffset == TimeSpan.Zero)
            ? "Z"
            : $"{(char)((utcOffset < TimeSpan.Zero) ? 45 : 43)}{Math.Abs(utcOffset.Hours):D2}'{Math.Abs(utcOffset.Minutes):D2}'");
        return new PdfString(Encoding.ASCII.GetBytes("D:" + t.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + text));
    }

    public static List<object?> Nums(params double[] v)
    {
        return ((IEnumerable<double>)v).Select((Func<double, object>)((double x) => Math.Round(x, 3))).ToList();
    }

    public static PdfStream Form(double[] bbox, string content, PdfDict? resources)
    {
        PdfDict pdfDict = new PdfDict
        {
            ["Type"] = new PdfName("XObject"),
            ["Subtype"] = new PdfName("Form"),
            ["BBox"] = Nums(bbox)
        };
        if (resources != null)
        {
            pdfDict["Resources"] = resources;
        }

        return new PdfStream(pdfDict, Encoding.Latin1.GetBytes(content));
    }
}
