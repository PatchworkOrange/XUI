using System.Globalization;
using System.Text;

namespace XUI.Pdf;

internal sealed class PdfLexer(byte[] data, int pos = 0)
{
    public byte[] Data { get; } = data;

    public int Pos { get; set; } = pos;

    public static bool IsWhite(byte b)
    {
        switch (b)
        {
            case 0:
            case 9:
            case 10:
            case 12:
            case 13:
            case 32:
                return true;
            default:
                return false;
        }
    }

    public static bool IsDelim(byte b)
    {
        switch (b)
        {
            case 37:
            case 40:
            case 41:
            case 47:
            case 60:
            case 62:
            case 91:
            case 93:
            case 123:
            case 125:
                return true;
            default:
                return false;
        }
    }

    public void SkipWhite()
    {
        while (Pos < Data.Length)
        {
            byte b = Data[Pos];
            if (IsWhite(b))
            {
                Pos++;
                continue;
            }

            if (b == 37)
            {
                while (Pos < Data.Length && Data[Pos] != 10 && Data[Pos] != 13)
                {
                    Pos++;
                }

                continue;
            }

            break;
        }
    }

    public object? Next()
    {
        SkipWhite();
        if (Pos >= Data.Length)
        {
            return null;
        }

        byte b = Data[Pos];
        switch (b)
        {
            case 47:
                {
                    Pos++;
                    StringBuilder stringBuilder = new StringBuilder();
                    while (Pos < Data.Length && !IsWhite(Data[Pos]) && !IsDelim(Data[Pos]))
                    {
                        if (Data[Pos] == 35 && Pos + 2 < Data.Length && IsHex(Data[Pos + 1]) && IsHex(Data[Pos + 2]))
                        {
                            stringBuilder.Append((char)Convert.ToByte(Encoding.ASCII.GetString(Data, Pos + 1, 2), 16));
                            Pos += 3;
                        }
                        else
                        {
                            stringBuilder.Append((char)Data[Pos++]);
                        }
                    }

                    return new PdfName(stringBuilder.ToString());
                }

            case 40:
                return new PdfString(ReadLiteral());
            case 60:
                if (Pos + 1 < Data.Length && Data[Pos + 1] == 60)
                {
                    Pos += 2;
                    return new PdfKeyword("<<");
                }

                return new PdfString(ReadHex());
            case 62:
                if (Pos + 1 < Data.Length && Data[Pos + 1] == 62)
                {
                    Pos += 2;
                    return new PdfKeyword(">>");
                }

                Pos++;
                return new PdfKeyword(">");
            case 91:
                Pos++;
                return new PdfKeyword("[");
            case 93:
                Pos++;
                return new PdfKeyword("]");
            case 123:
                Pos++;
                return new PdfKeyword("{");
            case 125:
                Pos++;
                return new PdfKeyword("}");
            default:
                {
                    if (b == 43 || b == 45 || b == 46 || (b >= 48 && b <= 57))
                    {
                        int num = Pos++;
                        while (true)
                        {
                            bool flag = Pos < Data.Length;
                            bool flag2 = flag;
                            if (flag2)
                            {
                                byte b2 = Data[Pos];
                                bool flag3 = b2 >= 48 && b2 <= 57;
                                bool flag4 = flag3;
                                if (!flag4)
                                {
                                    bool flag5;
                                    switch (Data[Pos])
                                    {
                                        case 43:
                                        case 45:
                                        case 46:
                                        case 69:
                                        case 101:
                                            flag5 = true;
                                            break;
                                        default:
                                            flag5 = false;
                                            break;
                                    }

                                    flag4 = flag5;
                                }

                                flag2 = flag4;
                            }

                            if (!flag2)
                            {
                                break;
                            }

                            Pos++;
                        }

                        string text = Encoding.ASCII.GetString(Data, num, Pos - num);
                        if (!text.Contains('.') && long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
                        {
                            return result;
                        }

                        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
                        {
                            return result2;
                        }

                        double result3;
                        return double.TryParse(text.TrimStart(new char[2] { '-', '+' }).Split('.').FirstOrDefault() ?? "0", out result3)
                            ? result3
                            : 0.0;
                    }

                    int pos = Pos;
                    while (Pos < Data.Length && !IsWhite(Data[Pos]) && !IsDelim(Data[Pos]))
                    {
                        Pos++;
                    }

                    if (Pos == pos)
                    {
                        Pos++;
                        char c = (char)b;
                        return new PdfKeyword(c.ToString());
                    }

                    return new PdfKeyword(Encoding.ASCII.GetString(Data, pos, Pos - pos));
                }
        }
    }

    private static bool IsHex(byte b)
    {
        switch (b)
        {
            case 48:
            case 49:
            case 50:
            case 51:
            case 52:
            case 53:
            case 54:
            case 55:
            case 56:
            case 57:
            case 65:
            case 66:
            case 67:
            case 68:
            case 69:
            case 70:
            case 97:
            case 98:
            case 99:
            case 100:
            case 101:
            case 102:
                return true;
            default:
                return false;
        }
    }

    private byte[] ReadLiteral()
    {
        Pos++;
        List<byte> list = new List<byte>();
        int num = 1;
        while (Pos < Data.Length)
        {
            byte b = Data[Pos++];
            if (b == 92 && Pos < Data.Length)
            {
                byte b2 = Data[Pos++];
                switch (b2)
                {
                    case 110:
                        list.Add(10);
                        break;
                    case 114:
                        list.Add(13);
                        break;
                    case 116:
                        list.Add(9);
                        break;
                    case 98:
                        list.Add(8);
                        break;
                    case 102:
                        list.Add(12);
                        break;
                    case 13:
                        if (Pos < Data.Length && Data[Pos] == 10)
                        {
                            Pos++;
                        }

                        break;
                    case 48:
                    case 49:
                    case 50:
                    case 51:
                    case 52:
                    case 53:
                    case 54:
                    case 55:
                        {
                            int num2 = b2 - 48;
                            for (int i = 0; i < 2; i++)
                            {
                                if (Pos >= Data.Length)
                                {
                                    break;
                                }

                                byte b3 = Data[Pos];
                                if (b3 < 48 || b3 > 55)
                                {
                                    break;
                                }

                                num2 = num2 * 8 + (Data[Pos++] - 48);
                            }

                            list.Add((byte)num2);
                            break;
                        }

                    default:
                        list.Add(b2);
                        break;
                    case 10:
                        break;
                }
            }
            else
            {
                switch (b)
                {
                    case 40:
                        num++;
                        list.Add(b);
                        continue;
                    case 41:
                        break;
                    default:
                        list.Add(b);
                        continue;
                }

                if (--num == 0)
                {
                    break;
                }

                list.Add(b);
            }
        }

        return list.ToArray();
    }

    private byte[] ReadHex()
    {
        Pos++;
        List<byte> list = new List<byte>();
        int num = -1;
        while (Pos < Data.Length)
        {
            byte b = Data[Pos++];
            if (b == 62)
            {
                break;
            }

            int num2;
            if (b >= 48 && b <= 57)
            {
                num2 = b - 48;
            }
            else if (b >= 97 && b <= 102)
            {
                num2 = b - 97 + 10;
            }
            else
            {
                num2 = ((b >= 65 && b <= 70) ? (b - 65 + 10) : (-1));
            }

            if (num2 >= 0)
            {
                if (num < 0)
                {
                    num = num2;
                    continue;
                }

                list.Add((byte)(num * 16 + num2));
                num = -1;
            }
        }

        if (num >= 0)
        {
            list.Add((byte)(num * 16));
        }

        return list.ToArray();
    }

    public object? ReadObject()
    {
        object t = Next();
        return Complete(t);
    }

    private object? Complete(object? t)
    {
        if (t is PdfKeyword pdfKeyword)
        {
            switch (pdfKeyword.Value)
            {
                case "[":
                    {
                        List<object> list = new List<object>();
                        while (true)
                        {
                            int pos = Pos;
                            object obj2 = Next();
                            if (obj2 == null || obj2 is PdfKeyword { Value: "]" })
                            {
                                break;
                            }

                            if (obj2 is PdfKeyword { Value: "R" })
                            {
                                FoldRef(list);
                                continue;
                            }

                            list.Add(Complete(obj2));
                            if (Pos == pos)
                            {
                                break;
                            }
                        }

                        return list;
                    }

                case "<<":
                    {
                        PdfDict pdfDict = new PdfDict();
                        while (true)
                        {
                            object obj = Next();
                            if (obj == null || obj is PdfKeyword { Value: ">>" })
                            {
                                break;
                            }

                            if (obj is PdfName pdfName)
                            {
                                object value = ReadValueWithRef();
                                pdfDict[pdfName.Value] = value;
                            }
                        }

                        return pdfDict;
                    }

                case "true":
                    return true;
                case "false":
                    return false;
                case "null":
                    return null;
            }
        }

        return t;
    }

    private static void FoldRef(List<object?> list)
    {
        if (list.Count < 2)
        {
            return;
        }

        if (list[list.Count - 2] is long num)
        {
            if (list[list.Count - 1] is long num2)
            {
                list.RemoveRange(list.Count - 2, 2);
                list.Add(new PdfRef((int)num, (int)num2));
            }
        }
    }

    private object? ReadValueWithRef()
    {
        object obj = ReadObject();
        if (obj is long num)
        {
            int pos = Pos;
            if (Next() is long num2)
            {
                object obj2 = Next();
                if (obj2 is PdfKeyword { Value: "R" })
                {
                    return new PdfRef((int)num, (int)num2);
                }
            }

            Pos = pos;
        }

        return obj;
    }
}
