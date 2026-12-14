using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace XUI.Pdf;

internal sealed class PdfFile
{
    private readonly byte[] _data;

    private readonly Dictionary<int, (long Offset, int Gen)> _offsets = new Dictionary<int, (long, int)>();

    private readonly Dictionary<int, (int Stream, int Index)> _compressed = new Dictionary<int, (int, int)>();

    private readonly Dictionary<int, object?> _cache = new Dictionary<int, object>();

    private readonly Dictionary<int, Dictionary<int, object?>> _objStreams = new Dictionary<int, Dictionary<int, object>>();

    internal PdfCrypt? Crypt;

    public PdfDict Trailer { get; private set; } = new PdfDict();

    internal byte[] Data => _data;

    internal long LastXref { get; private set; } = -1L;

    internal bool LastXrefIsStream
 { get; private set; }

    internal bool WasReconstructed
 { get; private set; }

    internal int NextObjectNumber
    {
        get
        {
            object value;
            return Math.Max(
                (int)Num(Trailer.TryGetValue("Size", out value) ? value : ((object)0L)),
                Math.Max((_offsets.Count != 0) ? _offsets.Keys.Max() : 0, (_compressed.Count != 0) ? _compressed.Keys.Max() : 0) + 1);
        }
    }

    public PdfFile(byte[] data, string? password)
    {
        _data = data;
        try
        {
            ReadXrefChain();
        }
        catch (Exception ex) when (!(ex is OutOfMemoryException))
        {
            _offsets.Clear();
            _compressed.Clear();
        }

        if ((_offsets.Count == 0 && _compressed.Count == 0) || !(Get(Trailer, "Root") is PdfDict))
        {
            Reconstruct();
        }

        if (Get(Trailer, "Encrypt") is PdfDict enc)
        {
            Crypt = PdfCrypt.Create(enc, Trailer, password);
        }
    }

    private void ReadXrefChain()
    {
        int num = FindStartXref();
        HashSet<long> hashSet = new HashSet<long>();
        long num2 = num;
        bool flag = true;
        while (num2 > 0 && num2 < _data.Length && hashSet.Add(num2))
        {
            PdfLexer pdfLexer = new PdfLexer(_data, (int)num2);
            pdfLexer.SkipWhite();
            PdfDict pdfDict = ((!Matches(pdfLexer.Pos, "xref")) ? ReadXrefStream((int)num2) : ReadXrefTable(pdfLexer));
            if (flag)
            {
                Trailer = pdfDict;
                flag = false;
                LastXref = num;
                LastXrefIsStream = !Matches(pdfLexer.Pos, "xref");
            }
            else
            {
                foreach (KeyValuePair<string, object> item in pdfDict)
                {
                    Trailer.TryAdd(item.Key, item.Value);
                }
            }

            if (pdfDict.TryGetValue("XRefStm", out object value) && value is long num3 && hashSet.Add(num3))
            {
                ReadXrefStream((int)num3);
            }

            num2 = ((pdfDict.TryGetValue("Prev", out object value2) && value2 is long num4) ? num4 : 0);
        }
    }

    private int FindStartXref()
    {
        string text = Encoding.ASCII.GetString(_data, Math.Max(0, _data.Length - 2048), Math.Min(2048, _data.Length));
        int num = text.LastIndexOf("startxref", StringComparison.Ordinal);
        if (num < 0)
        {
            throw new FormatException("startxref not found");
        }

        PdfLexer pdfLexer = new PdfLexer(_data, Math.Max(0, _data.Length - 2048) + num + 9);
        if (!(pdfLexer.Next() is long num2))
        {
            throw new FormatException("bad startxref");
        }

        return (int)num2;
    }

    private bool Matches(int pos, string s)
    {
        if (pos + s.Length > _data.Length)
        {
            return false;
        }

        for (int i = 0; i < s.Length; i++)
        {
            if (_data[pos + i] != s[i])
            {
                return false;
            }
        }

        return true;
    }

    private PdfDict ReadXrefTable(PdfLexer lx)
    {
        lx.Pos += 4;
        long num2 = default;
        while (true)
        {
            int pos = lx.Pos;
            object obj = lx.Next();
            if (obj is PdfKeyword { Value: "trailer" })
            {
                break;
            }

            if (obj is long num)
            {
                object obj2 = lx.Next();
                int num3;
                if (obj2 is long)
                {
                    num2 = (long)obj2;
                    num3 = 1;
                }
                else
                {
                    num3 = 0;
                }

                if (num3 != 0)
                {
                    for (long num4 = 0L; num4 < num2; num4++)
                    {
                        object obj3 = lx.Next();
                        object obj4 = lx.Next();
                        object obj5 = lx.Next();
                        int key = (int)(num + num4);
                        if (obj3 is long num5
                            && obj4 is long num6
                            && obj5 is PdfKeyword { Value: "n" }
                            && num5 > 0
                            && !_offsets.ContainsKey(key)
                            && !_compressed.ContainsKey(key))
                        {
                            _offsets[key] = (num5, (int)num6);
                        }
                        else if (obj5 is PdfKeyword { Value: "f" } && !_offsets.ContainsKey(key))
                        {
                            _offsets.TryAdd(key, (0L, 0));
                        }
                    }

                    continue;
                }
            }

            lx.Pos = pos;
            break;
        }

        return (lx.ReadObject() as PdfDict) ?? new PdfDict();
    }

    private PdfDict ReadXrefStream(int offset)
    {
        object item = ParseIndirectAt(offset).Obj;
        if (!(item is PdfStream pdfStream))
        {
            throw new FormatException("bad xref stream");
        }

        byte[] data = Decode(pdfStream, encrypted: false);
        List<object> obj = Get(pdfStream.Dict, "W") as List<object>;
        int[] w = ((obj != null) ? obj.Select((object x) => (int)Num(x)).ToArray() : null) ?? new int[3] { 1, 2, 1 };
        List<object> obj2 = Get(pdfStream.Dict, "Index") as List<object>;
        object obj3 = ((obj2 != null) ? obj2.Select((object x) => (int)Num(x)).ToList() : null);
        if (obj3 == null)
        {
            int num = 2;
            obj3 = new List<int>(num);
            CollectionsMarshal.SetCount((List<int>)obj3, num);
            Span<int> span = CollectionsMarshal.AsSpan((List<int>?)obj3);
            span[0] = 0;
            span[1] = (int)Num(Get(pdfStream.Dict, "Size"));
        }

        List<int> list = (List<int>)obj3;
        int num2 = w.Sum();
        int p = 0;
        for (int num3 = 0; num3 + 1 < list.Count; num3 += 2)
        {
            int num4 = 0;
            while (num4 < list[num3 + 1] && p + num2 <= data.Length)
            {
                long num5 = ((w[0] == 0) ? 1 : Field(0));
                int key = list[num3] + num4;
                if (!_offsets.ContainsKey(key) && !_compressed.ContainsKey(key))
                {
                    switch (num5)
                    {
                        case 1L:
                            _offsets[key] = (Field(1), (int)((w.Length > 2 && w[2] > 0) ? Field(2) : 0));
                            break;
                        case 2L:
                            _compressed[key] = ((int)Field(1), (int)Field(2));
                            break;
                        default:
                            _offsets[key] = (0L, 0);
                            break;
                    }
                }

                num4++;
                p += num2;
            }
        }

        return pdfStream.Dict;
        long Field(int f)
        {
            long num6 = 0L;
            int num7 = p + w.Take(f).Sum();
            for (int i = 0; i < w[f]; i++)
            {
                num6 = (num6 << 8) | data[num7 + i];
            }

            return num6;
        }
    }

    private void Reconstruct()
    {
        _offsets.Clear();
        _compressed.Clear();
        _cache.Clear();
        WasReconstructed = true;
        LastXref = -1L;
        for (int i = 0; i < _data.Length - 4; i++)
        {
            if (_data[i] == 111 && Matches(i, "obj") && i != 0 && PdfLexer.IsWhite(_data[i - 1]))
            {
                int num = i - 1;
                while (num > 0 && PdfLexer.IsWhite(_data[num]))
                {
                    num--;
                }

                int num2 = num + 1;
                while (num >= 0 && char.IsDigit((char)_data[num]))
                {
                    num--;
                }

                int num3 = num + 1;
                while (num > 0 && PdfLexer.IsWhite(_data[num]))
                {
                    num--;
                }

                int num4 = num + 1;
                while (num >= 0 && char.IsDigit((char)_data[num]))
                {
                    num--;
                }

                int num5 = num + 1;
                if (num3 < num2
                    && num5 < num4
                    && int.TryParse(Encoding.ASCII.GetString(_data, num5, num4 - num5), out var result)
                    && int.TryParse(Encoding.ASCII.GetString(_data, num3, num2 - num3), out var result2))
                {
                    _offsets[result] = (num5, result2);
                }
            }
        }

        string text = Encoding.Latin1.GetString(_data);
        int num6 = text.LastIndexOf("trailer", StringComparison.Ordinal);
        if (num6 >= 0 && new PdfLexer(_data, num6 + 7).ReadObject() is PdfDict trailer)
        {
            Trailer = trailer;
        }

        if (Get(Trailer, "Root") is PdfDict)
        {
            return;
        }

        foreach (int item in _offsets.Keys.ToList())
        {
            if (Resolve(new PdfRef(item, 0)) is PdfDict d && Get(d, "Type") is PdfName { Value: "Catalog" })
            {
                Trailer["Root"] = new PdfRef(item, 0);
                break;
            }
        }

        foreach (int item2 in _offsets.Keys.ToList())
        {
            if (Resolve(new PdfRef(item2, 0)) is PdfStream pdfStream && Get(pdfStream.Dict, "Type") is PdfName { Value: "ObjStm" })
            {
                IndexObjStream(item2, pdfStream);
            }
        }
    }

    private void IndexObjStream(int streamNum, PdfStream s)
    {
        byte[] data = Decode(s);
        int num = (int)Num(Get(s.Dict, "N"));
        PdfLexer pdfLexer = new PdfLexer(data);
        for (int i = 0; i < num; i++)
        {
            if (pdfLexer.Next() is long num2 && pdfLexer.Next() is long)
            {
                _compressed.TryAdd((int)num2, (streamNum, i));
            }
        }
    }

    private (PdfRef Ref, object? Obj) ParseIndirectAt(long offset)
    {
        PdfLexer pdfLexer = new PdfLexer(_data, (int)offset);
        object obj = pdfLexer.Next();
        object obj2 = pdfLexer.Next();
        object obj3 = pdfLexer.Next();
        if (!(obj is long num) || !(obj2 is long num2) || !(obj3 is PdfKeyword pdfKeyword) || !(pdfKeyword.Value == "obj"))
        {
            throw new FormatException($"no object at {offset}");
        }

        object obj4 = pdfLexer.ReadObject();
        int pos = pdfLexer.Pos;
        object obj5 = pdfLexer.Next();
        if (obj4 is PdfDict pdfDict && obj5 is PdfKeyword { Value: "stream" })
        {
            int num3 = pdfLexer.Pos;
            if (num3 < _data.Length && _data[num3] == 13)
            {
                num3++;
            }

            if (num3 < _data.Length && _data[num3] == 10)
            {
                num3++;
            }

            int num4 = -1;
            object obj6 = (pdfDict.TryGetValue("Length", out object value) ? value : null);
            if (obj6 is long num5)
            {
                num4 = (int)num5;
            }
            else if (obj6 is PdfRef pdfRef && pdfRef.Num != num)
            {
                num4 = (int)Num(Resolve(pdfRef));
            }

            if (num4 < 0 || num3 + num4 > _data.Length || !EndStreamNear(num3 + num4))
            {
                int num6 = IndexOf("endstream", num3);
                for (num4 = Math.Max(0, ((num6 < 0) ? _data.Length : num6) - num3); num4 > 0; num4--)
                {
                    byte b = _data[num3 + num4 - 1];
                    if (b != 10 && b != 13)
                    {
                        break;
                    }
                }
            }

            byte[] array = new byte[num4];
            Buffer.BlockCopy(_data, num3, array, 0, num4);
            return (Ref: new PdfRef((int)num, (int)num2), Obj: new PdfStream(pdfDict, array)
            {
                ObjNum = (int)num,
                Gen = (int)num2
            });
        }

        pdfLexer.Pos = pos;
        return (Ref: new PdfRef((int)num, (int)num2), Obj: obj4);
    }

    private bool EndStreamNear(int pos)
    {
        PdfLexer pdfLexer = new PdfLexer(_data, pos);
        return pdfLexer.Next() is PdfKeyword pdfKeyword && pdfKeyword.Value == "endstream";
    }

    private int IndexOf(string s, int from)
    {
        for (int i = from; i <= _data.Length - s.Length; i++)
        {
            if (Matches(i, s))
            {
                return i;
            }
        }

        return -1;
    }

    public object? Resolve(object? o, int depth = 0)
    {
        if (!(o is PdfRef pdfRef) || depth > 32)
        {
            return o;
        }

        if (_cache.TryGetValue(pdfRef.Num, out object value))
        {
            return value;
        }

        object obj = null;
        try
        {
            (long, int) value3;
            if (_compressed.TryGetValue(pdfRef.Num, out (int, int) value2))
            {
                obj = FromObjStream(value2.Item1, value2.Item2);
            }
            else if (_offsets.TryGetValue(pdfRef.Num, out value3) && value3.Item1 > 0)
            {
                object obj2 = ParseIndirectAt(value3.Item1).Obj;
                if (Crypt != null)
                {
                    obj2 = Crypt.DecryptObject(obj2, pdfRef.Num, pdfRef.Gen);
                }

                obj = obj2;
            }
        }
        catch (Exception ex) when (!(ex is OutOfMemoryException))
        {
            obj = null;
        }

        _cache[pdfRef.Num] = obj;
        return Resolve(obj, depth + 1);
    }

    private object? FromObjStream(int streamNum, int index)
    {
        if (!_objStreams.TryGetValue(streamNum, out Dictionary<int, object> value))
        {
            value = new Dictionary<int, object>();
            if (Resolve(new PdfRef(streamNum, 0)) is PdfStream pdfStream)
            {
                byte[] data = Decode(pdfStream);
                int num = (int)Num(Get(pdfStream.Dict, "N"));
                int num2 = (int)Num(Get(pdfStream.Dict, "First"));
                PdfLexer pdfLexer = new PdfLexer(data);
                List<(int, int)> list = new List<(int, int)>();
                for (int i = 0; i < num; i++)
                {
                    if (pdfLexer.Next() is long num3 && pdfLexer.Next() is long num4)
                    {
                        list.Add(((int)num3, (int)num4));
                    }
                }

                for (int j = 0; j < list.Count; j++)
                {
                    PdfLexer pdfLexer2 = new PdfLexer(data, num2 + list[j].Item2);
                    value[j] = pdfLexer2.ReadObject();
                }
            }

            _objStreams[streamNum] = value;
        }

        object value2;
        return value.TryGetValue(index, out value2) ? value2 : null;
    }

    public object? Get(PdfDict? d, string key)
    {
        object value;
        return (d != null && d.TryGetValue(key, out value)) ? Resolve(value) : null;
    }

    public PdfDict? Dict(PdfDict? d, string key)
    {
        return (Get(d, key) as PdfDict) ?? (Get(d, key) as PdfStream)?.Dict;
    }

    public static double Num(object? o)
    {
        if (1 == 0)
        {
        }

        double result;
        if (o is long num)
        {
            result = num;
        }
        else if (o is double num2)
        {
            result = num2;
        }
        else
        {
            result = ((!(o is int num3)) ? 0.0 : ((double)num3));
        }

        if (1 == 0)
        {
        }

        return result;
    }

    public byte[] Decode(PdfStream s, bool encrypted = true)
    {
        byte[] array = s.Raw;
        if (encrypted && Crypt != null && (!(Get(s.Dict, "Type") is PdfName pdfName) || !(pdfName.Value == "XRef")))
        {
            array = Crypt.DecryptStream(array, s.ObjNum, s.Gen, s.Dict);
        }

        object obj = Get(s.Dict, "Filter");
        if (1 == 0)
        {
        }

        List<string> list;
        if (!(obj is PdfName pdfName2))
        {
            list = ((!(obj is List<object> source))
                ? new List<string>()
                : source.Select((object x) => (Resolve(x) as PdfName)?.Value ?? "").ToList());
        }
        else
        {
            int num = 1;
            List<string> list2 = new List<string>(num);
            CollectionsMarshal.SetCount(list2, num);
            CollectionsMarshal.AsSpan(list2)[0] = pdfName2.Value;
            list = list2;
        }

        if (1 == 0)
        {
        }

        List<string> list3 = list;
        object obj2 = Get(s.Dict, "DecodeParms");
        if (1 == 0)
        {
        }

        List<PdfDict> list4;
        if (!(obj2 is PdfDict pdfDict))
        {
            list4 = ((!(obj2 is List<object> source2))
                ? new List<PdfDict>()
                : source2.Select((object x) => Resolve(x) as PdfDict).ToList());
        }
        else
        {
            int num = 1;
            List<PdfDict> list5 = new List<PdfDict>(num);
            CollectionsMarshal.SetCount(list5, num);
            CollectionsMarshal.AsSpan(list5)[0] = pdfDict;
            list4 = list5;
        }

        if (1 == 0)
        {
        }

        List<PdfDict> list6 = list4;
        for (int num2 = 0; num2 < list3.Count; num2++)
        {
            PdfDict p = ((num2 < list6.Count) ? list6[num2] : null);
            string text = list3[num2];
            if (1 == 0)
            {
            }

            byte[] array2;
            switch (text)
            {
                case "FlateDecode":
                case "Fl":
                    array2 = Predict(Inflate(array), p);
                    break;
                case "LZWDecode":
                case "LZW":
                    array2 = Predict(Lzw(array, p), p);
                    break;
                case "ASCIIHexDecode":
                case "AHx":
                    array2 = AsciiHex(array);
                    break;
                case "ASCII85Decode":
                case "A85":
                    array2 = Ascii85(array);
                    break;
                case "RunLengthDecode":
                case "RL":
                    array2 = RunLength(array);
                    break;
                default:
                    array2 = array;
                    break;
            }

            if (1 == 0)
            {
            }

            array = array2;
        }

        return array;
    }

    private static byte[] Inflate(byte[] data)
    {
        if (data.Length < 2)
        {
            return data;
        }

        using MemoryStream memoryStream = new MemoryStream();
        try
        {
            int num = (((data[0] & 0xF) == 8 && ((data[0] << 8) | data[1]) % 31 == 0) ? 2 : 0);
            using MemoryStream stream = new MemoryStream(data, num, data.Length - num);
            using DeflateStream deflateStream = new DeflateStream(stream, CompressionMode.Decompress);
            byte[] array = new byte[16384];
            int count;
            while ((count = deflateStream.Read(array, 0, array.Length)) > 0)
            {
                memoryStream.Write(array, 0, count);
            }
        }
        catch (InvalidDataException)
        {
        }

        return memoryStream.ToArray();
    }

    private byte[] Predict(byte[] data, PdfDict? p)
    {
        if (p == null)
        {
            return data;
        }

        int num = (int)Num(Get(p, "Predictor"));
        if (num < 10)
        {
            return data;
        }

        int num2 = Math.Max(1, (int)Num(Get(p, "Colors") ?? ((object)1L)));
        int num3 = Math.Max(1, (int)Num(Get(p, "BitsPerComponent") ?? ((object)8L)));
        int num4 = Math.Max(1, (int)Num(Get(p, "Columns") ?? ((object)1L)));
        if (!p.ContainsKey("Colors"))
        {
            num2 = 1;
        }

        if (!p.ContainsKey("BitsPerComponent"))
        {
            num3 = 8;
        }

        int num5 = Math.Max(1, num2 * num3 / 8);
        int num6 = (num2 * num3 * num4 + 7) / 8;
        List<byte> list = new List<byte>(data.Length);
        byte[] array = new byte[num6];
        for (int i = 0; i + 1 + num6 <= data.Length; i += num6 + 1)
        {
            int num7 = data[i];
            byte[] array2 = new byte[num6];
            for (int j = 0; j < num6; j++)
            {
                byte b = data[i + 1 + j];
                byte b2 = (byte)((j >= num5) ? array2[j - num5] : 0);
                byte b3 = array[j];
                byte c = (byte)((j >= num5) ? array[j - num5] : 0);
                byte[] array3 = array2;
                int num8 = j;
                if (1 == 0)
                {
                }

                byte b4 = num7 switch
                {
                    1 => (byte)(b + b2),
                    2 => (byte)(b + b3),
                    3 => (byte)(b + (b2 + b3) / 2),
                    4 => (byte)(b + Paeth(b2, b3, c)),
                    _ => b,
                };
                if (1 == 0)
                {
                }

                array3[num8] = b4;
            }

            list.AddRange(array2);
            array = array2;
        }

        return list.ToArray();
    }

    private static byte Paeth(byte a, byte b, byte c)
    {
        int num = a + b - c;
        int num2 = Math.Abs(num - a);
        int num3 = Math.Abs(num - b);
        int num4 = Math.Abs(num - c);
        byte result;
        if (num2 <= num3 && num2 <= num4)
        {
            result = a;
        }
        else
        {
            result = ((num3 <= num4) ? b : c);
        }

        return result;
    }

    private byte[] Lzw(byte[] data, PdfDict? p)
    {
        int num = ((p == null || !p.ContainsKey("EarlyChange")) ? 1 : ((int)Num(Get(p, "EarlyChange"))));
        List<byte> list = new List<byte>();
        List<byte[]> table = new List<byte[]>();
        Reset();
        int num2 = 9;
        int num3 = 0;
        byte[] array = null;
        while (true)
        {
            int num4 = 0;
            for (int i = 0; i < num2; i++)
            {
                int num5 = num3 >> 3;
                if (num5 >= data.Length)
                {
                    return list.ToArray();
                }

                num4 = (num4 << 1) | ((data[num5] >> 7 - (num3 & 7)) & 1);
                num3++;
            }

            switch (num4)
            {
                case 256:
                    Reset();
                    num2 = 9;
                    array = null;
                    continue;
                default:
                    {
                        byte[] array2;
                        if (num4 < table.Count)
                        {
                            array2 = table[num4];
                        }
                        else
                        {
                            if (array == null)
                            {
                                break;
                            }

                            byte[] array3 = array;
                            int num6 = 0;
                            byte[] array4 = new byte[1 + array3.Length];
                            ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array3);
                            readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num6, readOnlySpan.Length));
                            num6 += readOnlySpan.Length;
                            array4[num6] = array[0];
                            array2 = array4;
                        }

                        list.AddRange(array2);
                        if (array != null)
                        {
                            List<byte[]> list2 = table;
                            byte[] array4 = array;
                            int num6 = 0;
                            byte[] array3 = new byte[1 + array4.Length];
                            ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array4);
                            readOnlySpan.CopyTo(new Span<byte>(array3).Slice(num6, readOnlySpan.Length));
                            num6 += readOnlySpan.Length;
                            array3[num6] = array2[0];
                            list2.Add(array3);
                        }

                        array = array2;
                        int num7 = table.Count + num;
                        if (num7 >= 2048)
                        {
                            num2 = 12;
                        }
                        else if (num7 >= 1024)
                        {
                            num2 = 11;
                        }
                        else
                        {
                            num2 = ((num7 >= 512) ? 10 : 9);
                        }

                        continue;
                    }

                case 257:
                    break;
            }

            break;
        }

        return list.ToArray();
        void Reset()
        {
            table.Clear();
            for (int j = 0; j < 256; j++)
            {
                table.Add(new byte[1] { (byte)j });
            }

            table.Add(Array.Empty<byte>());
            table.Add(Array.Empty<byte>());
        }
    }

    private static byte[] AsciiHex(byte[] data)
    {
        List<byte> list = new List<byte>();
        list.Add(60);
        list.AddRange(data.TakeWhile((byte b) => b != 62));
        list.Add(62);
        PdfLexer pdfLexer = new PdfLexer(list.ToArray());
        return (pdfLexer.Next() as PdfString)?.Bytes ?? Array.Empty<byte>();
    }

    private static byte[] Ascii85(byte[] data)
    {
        List<byte> list = new List<byte>();
        uint num = 0u;
        int num2 = 0;
        foreach (byte b in data)
        {
            if (b == 126)
            {
                break;
            }

            if (PdfLexer.IsWhite(b))
            {
                continue;
            }

            if (b == 122 && num2 == 0)
            {
                list.AddRange(new byte[4]);
            }
            else if (b >= 33 && b <= 117)
            {
                num = num * 85 + (uint)(b - 33);
                if (++num2 == 5)
                {
                    list.AddRange(new byte[4]
                    {
                        (byte)(num >> 24),
                        (byte)(num >> 16),
                        (byte)(num >> 8),
                        (byte)num
                    });
                    num = 0u;
                    num2 = 0;
                }
            }
        }

        if (num2 > 0)
        {
            for (int j = num2; j < 5; j++)
            {
                num = num * 85 + 84;
            }

            byte[] source = new byte[4]
            {
                (byte)(num >> 24),
                (byte)(num >> 16),
                (byte)(num >> 8),
                (byte)num
            };
            list.AddRange(source.Take(num2 - 1));
        }

        return list.ToArray();
    }

    private static byte[] RunLength(byte[] data)
    {
        List<byte> list = new List<byte>();
        int num = 0;
        while (num < data.Length)
        {
            int num2 = data[num++];
            if (num2 == 128)
            {
                break;
            }

            if (num2 < 128)
            {
                for (int i = 0; i <= num2; i++)
                {
                    if (num >= data.Length)
                    {
                        break;
                    }

                    list.Add(data[num++]);
                }
            }
            else if (num < data.Length)
            {
                byte item = data[num++];
                for (int j = 0; j < 257 - num2; j++)
                {
                    list.Add(item);
                }
            }
        }

        return list.ToArray();
    }

    public List<PdfDict> Pages()
    {
        List<PdfDict> list = new List<PdfDict>();
        PdfDict d = Get(Trailer, "Root") as PdfDict;
        HashSet<object> visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        PdfDict pdfDict = Dict(d, "Pages");
        if (pdfDict != null)
        {
            Walk(pdfDict, new PdfDict(), 0);
        }

        return list;
        void Walk(PdfDict node, PdfDict inherited, int depth)
        {
            if (depth <= 64 && visited.Add(node))
            {
                PdfDict pdfDict2 = new PdfDict();
                foreach (KeyValuePair<string, object> item in inherited)
                {
                    pdfDict2[item.Key] = item.Value;
                }

                string[] array = new string[4] { "Resources", "MediaBox", "CropBox", "Rotate" };
                foreach (string key in array)
                {
                    if (node.ContainsKey(key))
                    {
                        pdfDict2[key] = node[key];
                    }
                }

                if (Get(node, "Kids") is List<object> list2)
                {
                    {
                        foreach (object item2 in list2)
                        {
                            if (Resolve(item2) is PdfDict node2)
                            {
                                Walk(node2, pdfDict2, depth + 1);
                            }
                        }

                        return;
                    }
                }

                PdfDict pdfDict3 = new PdfDict();
                foreach (KeyValuePair<string, object> item3 in node)
                {
                    pdfDict3[item3.Key] = item3.Value;
                }

                foreach (KeyValuePair<string, object> item4 in pdfDict2)
                {
                    pdfDict3.TryAdd(item4.Key, item4.Value);
                }

                list.Add(pdfDict3);
            }
        }
    }

    public double[] Box(PdfDict page, string key)
    {
        if (Get(page, key) is List<object> { Count: 4 } list)
        {
            double[] array = list.Select((object x) => Num(Resolve(x))).ToArray();
            return new double[4]
            {
                Math.Min(array[0], array[2]),
                Math.Min(array[1], array[3]),
                Math.Max(array[0], array[2]),
                Math.Max(array[1], array[3])
            };
        }

        return (key == "CropBox") ? Box(page, "MediaBox") : new double[4] { 0.0, 0.0, 612.0, 792.0 };
    }

    public byte[] WriteDecrypted()
    {
        MemoryStream ms = new MemoryStream();
        try
        {
            W("%PDF-1.7\n%âãÏÓ\n");
            List<int> list = (from n in (from kv in _offsets
                                         where kv.Value.Offset > 0
                                         select kv.Key).Concat(_compressed.Keys).Distinct()
                              orderby n
                              select n).ToList();
            Dictionary<int, long> dictionary = new Dictionary<int, long>();
            foreach (int item in list)
            {
                object obj = Resolve(new PdfRef(item, 0));
                PdfStream pdfStream = obj as PdfStream;
                bool flag = pdfStream != null;
                bool flag2 = flag;
                bool flag3;
                if (flag2)
                {
                    object obj2 = Get(pdfStream.Dict, "Type");
                    if (obj2 is PdfName pdfName)
                    {
                        string value = pdfName.Value;
                        if (value == "ObjStm" || value == "XRef")
                        {
                            flag3 = true;
                            goto IL_013f;
                        }
                    }

                    flag3 = false;
                    goto IL_013f;
                }

                goto IL_0143;
            IL_013f:
                flag2 = flag3;
                goto IL_0143;
            IL_0143:
                if (flag2
                    || (obj is PdfDict pdfDict
                        && Get(pdfDict, "Filter") is PdfName { Value: "Standard" }
                        && pdfDict.ContainsKey("O")
                        && pdfDict.ContainsKey("U")))
                {
                    continue;
                }

                dictionary[item] = ms.Position;
                W($"{item} 0 obj\n");
                if (obj is PdfStream pdfStream2)
                {
                    byte[] array = ((Crypt != null)
                        ? Crypt.DecryptStream(pdfStream2.Raw, pdfStream2.ObjNum, pdfStream2.Gen, pdfStream2.Dict)
                        : pdfStream2.Raw);
                    PdfDict pdfDict2 = new PdfDict();
                    foreach (KeyValuePair<string, object> item2 in pdfStream2.Dict)
                    {
                        if (item2.Key != "Length")
                        {
                            pdfDict2[item2.Key] = item2.Value;
                        }
                    }

                    pdfDict2["Length"] = (long)array.Length;
                    W(Serialize(pdfDict2));
                    W("\nstream\n");
                    ms.Write(array);
                    W("\nendstream");
                }
                else
                {
                    W(Serialize(obj));
                }

                W("\nendobj\n");
            }

            long position = ms.Position;
            int num = ((list.Count != 0) ? list.Max() : 0) + 1;
            W($"xref\n0 {num}\n0000000000 65535 f \n");
            for (int num2 = 1; num2 < num; num2++)
            {
                W(dictionary.TryGetValue(num2, out var value2) ? $"{value2:D10} 00000 n \n" : "0000000000 65535 f \n");
            }

            PdfDict pdfDict3 = new PdfDict { ["Size"] = (long)num };
            string[] array2 = new string[3] { "Root", "Info", "ID" };
            foreach (string key in array2)
            {
                if (Trailer.TryGetValue(key, out object value3))
                {
                    pdfDict3[key] = value3;
                }
            }

            W("trailer\n" + Serialize(pdfDict3) + $"\nstartxref\n{position}\n%%EOF\n");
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

    internal static string Serialize(object? o)
    {
        if (1 == 0)
        {
        }

        string result;
        if (o == null)
        {
            result = "null";
        }
        else if (o is bool)
        {
            result = (((bool)o) ? "true" : "false");
        }
        else if (o is long num)
        {
            result = num.ToString(CultureInfo.InvariantCulture);
        }
        else if (o is int num2)
        {
            result = num2.ToString(CultureInfo.InvariantCulture);
        }
        else if (o is double num3)
        {
            result = num3.ToString("0.######", CultureInfo.InvariantCulture);
        }
        else if (o is PdfName pdfName)
        {
            result = string.Concat(
                "/",
                string.Concat(pdfName.Value.Select((char ch) => (ch > ' ' && ch < '\u007f' && !PdfLexer.IsDelim((byte)ch) && ch != '#')
                    ? ch.ToString()
                    : $"#{ch & 0xFF:X2}")));
        }
        else if (o is PdfString pdfString)
        {
            result = "<" + Convert.ToHexString(pdfString.Bytes) + ">";
        }
        else if (o is PdfRef pdfRef)
        {
            result = $"{pdfRef.Num} {pdfRef.Gen} R";
        }
        else if (o is List<object> source)
        {
            result = "[" + string.Join(" ", source.Select(Serialize)) + "]";
        }
        else if (o is PdfDict source2)
        {
            result = string.Concat(
                "<<",
                string.Concat(source2.Select((KeyValuePair<string, object> kv) => " " + Serialize(new PdfName(kv.Key)) + " " + Serialize(kv.Value))),
                " >>");
        }
        else
        {
            result = ((!(o is PdfKeyword pdfKeyword)) ? "null" : pdfKeyword.Value);
        }

        if (1 == 0)
        {
        }

        return result;
    }

    public static string TextString(object? o)
    {
        if (!(o is PdfString pdfString))
        {
            return o?.ToString() ?? "";
        }

        byte[] bytes = pdfString.Bytes;
        if (bytes.Length >= 2 && bytes[0] == 254 && bytes[1] == byte.MaxValue)
        {
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        }

        if (bytes.Length >= 3 && bytes[0] == 239 && bytes[1] == 187 && bytes[2] == 191)
        {
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        }

        return Encoding.Latin1.GetString(bytes);
    }
}
