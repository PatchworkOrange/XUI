using System.Text;

namespace XUI.Pdf;

internal sealed class PdfFont
{
    private readonly Dictionary<int, string> _toUnicode = new Dictionary<int, string>();

    private readonly List<(int Bytes, int Lo, int Hi)> _codespace = new List<(int, int, int)>();

    private readonly string?[] _simpleMap = new string[256];

    private readonly Dictionary<int, double> _widths = new Dictionary<int, double>();

    private double _defaultWidth = 500.0;

    private bool _composite;

    private bool _utf16Codes;

    private double _fontMatrixScale = 0.001;

    public double Ascent { get; private set; } = 0.78;

    public double Descent { get; private set; } = -0.22;

    public bool IsVertical
 { get; private set; }

    public static PdfFont Load(PdfFile f, PdfDict? fd)
    {
        PdfFont pdfFont = new PdfFont();
        if (fd == null)
        {
            pdfFont.FillStandard(null, null);
            return pdfFont;
        }

        string text = (f.Get(fd, "Subtype") as PdfName)?.Value ?? "";
        string text2 = (f.Get(fd, "BaseFont") as PdfName)?.Value ?? "";
        if (f.Get(fd, "ToUnicode") is PdfStream s)
        {
            pdfFont.ParseCMap(f.Decode(s));
        }

        if (text == "Type0")
        {
            pdfFont._composite = true;
            object obj = f.Get(fd, "Encoding");
            string text3 = (obj as PdfName)?.Value ?? "";
            pdfFont.IsVertical = text3.EndsWith("-V", StringComparison.Ordinal);
            pdfFont._utf16Codes = text3.Contains("UCS2", StringComparison.Ordinal) || text3.Contains("UTF16", StringComparison.Ordinal);
            if (obj is PdfStream s2)
            {
                pdfFont.ParseCodespace(f.Decode(s2));
            }

            if (pdfFont._codespace.Count == 0)
            {
                pdfFont._codespace.Add((2, 0, 65535));
            }

            if (f.Get(fd, "DescendantFonts") is List<object> { Count: > 0 } list && f.Resolve(list[0]) is PdfDict pdfDict)
            {
                pdfFont._defaultWidth = (pdfDict.ContainsKey("DW") ? PdfFile.Num(f.Get(pdfDict, "DW")) : 1000.0);
                if (f.Get(pdfDict, "W") is List<object> w)
                {
                    pdfFont.ParseCidWidths(f, w);
                }

                pdfFont.ReadDescriptor(f, f.Dict(pdfDict, "FontDescriptor"));
            }

            return pdfFont;
        }

        if (text == "Type3" && f.Get(fd, "FontMatrix") is List<object> { Count: >= 1 } list2)
        {
            pdfFont._fontMatrixScale = Math.Abs(PdfFile.Num(f.Resolve(list2[0])));
        }

        pdfFont.ReadDescriptor(f, f.Dict(fd, "FontDescriptor"));
        if (f.Get(fd, "Widths") is List<object> list3)
        {
            int num = (int)PdfFile.Num(f.Get(fd, "FirstChar"));
            for (int i = 0; i < list3.Count; i++)
            {
                pdfFont._widths[num + i] = PdfFile.Num(f.Resolve(list3[i]));
            }

            PdfDict pdfDict2 = f.Dict(fd, "FontDescriptor");
            if (pdfDict2 != null && pdfDict2.ContainsKey("MissingWidth"))
            {
                pdfFont._defaultWidth = PdfFile.Num(f.Get(pdfDict2, "MissingWidth"));
            }
        }
        else
        {
            pdfFont.FillStandardWidths(text2);
        }

        object obj2 = f.Get(fd, "Encoding");
        string text4 = (obj2 as PdfName)?.Value;
        List<object> diffs = null;
        if (obj2 is PdfDict d)
        {
            text4 = (f.Get(d, "BaseEncoding") as PdfName)?.Value;
            diffs = f.Get(d, "Differences") as List<object>;
        }

        bool flag = text2.Contains("Symbol", StringComparison.Ordinal) || text2.Contains("Dingbats", StringComparison.Ordinal);
        pdfFont.FillStandard((flag && text4 == null) ? "Symbol" : text4, diffs);
        return pdfFont;
    }

    private void ReadDescriptor(PdfFile f, PdfDict? desc)
    {
        if (desc != null)
        {
            double num = PdfFile.Num(f.Get(desc, "Ascent"));
            double num2 = PdfFile.Num(f.Get(desc, "Descent"));
            if (num > 0.0 && num < 2000.0)
            {
                Ascent = num / 1000.0;
            }

            if (num2 < 0.0 && num2 > -1000.0)
            {
                Descent = num2 / 1000.0;
            }
        }
    }

    private void FillStandard(string? encoding, List<object?>? diffs)
    {
        if (1 == 0)
        {
        }

        string[] array = encoding switch
        {
            "MacRomanEncoding" => PdfEncodings.MacRoman,
            "StandardEncoding" => PdfEncodings.Standard,
            "Symbol" => null,
            _ => PdfEncodings.WinAnsi,
        };
        if (1 == 0)
        {
        }

        string[] array2 = array;
        for (int i = 0; i < 256; i++)
        {
            _simpleMap[i] = ((array2 != null) ? array2[i] : null);
        }

        if (diffs == null)
        {
            return;
        }

        int num = 0;
        foreach (object diff in diffs)
        {
            if (diff is long num2)
            {
                num = (int)num2;
            }
            else if (diff is PdfName pdfName)
            {
                if (num >= 0 && num < 256)
                {
                    _simpleMap[num] = PdfEncodings.GlyphToUnicode(pdfName.Value);
                }

                num++;
            }
        }
    }

    private void FillStandardWidths(string baseFont)
    {
        string text = (baseFont.Contains('+') ? baseFont.Substring(baseFont.IndexOf('+') + 1) : baseFont);
        int[] array = PdfEncodings.StandardWidths(text);
        if (array != null)
        {
            for (int i = 0; i < array.Length; i++)
            {
                _widths[32 + i] = array[i];
            }

            _defaultWidth = (text.StartsWith("Courier", StringComparison.Ordinal) ? 600 : 500);
        }
    }

    private void ParseCidWidths(PdfFile f, List<object?> w)
    {
        int num = 0;
        while (num < w.Count)
        {
            object obj = f.Resolve(w[num]);
            if (!(obj is long) && !(obj is double))
            {
                num++;
                continue;
            }

            int num2 = (int)PdfFile.Num(f.Resolve(w[num]));
            if (num + 1 < w.Count && f.Resolve(w[num + 1]) is List<object> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    _widths[num2 + i] = PdfFile.Num(f.Resolve(list[i]));
                }

                num += 2;
                continue;
            }

            if (num + 2 < w.Count)
            {
                int num3 = (int)PdfFile.Num(f.Resolve(w[num + 1]));
                double value = PdfFile.Num(f.Resolve(w[num + 2]));
                for (int j = num2; j <= num3 && j - num2 < 65536; j++)
                {
                    _widths[j] = value;
                }

                num += 3;
                continue;
            }

            break;
        }
    }

    private void ParseCodespace(byte[] data)
    {
        PdfLexer pdfLexer = new PdfLexer(data);
        List<object> list = new List<object>();
        while (true)
        {
            object obj = pdfLexer.Next();
            if (obj == null)
            {
                break;
            }

            if (obj is PdfKeyword { Value: "endcodespacerange" })
            {
                for (int i = 0; i + 1 < list.Count; i += 2)
                {
                    if (list[i] is PdfString pdfString && list[i + 1] is PdfString pdfString2)
                    {
                        _codespace.Add((pdfString.Bytes.Length, ToInt(pdfString.Bytes), ToInt(pdfString2.Bytes)));
                    }
                }

                list.Clear();
            }
            else if (obj is PdfKeyword { Value: "begincodespacerange" })
            {
                list.Clear();
            }
            else
            {
                list.Add(obj);
            }
        }
    }

    private void ParseCMap(byte[] data)
    {
        ParseCodespace(data);
        PdfLexer pdfLexer = new PdfLexer(data);
        List<object> list = new List<object>();
        string text = "";
        while (true)
        {
            object obj = pdfLexer.Next();
            if (obj == null)
            {
                break;
            }

            if (obj is PdfKeyword pdfKeyword)
            {
                switch (pdfKeyword.Value)
                {
                    case "beginbfchar":
                        text = "char";
                        list.Clear();
                        break;
                    case "beginbfrange":
                        text = "range";
                        list.Clear();
                        break;
                    case "endbfchar":
                        {
                            for (int i = 0; i + 1 < list.Count; i += 2)
                            {
                                if (list[i] is PdfString pdfString && list[i + 1] is PdfString pdfString2)
                                {
                                    _toUnicode[ToInt(pdfString.Bytes)] = Utf16(pdfString2.Bytes);
                                }
                                else if (list[i] is PdfString pdfString3 && list[i + 1] is PdfName pdfName)
                                {
                                    _toUnicode[ToInt(pdfString3.Bytes)] = PdfEncodings.GlyphToUnicode(pdfName.Value) ?? "";
                                }
                            }

                            text = "";
                            list.Clear();
                            break;
                        }

                    case "endbfrange":
                        {
                            for (int j = 0; j + 2 < list.Count; j += 3)
                            {
                                if (!(list[j] is PdfString pdfString4) || !(list[j + 1] is PdfString pdfString5))
                                {
                                    continue;
                                }

                                int num = ToInt(pdfString4.Bytes);
                                int num2 = ToInt(pdfString5.Bytes);
                                if (num2 - num > 65535)
                                {
                                    continue;
                                }

                                if (list[j + 2] is PdfString pdfString6)
                                {
                                    byte[] array = (byte[])pdfString6.Bytes.Clone();
                                    for (int k = num; k <= num2; k++)
                                    {
                                        _toUnicode[k] = Utf16(array);
                                        int num3 = array.Length - 1;
                                        while (num3 >= 0 && ++array[num3] == 0)
                                        {
                                            num3--;
                                        }
                                    }
                                }
                                else
                                {
                                    if (!(list[j + 2] is List<object> list3))
                                    {
                                        continue;
                                    }

                                    for (int l = num; l <= num2 && l - num < list3.Count; l++)
                                    {
                                        if (list3[l - num] is PdfString pdfString7)
                                        {
                                            _toUnicode[l] = Utf16(pdfString7.Bytes);
                                        }
                                    }
                                }
                            }

                            text = "";
                            list.Clear();
                            break;
                        }

                    case "[":
                        {
                            List<object> list2 = new List<object>();
                            while (true)
                            {
                                object obj2 = pdfLexer.Next();
                                if (obj2 == null || (obj2 is PdfKeyword pdfKeyword2 && pdfKeyword2.Value == "]"))
                                {
                                    break;
                                }

                                list2.Add(obj2);
                            }

                            list.Add(list2);
                            break;
                        }

                    default:
                        if (text.Length == 0)
                        {
                            list.Clear();
                        }

                        break;
                }
            }
            else
            {
                list.Add(obj);
            }
        }
    }

    private static int ToInt(byte[] b)
    {
        int num = 0;
        foreach (byte item in b.Take(4))
        {
            num = (num << 8) | item;
        }

        return num;
    }

    private static string Utf16(byte[] b)
    {
        if (b.Length == 1)
        {
            char c = (char)b[0];
            return c.ToString();
        }

        try
        {
            return Encoding.BigEndianUnicode.GetString(b, 0, b.Length & -2);
        }
        catch (ArgumentException)
        {
            return "";
        }
    }

    public IEnumerable<(string Text, double Width, bool IsSpace)> Decode(byte[] s)
    {
        if (!_composite)
        {
            foreach (byte b in s)
            {
                object obj;
                if (!_toUnicode.TryGetValue(b, out string u))
                {
                    obj = _simpleMap[b];
                    if (obj == null)
                    {
                        if (b < 32)
                        {
                            obj = "";
                        }
                        else
                        {
                            char c = (char)b;
                            obj = c.ToString();
                        }
                    }
                }
                else
                {
                    obj = u;
                }

                string text = (string)obj;
                double w = (_widths.TryGetValue(b, out var wv) ? wv : _defaultWidth) * _fontMatrixScale;
                if (_fontMatrixScale != 0.001 && !_widths.ContainsKey(b))
                {
                    w = 0.5;
                }

                yield return (Text: text, Width: w, IsSpace: b == 32);
                u = null;
            }

            yield break;
        }

        int i2 = 0;
        while (i2 < s.Length)
        {
            int len = CodeLength(s, i2);
            int code = 0;
            for (int k = 0; k < len && i2 + k < s.Length; k++)
            {
                code = (code << 8) | s[i2 + k];
            }

            i2 += len;
            string text2;
            if (_toUnicode.TryGetValue(code, out string u2))
            {
                text2 = u2;
            }
            else
            {
                text2 = (_utf16Codes ? char.ConvertFromUtf32(Math.Clamp(code, 0, 55295)) : "");
            }

            double w2 = (_widths.TryGetValue(code, out var wv2) ? wv2 : _defaultWidth) / 1000.0;
            yield return (Text: text2, Width: w2, IsSpace: len == 1 && code == 32);
            u2 = null;
        }
    }

    private int CodeLength(byte[] s, int i)
    {
        foreach (int len in from x in _codespace.Select(((int Bytes, int Lo, int Hi) c) => c.Bytes).Distinct()
                            orderby x
                            select x)
        {
            if (i + len <= s.Length)
            {
                int v = 0;
                for (int num = 0; num < len; num++)
                {
                    v = (v << 8) | s[i + num];
                }

                if (_codespace.Any(((int Bytes, int Lo, int Hi) c) => c.Bytes == len && v >= c.Lo && v <= c.Hi))
                {
                    return len;
                }
            }
        }

        return Math.Min(2, s.Length - i);
    }
}
