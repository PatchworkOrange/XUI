using System.Collections;
using System.Text;

namespace XUI.Net;

public static class XBencode
{
    public static object? Decode(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data, "data");
        int i = 0;
        return Parse(data, ref i);
    }

    public static Dictionary<string, object?> DecodeDict(byte[] data, out IReadOnlyDictionary<string, (int Start, int Length)> spans)
    {
        ArgumentNullException.ThrowIfNull(data, "data");
        int num = 0;
        if (num >= data.Length || data[num] != 100)
        {
            throw new FormatException("Expected a bencode dictionary at the start.");
        }

        num++;
        Dictionary<string, object> dictionary = new Dictionary<string, object>(StringComparer.Ordinal);
        Dictionary<string, (int, int)> dictionary2 = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        while (num < data.Length && data[num] != 101)
        {
            string key = Encoding.UTF8.GetString(ParseBytes(data, ref num));
            int num2 = num;
            object value = Parse(data, ref num);
            dictionary2[key] = (num2, num - num2);
            dictionary[key] = value;
        }

        if (num >= data.Length)
        {
            throw new FormatException("Unterminated bencode dictionary.");
        }

        num++;
        spans = dictionary2;
        return dictionary;
    }

    public static byte[] Encode(object? value)
    {
        using MemoryStream memoryStream = new MemoryStream();
        Write(memoryStream, value);
        return memoryStream.ToArray();
    }

    private static object? Parse(byte[] d, ref int i)
    {
        if (i >= d.Length)
        {
            throw new FormatException("Unexpected end of bencode data.");
        }

        byte b = d[i];
        if (1 == 0)
        {
        }

        object result;
        switch (b)
        {
            case 105:
                result = ParseInt(d, ref i);
                break;
            case 108:
                result = ParseList(d, ref i);
                break;
            case 100:
                result = ParseDictValue(d, ref i);
                break;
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
                result = ParseBytes(d, ref i);
                break;
            default:
                throw new FormatException($"Invalid bencode token '{(char)b}' at offset {i}.");
        }

        if (1 == 0)
        {
        }

        return result;
    }

    private static long ParseInt(byte[] d, ref int i)
    {
        i++;
        int num = i;
        while (i < d.Length && d[i] != 101)
        {
            i++;
        }

        if (i >= d.Length)
        {
            throw new FormatException("Unterminated bencode integer.");
        }

        long result = long.Parse(Encoding.ASCII.GetString(d, num, i - num));
        i++;
        return result;
    }

    private static byte[] ParseBytes(byte[] d, ref int i)
    {
        int num = i;
        while (i < d.Length && d[i] != 58)
        {
            i++;
        }

        if (i >= d.Length)
        {
            throw new FormatException("Invalid bencode byte-string length.");
        }

        int num2 = int.Parse(Encoding.ASCII.GetString(d, num, i - num));
        i++;
        if (num2 < 0 || i + num2 > d.Length)
        {
            throw new FormatException("Bencode byte-string runs past end of data.");
        }

        byte[] array = new byte[num2];
        Array.Copy(d, i, array, 0, num2);
        i += num2;
        return array;
    }

    private static List<object?> ParseList(byte[] d, ref int i)
    {
        i++;
        List<object> list = new List<object>();
        while (i < d.Length && d[i] != 101)
        {
            list.Add(Parse(d, ref i));
        }

        if (i >= d.Length)
        {
            throw new FormatException("Unterminated bencode list.");
        }

        i++;
        return list;
    }

    private static Dictionary<string, object?> ParseDictValue(byte[] d, ref int i)
    {
        i++;
        Dictionary<string, object> dictionary = new Dictionary<string, object>(StringComparer.Ordinal);
        while (i < d.Length && d[i] != 101)
        {
            string key = Encoding.UTF8.GetString(ParseBytes(d, ref i));
            dictionary[key] = Parse(d, ref i);
        }

        if (i >= d.Length)
        {
            throw new FormatException("Unterminated bencode dictionary.");
        }

        i++;
        return dictionary;
    }

    private static void Write(MemoryStream ms, object? v)
    {
        if (v != null)
        {
            if (!(v is byte[] b))
            {
                if (!(v is string s))
                {
                    if (!(v is long value))
                    {
                        if (!(v is int value2))
                        {
                            if (!(v is IDictionary<string, object> dictionary))
                            {
                                if (v is IEnumerable enumerable)
                                {
                                    ms.WriteByte(108);
                                    foreach (object item in enumerable)
                                    {
                                        Write(ms, item);
                                    }

                                    ms.WriteByte(101);
                                    return;
                                }

                                throw new ArgumentException($"bencode cannot encode a value of type {v.GetType()}.");
                            }

                            ms.WriteByte(100);
                            foreach (string item2 in dictionary.Keys.OrderBy((string k) => k, StringComparer.Ordinal))
                            {
                                WriteBytes(ms, Encoding.UTF8.GetBytes(item2));
                                Write(ms, dictionary[item2]);
                            }

                            ms.WriteByte(101);
                        }
                        else
                        {
                            WriteAscii(ms, $"i{value2}e");
                        }
                    }
                    else
                    {
                        WriteAscii(ms, $"i{value}e");
                    }
                }
                else
                {
                    WriteBytes(ms, Encoding.UTF8.GetBytes(s));
                }
            }
            else
            {
                WriteBytes(ms, b);
            }

            return;
        }

        throw new ArgumentException("bencode cannot encode null.");
    }

    private static void WriteBytes(MemoryStream ms, byte[] b)
    {
        WriteAscii(ms, b.Length + ":");
        ms.Write(b, 0, b.Length);
    }

    private static void WriteAscii(MemoryStream ms, string s)
    {
        foreach (char c in s)
        {
            ms.WriteByte((byte)c);
        }
    }
}
