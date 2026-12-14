using System.Security.Cryptography;
using System.Text;

namespace XUI.Pdf;

internal sealed class PdfCrypt
{
    private static readonly byte[] Pad = new byte[32]
    {
        40, 191, 78, 94, 78, 117, 138, 65, 100, 0,
        78, 86, 255, 250, 1, 8, 46, 46, 0, 182,
        208, 104, 62, 128, 47, 12, 169, 254, 100, 83,
        105, 122
    };

    private byte[] _key = Array.Empty<byte>();

    private int _revision;

    private string _streamMethod = "V2";

    private string _stringMethod = "V2";

    public bool IsAuthenticated
 { get; private set; }

    public static PdfCrypt Create(PdfDict enc, PdfDict trailer, string? password)
    {
        PdfCrypt pdfCrypt = new PdfCrypt();
        if (!(Name(enc, "Filter") == "Standard"))
        {
            throw new NotSupportedException("Unsupported PDF security handler.");
        }

        int num = (int)Num(enc, "V");
        pdfCrypt._revision = (int)Num(enc, "R");
        int num2 = (int)((enc.TryGetValue("Length", out object value) && value is long num3) ? num3 : 40);
        PdfDict cf;
        if (num >= 4 && enc.TryGetValue("CF", out object value2))
        {
            cf = value2 as PdfDict;
            if (cf != null)
            {
                pdfCrypt._streamMethod = Method("StmF");
                pdfCrypt._stringMethod = Method("StrF");
                PdfDict pdfDict = cf.Values.OfType<PdfDict>().FirstOrDefault((PdfDict d) => Name(d, "CFM") == "V2");
                if (pdfDict != null && pdfDict.TryGetValue("Length", out object value3) && value3 is long num4)
                {
                    num2 = (int)((num4 <= 32) ? ((int)num4 * 8) : num4);
                }
            }
        }

        byte[] o = Bytes(enc, "O");
        byte[] u = Bytes(enc, "U");
        int p = (int)Num(enc, "P");
        byte[] id = ((trailer.TryGetValue("ID", out object value4)
            && value4 is List<object> { Count: > 0 } list
            && list[0] is PdfString pdfString)
            ? pdfString.Bytes
            : Array.Empty<byte>());
        bool encryptMetadata = !enc.TryGetValue("EncryptMetadata", out object value5) || !(value5 is bool) || (bool)value5;
        if (pdfCrypt._revision >= 5)
        {
            byte[] oe = Bytes(enc, "OE");
            byte[] ue = Bytes(enc, "UE");
            pdfCrypt._key = AuthenticateV5(password ?? "", o, u, oe, ue, pdfCrypt._revision) ?? Array.Empty<byte>();
            pdfCrypt.IsAuthenticated = pdfCrypt._key.Length != 0;
        }
        else
        {
            int n = ((pdfCrypt._revision == 2) ? 5 : Math.Clamp(num2 / 8, 5, 16));
            byte[] bytes = Encoding.Latin1.GetBytes(password ?? "");
            byte[] key = UserKey(bytes, o, p, id, n, pdfCrypt._revision, encryptMetadata);
            if (CheckUser(key, u, id, pdfCrypt._revision))
            {
                pdfCrypt._key = key;
                pdfCrypt.IsAuthenticated = true;
            }
            else
            {
                byte[] pw = OwnerToUser(bytes, o, n, pdfCrypt._revision);
                key = UserKey(pw, o, p, id, n, pdfCrypt._revision, encryptMetadata);
                if (CheckUser(key, u, id, pdfCrypt._revision))
                {
                    pdfCrypt._key = key;
                    pdfCrypt.IsAuthenticated = true;
                }
            }
        }

        if (!pdfCrypt.IsAuthenticated)
        {
            throw new PdfPasswordException(password != null);
        }

        return pdfCrypt;
        string Method(string k)
        {
            string text = Name(enc, k) ?? "Identity";
            if (text == "Identity")
            {
                return "Identity";
            }

            object value6;
            return (cf.TryGetValue(text, out value6) && value6 is PdfDict d) ? (Name(d, "CFM") ?? "V2") : "V2";
        }
    }

    private static string? Name(PdfDict d, string k)
    {
        object value;
        return (d.TryGetValue(k, out value) && value is PdfName pdfName) ? pdfName.Value : null;
    }

    private static double Num(PdfDict d, string k)
    {
        object value;
        return d.TryGetValue(k, out value) ? PdfFile.Num(value) : 0.0;
    }

    private static byte[] Bytes(PdfDict d, string k)
    {
        object value;
        return (d.TryGetValue(k, out value) && value is PdfString pdfString) ? pdfString.Bytes : Array.Empty<byte>();
    }

    private static byte[] Padded(byte[] pw)
    {
        byte[] array = new byte[32];
        int num = Math.Min(32, pw.Length);
        Buffer.BlockCopy(pw, 0, array, 0, num);
        Buffer.BlockCopy(Pad, 0, array, num, 32 - num);
        return array;
    }

    private static byte[] UserKey(byte[] pw, byte[] o, int p, byte[] id0, int n, int r, bool encryptMetadata)
    {
        List<byte> list = new List<byte>(Padded(pw));
        list.AddRange(o.Take(32));
        list.AddRange(BitConverter.GetBytes(p));
        list.AddRange(id0);
        if (r >= 4 && !encryptMetadata)
        {
            list.AddRange(new byte[4] { 255, 255, 255, 255 });
        }

        byte[] array = MD5.HashData(new ReadOnlySpan<byte>(list.ToArray()));
        if (r >= 3)
        {
            for (int i = 0; i < 50; i++)
            {
                array = MD5.HashData(array.AsSpan(0, n));
            }
        }

        return array[..n];
    }

    private static bool CheckUser(byte[] key, byte[] u, byte[] id0, int r)
    {
        if (r == 2)
        {
            return ((ReadOnlySpan<byte>)Rc4(key, Pad).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)u.AsSpan(0, Math.Min(32, u.Length)));
        }

        byte[] pad = Pad;
        int num = 0;
        byte[] array = new byte[pad.Length + id0.Length];
        ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(pad);
        readOnlySpan.CopyTo(new Span<byte>(array).Slice(num, readOnlySpan.Length));
        num += readOnlySpan.Length;
        ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(id0);
        readOnlySpan2.CopyTo(new Span<byte>(array).Slice(num, readOnlySpan2.Length));
        num += readOnlySpan2.Length;
        byte[] data = MD5.HashData(new ReadOnlySpan<byte>(array));
        byte[] array2 = Rc4(key, data);
        int i;
        for (i = 1; i <= 19; i++)
        {
            array2 = Rc4(key.Select((byte b) => (byte)(b ^ i)).ToArray(), array2);
        }

        return u.Length >= 16 && ((ReadOnlySpan<byte>)array2.AsSpan(0, 16)).SequenceEqual((ReadOnlySpan<byte>)u.AsSpan(0, 16));
    }

    private static byte[] OwnerToUser(byte[] ownerPw, byte[] o, int n, int r)
    {
        byte[] array = MD5.HashData(Padded(ownerPw));
        if (r >= 3)
        {
            for (int i = 0; i < 50; i++)
            {
                array = MD5.HashData(array);
            }
        }

        byte[] subArray = array[..n];
        byte[] array2 = o.Take(32).ToArray();
        if (r == 2)
        {
            return Rc4(subArray, array2);
        }

        int j;
        for (j = 19; j >= 0; j--)
        {
            array2 = Rc4(subArray.Select((byte b) => (byte)(b ^ j)).ToArray(), array2);
        }

        return array2;
    }

    private static byte[] Rc4(byte[] key, byte[] data)
    {
        byte[] array = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            array[i] = (byte)i;
        }

        int j = 0;
        int num = 0;
        for (; j < 256; j++)
        {
            num = (num + array[j] + key[j % key.Length]) & 0xFF;
            ref byte reference = ref array[j];
            ref byte reference2 = ref array[num];
            byte b = array[num];
            byte b2 = array[j];
            reference = b;
            reference2 = b2;
        }

        byte[] array2 = new byte[data.Length];
        int k = 0;
        int num2 = 0;
        int num3 = 0;
        for (; k < data.Length; k++)
        {
            num2 = (num2 + 1) & 0xFF;
            num3 = (num3 + array[num2]) & 0xFF;
            ref byte reference = ref array[num2];
            ref byte reference3 = ref array[num3];
            byte b2 = array[num3];
            byte b = array[num2];
            reference = b2;
            reference3 = b;
            array2[k] = (byte)(data[k] ^ array[(array[num2] + array[num3]) & 0xFF]);
        }

        return array2;
    }

    private static byte[]? AuthenticateV5(string password, byte[] o, byte[] u, byte[] oe, byte[] ue, int r)
    {
        byte[] array = Encoding.UTF8.GetBytes(password);
        if (array.Length > 127)
        {
            array = array[..127];
        }

        if (u.Length < 48 || o.Length < 48)
        {
            return null;
        }

        byte[] subArray = u[..48];
        if (((ReadOnlySpan<byte>)Hash(
            array,
            u[32..40],
            Array.Empty<byte>(),
            r).AsSpan(0, 32)).SequenceEqual((ReadOnlySpan<byte>)u.AsSpan(0, 32)))
        {
            return AesNoPad(Hash(array, u[40..48], Array.Empty<byte>(), r), ue);
        }

        if (((ReadOnlySpan<byte>)Hash(array, o[32..40], subArray, r).AsSpan(0, 32)).SequenceEqual((ReadOnlySpan<byte>)o.AsSpan(0, 32)))
        {
            return AesNoPad(Hash(array, o[40..48], subArray, r), oe);
        }

        return null;
    }

    private static byte[] AesNoPad(byte[] key, byte[] data)
    {
        using Aes aes = Aes.Create();
        aes.Key = key[..32];
        return aes.DecryptCbc((data.Length >= 32) ? data[..32] : data, new byte[16], PaddingMode.None);
    }

    private static byte[] Hash(byte[] pw, byte[] salt, byte[] udata, int r)
    {
        byte[] array = pw;
        byte[] array2 = salt;
        byte[] array3 = udata;
        int num = 0;
        byte[] array4 = new byte[array.Length + array2.Length + array3.Length];
        ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array);
        readOnlySpan.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan.Length));
        num += readOnlySpan.Length;
        ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(array2);
        readOnlySpan2.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan2.Length));
        num += readOnlySpan2.Length;
        ReadOnlySpan<byte> readOnlySpan3 = new ReadOnlySpan<byte>(array3);
        readOnlySpan3.CopyTo(new Span<byte>(array4).Slice(num, readOnlySpan3.Length));
        num += readOnlySpan3.Length;
        byte[] array5 = SHA256.HashData(new ReadOnlySpan<byte>(array4));
        if (r == 5)
        {
            return array5;
        }

        using Aes aes = Aes.Create();
        int num2 = 0;
        while (true)
        {
            array4 = pw;
            array3 = array5;
            array2 = udata;
            num = 0;
            array = new byte[array4.Length + array3.Length + array2.Length];
            readOnlySpan3 = new ReadOnlySpan<byte>(array4);
            readOnlySpan3.CopyTo(new Span<byte>(array).Slice(num, readOnlySpan3.Length));
            num += readOnlySpan3.Length;
            readOnlySpan2 = new ReadOnlySpan<byte>(array3);
            readOnlySpan2.CopyTo(new Span<byte>(array).Slice(num, readOnlySpan2.Length));
            num += readOnlySpan2.Length;
            readOnlySpan = new ReadOnlySpan<byte>(array2);
            readOnlySpan.CopyTo(new Span<byte>(array).Slice(num, readOnlySpan.Length));
            num += readOnlySpan.Length;
            byte[] array6 = array;
            byte[] array7 = new byte[array6.Length * 64];
            for (int i = 0; i < 64; i++)
            {
                Buffer.BlockCopy(array6, 0, array7, i * array6.Length, array6.Length);
            }

            aes.Key = array5[..16];
            byte[] array8 = aes.EncryptCbc(array7, array5[16..32], PaddingMode.None);
            int num3 = 0;
            for (int j = 0; j < 16; j++)
            {
                num3 += array8[j];
            }

            int num4 = num3 % 3;
            if (1 == 0)
            {
            }

            array = num4 switch
            {
                0 => SHA256.HashData(array8),
                1 => SHA384.HashData(array8),
                _ => SHA512.HashData(array8),
            };
            if (1 == 0)
            {
            }

            array5 = array;
            if (num2 >= 63 && array8[^1] <= num2 - 32)
            {
                break;
            }

            num2++;
        }

        return array5[..32];
    }

    private byte[] ObjectKey(int num, int gen, bool aes)
    {
        if (_revision >= 5)
        {
            return _key;
        }

        List<byte> list = new List<byte>(_key)
        {
            (byte)num,
            (byte)(num >> 8),
            (byte)(num >> 16),
            (byte)gen,
            (byte)(gen >> 8)
        };
        if (aes)
        {
            list.AddRange("sAlT"u8.ToArray());
        }

        byte[] array = MD5.HashData(new ReadOnlySpan<byte>(list.ToArray()));
        return array[..Math.Min(_key.Length + 5, 16)];
    }

    private byte[] Decrypt(byte[] data, int num, int gen, string method)
    {
        if (method == "Identity" || data.Length == 0)
        {
            return data;
        }

        bool flag = method == "AESV2" || method == "AESV3";
        byte[] key = ObjectKey(num, gen, flag);
        if (!flag)
        {
            return Rc4(key, data);
        }

        if (data.Length < 32 || data.Length % 16 != 0)
        {
            return (data.Length >= 16) ? data[16..] : Array.Empty<byte>();
        }

        using Aes aes = Aes.Create();
        aes.Key = key;
        try
        {
            return aes.DecryptCbc(data.AsSpan(16), data.AsSpan(0, 16));
        }
        catch (CryptographicException)
        {
            return aes.DecryptCbc(data.AsSpan(16), data.AsSpan(0, 16), PaddingMode.None);
        }
    }

    private byte[] Encrypt(byte[] data, int num, int gen, string method)
    {
        if (method == "Identity")
        {
            return data;
        }

        bool flag = method == "AESV2" || method == "AESV3";
        byte[] key = ObjectKey(num, gen, flag);
        if (!flag)
        {
            return Rc4(key, data);
        }

        using Aes aes = Aes.Create();
        aes.Key = key;
        byte[] bytes = RandomNumberGenerator.GetBytes(16);
        byte[] array = bytes;
        byte[] array2 = aes.EncryptCbc(data, bytes);
        int num2 = 0;
        byte[] array3 = new byte[array.Length + array2.Length];
        ReadOnlySpan<byte> readOnlySpan = new ReadOnlySpan<byte>(array);
        readOnlySpan.CopyTo(new Span<byte>(array3).Slice(num2, readOnlySpan.Length));
        num2 += readOnlySpan.Length;
        ReadOnlySpan<byte> readOnlySpan2 = new ReadOnlySpan<byte>(array2);
        readOnlySpan2.CopyTo(new Span<byte>(array3).Slice(num2, readOnlySpan2.Length));
        num2 += readOnlySpan2.Length;
        return array3;
    }

    public byte[] EncryptString(byte[] data, int num, int gen)
    {
        return Encrypt(data, num, gen, _stringMethod);
    }

    public byte[] EncryptStream(byte[] data, int num, int gen)
    {
        return Encrypt(data, num, gen, _streamMethod);
    }

    public byte[] DecryptStream(byte[] data, int num, int gen, PdfDict dict)
    {
        if (dict.TryGetValue("Filter", out object value)
            && value is List<object> source
            && source.OfType<PdfName>().Any((PdfName n) => n.Value == "Crypt"))
        {
            return data;
        }

        return Decrypt(data, num, gen, _streamMethod);
    }

    public object? DecryptObject(object? o, int num, int gen)
    {
        if (!(o is PdfString pdfString))
        {
            if (!(o is List<object> list))
            {
                if (!(o is PdfDict pdfDict))
                {
                    if (o is PdfStream pdfStream)
                    {
                        DecryptObject(pdfStream.Dict, num, gen);
                        return pdfStream;
                    }

                    return o;
                }

                if (pdfDict.TryGetValue("Type", out object value) && value is PdfName { Value: "XRef" })
                {
                    return pdfDict;
                }

                foreach (string item in pdfDict.Keys.ToList())
                {
                    pdfDict[item] = DecryptObject(pdfDict[item], num, gen);
                }

                return pdfDict;
            }

            for (int i = 0; i < list.Count; i++)
            {
                list[i] = DecryptObject(list[i], num, gen);
            }

            return list;
        }

        pdfString.Bytes = Decrypt(pdfString.Bytes, num, gen, _stringMethod);
        return pdfString;
    }
}
