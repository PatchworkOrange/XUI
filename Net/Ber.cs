using System.Text;

namespace XUI.Net;

public static class Ber
{
    public const byte Integer = 2;

    public const byte OctetString = 4;

    public const byte Null = 5;

    public const byte Oid = 6;

    public const byte Sequence = 48;

    public static byte[] Length(int len)
    {
        if (len < 128)
        {
            return new byte[1] { (byte)len };
        }

        List<byte> list = new List<byte>();
        for (int num = len; num > 0; num >>= 8)
        {
            list.Insert(0, (byte)(num & 0xFF));
        }

        list.Insert(0, (byte)(0x80 | list.Count));
        return list.ToArray();
    }

    public static byte[] Tlv(byte tag, ReadOnlySpan<byte> content)
    {
        byte[] array = Length(content.Length);
        byte[] array2 = new byte[1 + array.Length + content.Length];
        array2[0] = tag;
        array.CopyTo(array2, 1);
        content.CopyTo(array2.AsSpan(1 + array.Length));
        return array2;
    }

    public static byte[] EncodeInteger(long value)
    {
        List<byte> list = new List<byte>();
        long num = value;
        if (num == 0)
        {
            list.Add(0);
        }
        else
        {
            bool flag = num < 0;
            while (num != 0L && num != -1)
            {
                list.Insert(0, (byte)(num & 0xFF));
                num >>= 8;
            }

            if (!flag && (list.Count == 0 || (list[0] & 0x80) != 0))
            {
                list.Insert(0, 0);
            }

            if (flag && (list.Count == 0 || (list[0] & 0x80) == 0))
            {
                list.Insert(0, byte.MaxValue);
            }
        }

        return Tlv(2, list.ToArray());
    }

    public static byte[] EncodeOctetString(string s)
    {
        return Tlv(4, Encoding.ASCII.GetBytes(s));
    }

    public static byte[] EncodeNull()
    {
        return new byte[2] { 5, 0 };
    }

    public static byte[] EncodeSequence(ReadOnlySpan<byte> content)
    {
        return Tlv(48, content);
    }

    public static byte[] EncodeOid(string oid)
    {
        long[] array = oid.Split('.', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse).ToArray();
        if (array.Length < 2)
        {
            throw new ArgumentException("OID needs at least two arcs.");
        }

        List<byte> list = new List<byte> { (byte)(array[0] * 40 + array[1]) };
        for (int i = 2; i < array.Length; i++)
        {
            EncodeBase128(list, array[i]);
        }

        return Tlv(6, list.ToArray());
    }

    private static void EncodeBase128(List<byte> outp, long value)
    {
        Stack<byte> stack = new Stack<byte>();
        stack.Push((byte)(value & 0x7F));
        for (value >>= 7; value > 0; value >>= 7)
        {
            stack.Push((byte)((value & 0x7F) | 0x80));
        }

        while (stack.Count > 0)
        {
            outp.Add(stack.Pop());
        }
    }

    public static string DecodeOid(ReadOnlySpan<byte> body)
    {
        if (body.Length == 0)
        {
            return "";
        }

        StringBuilder stringBuilder = new StringBuilder();
        stringBuilder.Append(body[0] / 40).Append('.').Append(body[0] % 40);
        long num = 0L;
        for (int i = 1; i < body.Length; i++)
        {
            num = (num << 7) | (byte)(body[i] & 0x7F);
            if ((body[i] & 0x80) == 0)
            {
                stringBuilder.Append('.').Append(num);
                num = 0L;
            }
        }

        return stringBuilder.ToString();
    }

    public static (byte Tag, int ContentStart, int Length) ReadHeader(byte[] buf, ref int off)
    {
        byte item = buf[off++];
        int num = buf[off++];
        if ((num & 0x80) != 0)
        {
            int num2 = num & 0x7F;
            num = 0;
            for (int i = 0; i < num2; i++)
            {
                num = (num << 8) | buf[off++];
            }
        }

        return (Tag: item, ContentStart: off, Length: num);
    }

    public static long DecodeInteger(byte[] buf, int start, int len)
    {
        long num = (((buf[start] & 0x80) != 0) ? (-1) : 0);
        for (int i = 0; i < len; i++)
        {
            num = (num << 8) | buf[start + i];
        }

        return num;
    }
}
