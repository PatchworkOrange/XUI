using System.Text;

namespace XUI.Barcodes;

/// <summary>
/// QR Code (ISO/IEC 18004) encoder: numeric, alphanumeric or byte mode (UTF-8 with an ECI header when the text
/// isn't ASCII), the smallest version 1–40 that fits, Reed–Solomon error correction over GF(256), block
/// interleaving, and the mask with the lowest penalty score (or a fixed one).
/// </summary>
public static class QrEncoder
{
    // error-correction codewords per block and number of blocks, by level (L, M, Q, H) and version (index 1–40)
    private static readonly int[][] EccPerBlock =
    [
        [
            -1,
            7,
            10,
            15,
            20,
            26,
            18,
            20,
            24,
            30,
            18,
            20,
            24,
            26,
            30,
            22,
            24,
            28,
            30,
            28,
            28,
            28,
            28,
            30,
            30,
            26,
            28,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30],
        [
            -1,
            10,
            16,
            26,
            18,
            24,
            16,
            18,
            22,
            22,
            26,
            30,
            22,
            22,
            24,
            24,
            28,
            28,
            26,
            26,
            26,
            26,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28,
            28],
        [
            -1,
            13,
            22,
            18,
            26,
            18,
            24,
            18,
            22,
            20,
            24,
            28,
            26,
            24,
            20,
            30,
            24,
            28,
            28,
            26,
            30,
            28,
            30,
            30,
            30,
            30,
            28,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30],
        [
            -1,
            17,
            28,
            22,
            16,
            22,
            28,
            26,
            26,
            24,
            28,
            24,
            28,
            22,
            24,
            24,
            30,
            28,
            28,
            26,
            28,
            30,
            24,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30,
            30],
    ];

    private static readonly int[][] Blocks =
    [
        [
            -1,
            1,
            1,
            1,
            1,
            1,
            2,
            2,
            2,
            2,
            4,
            4,
            4,
            4,
            4,
            6,
            6,
            6,
            6,
            7,
            8,
            8,
            9,
            9,
            10,
            12,
            12,
            12,
            13,
            14,
            15,
            16,
            17,
            18,
            19,
            19,
            20,
            21,
            22,
            24,
            25],
        [
            -1,
            1,
            1,
            1,
            2,
            2,
            4,
            4,
            4,
            5,
            5,
            5,
            8,
            9,
            9,
            10,
            10,
            11,
            13,
            14,
            16,
            17,
            17,
            18,
            20,
            21,
            23,
            25,
            26,
            28,
            29,
            31,
            33,
            35,
            37,
            38,
            40,
            43,
            45,
            47,
            49],
        [
            -1,
            1,
            1,
            2,
            2,
            4,
            4,
            6,
            6,
            8,
            8,
            8,
            10,
            12,
            16,
            12,
            17,
            16,
            18,
            21,
            20,
            23,
            23,
            25,
            27,
            29,
            34,
            34,
            35,
            38,
            40,
            43,
            45,
            48,
            51,
            53,
            56,
            59,
            62,
            65,
            68],
        [
            -1,
            1,
            1,
            2,
            4,
            4,
            4,
            5,
            6,
            8,
            8,
            11,
            11,
            16,
            16,
            18,
            16,
            19,
            21,
            25,
            25,
            25,
            34,
            30,
            32,
            35,
            37,
            40,
            42,
            45,
            48,
            51,
            54,
            57,
            60,
            63,
            66,
            70,
            74,
            77,
            81],
    ];

    private const string Alnum = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

    /// <summary>
    /// Modules in the symbol's data area (everything that isn't a function pattern).
    /// </summary>
    internal static int RawDataModules(int ver)
    {
        int r = (16 * ver + 128) * ver + 64;

        if (ver >= 2)
        {
            int n = ver / 7 + 2;
            r -= (25 * n - 10) * n - 55;
            if (ver >= 7)
            {
                r -= 36;
            }
        }

        return r;
    }

    /// <summary>
    /// Data codewords a version / level holds
    /// .
    /// </summary>
    public static int DataCodewords(
        int ver,
        QrErrorCorrection ecl) => RawDataModules(ver) / 8 - EccPerBlock[(int)ecl][ver] * Blocks[(int)ecl][ver];

    /// <summary>
    /// The level's 2-bit value in the format information (L 01, M 00, Q 11, H 10).
    /// </summary>
    private static int FormatBitsOf(QrErrorCorrection e) => e switch
    {
        QrErrorCorrection.L => 1,
        QrErrorCorrection.M => 0,
        QrErrorCorrection.Q => 3,
        _ => 2
    };

    /// <summary>
    /// The 15 format bits (level + mask, BCH-protected and masked) as drawn.
    /// </summary>
    public static int FormatBits(QrErrorCorrection ecl, int mask)
    {
        int data = FormatBitsOf(ecl) << 3 | mask;
        int rem = data;
        for (int i = 0; i < 10; i++)
        {
            rem = (rem << 1) ^ ((rem >> 9) * 0x537);
        }

        return (data << 10 | rem) ^ 0x5412;
    }

    /// <summary>
    /// Encodes text; throws ArgumentException when it is too long for version 40 at this level.
    /// </summary>
    public static bool[,] Encode(
        string text,
        QrErrorCorrection ecl = QrErrorCorrection.M,
        int mask = -1,
        int minVersion = 1) => Encode(text, ecl, mask, minVersion, out _);

    public static bool[,] Encode(string text, QrErrorCorrection ecl, int mask, int minVersion, out int version)
    {
        // pick the densest single mode for the whole text
        bool numeric = text.Length > 0 && text.All(char.IsAsciiDigit);
        bool alnum = !numeric && text.All(c => Alnum.Contains(c));
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        bool eci = !numeric && !alnum && bytes.Any(b => b >= 0x80);
        int mode = numeric ? 1 : alnum ? 2 : 4;
        int count = numeric || alnum ? text.Length : bytes.Length;

        int CountBits(int ver) => mode switch
        {
            1 => ver <= 9 ? 10
            : ver <= 26 ? 12
            : 14,
            2 => ver <= 9 ? 9
                        : ver <= 26 ? 11
                        : 13,
            _ => ver <= 9 ? 8 : 16
        };

        int payload = mode switch
        {
            1 => text.Length / 3 * 10 + (text.Length % 3 == 1
            ? 4
            : text.Length % 3 == 2 ? 7 : 0),
            2 => text.Length / 2 * 11 + (text.Length % 2) * 6,
            _ => bytes.Length * 8
        };

        version = -1;
        for (int v = Math.Clamp(minVersion, 1, 40); v <= 40; v++)
        {
            if ((eci ? 12 : 0) + 4 + CountBits(v) + payload <= DataCodewords(v, ecl) * 8)
            {
                version = v;
                break;
            }
        }

        if (version < 0)
        {
            throw new ArgumentException($"Too much data for a QR code at level {ecl} ({text.Length:N0} characters).");
        }

        // bit stream
        var bits = new List<bool>();
        void Put(int value, int n)
        {
            for (int i = n - 1; i >= 0; i--)
            {
                bits.Add(((value >> i) & 1) != 0);
            }
        }

        if (eci)
        {
            Put(0b0111, 4);
            Put(26, 8);
        } // ECI 26 = UTF-8

        Put(mode, 4);
        Put(count, CountBits(version));

        if (mode == 1)
        {
            for (int i = 0; i < text.Length; i += 3)
            {
                int n = Math.Min(3, text.Length - i);
                Put(int.Parse(text.AsSpan(i, n)), n * 3 + 1);
            }
        }
        else if (mode == 2)
        {
            for (int i = 0; i < text.Length; i += 2)
            {
                if (i + 1 < text.Length)
                {
                    Put(Alnum.IndexOf(text[i]) * 45 + Alnum.IndexOf(text[i + 1]), 11);
                }
                else
                {
                    Put(Alnum.IndexOf(text[i]), 6);
                }
            }
        }
        else
        {
            foreach (var b in bytes)
            {
                Put(b, 8);
            }
        }

        int capacity = DataCodewords(version, ecl) * 8;
        Put(0, Math.Min(4, capacity - bits.Count)); // terminator

        while (bits.Count % 8 != 0)
        {
            bits.Add(false);
        }

        for (int pad = 0xEC; bits.Count < capacity; pad ^= 0xEC ^ 0x11)
        {
            Put(pad, 8);
        }

        var data = new byte[bits.Count / 8];
        for (int i = 0; i < bits.Count; i++)
        {
            if (bits[i])
            {
                data[i >> 3] |= (byte)(0x80 >> (i & 7));
            }
        }

        var codewords = AddEccAndInterleave(data, version, ecl);

        return Draw(codewords, version, ecl, mask);
    }

    /// <summary>
    /// Splits the data into blocks, appends each block's Reed–Solomon codewords and interleaves them.
    /// </summary>
    internal static byte[] AddEccAndInterleave(byte[] data, int ver, QrErrorCorrection ecl)
    {
        int numBlocks = Blocks[(int)ecl][ver];
        int eccLen = EccPerBlock[(int)ecl][ver];
        int raw = RawDataModules(ver) / 8;
        int numShort = numBlocks - raw % numBlocks;
        int shortLen = raw / numBlocks;
        var divisor = RsDivisor(eccLen);
        var blocks = new List<byte[]>();

        for (int i = 0, k = 0; i < numBlocks; i++)
        {
            int dataLen = shortLen - eccLen + (i < numShort ? 0 : 1);
            var dat = data.AsSpan(k, dataLen).ToArray();
            k += dataLen;
            var ecc = RsRemainder(dat, divisor);

            // short blocks get a placeholder byte so every block has the same length while interleaving
            var block = new byte[shortLen + 1];
            dat.CopyTo(block, 0);
            ecc.CopyTo(block, i < numShort ? dataLen + 1 : dataLen);
            blocks.Add(block);
        }

        var result = new List<byte>(raw);

        for (int i = 0; i < shortLen + 1; i++)
        {
            for (int j = 0; j < blocks.Count; j++)
            {
                if (i != shortLen - eccLen || j >= numShort)
                {
                    result.Add(blocks[j][i]);
                }
            }
        }

        return [.. result];
    }

    private static byte Mul(byte x, byte y)
    {
        int z = 0;
        for (int i = 7; i >= 0; i--)
        {
            z = (z << 1) ^ ((z >> 7) * 0x11D);
            z ^= ((y >> i) & 1) * x;
        }

        return (byte)z;
    }

    internal static byte[] RsDivisor(int degree)
    {
        var r = new byte[degree];
        r[degree - 1] = 1;
        byte root = 1;

        for (int i = 0; i < degree; i++)
        {
            for (int j = 0; j < r.Length; j++)
            {
                r[j] = Mul(r[j], root);
                if (j + 1 < r.Length)
                {
                    r[j] ^= r[j + 1];
                }
            }

            root = Mul(root, 2);
        }

        return r;
    }

    internal static byte[] RsRemainder(byte[] data, byte[] divisor)
    {
        var r = new byte[divisor.Length];

        foreach (var b in data)
        {
            byte factor = (byte)(b ^ r[0]);
            Array.Copy(r, 1, r, 0, r.Length - 1);

            r[^1] = 0;
            for (int i = 0; i < r.Length; i++)
            {
                r[i] ^= Mul(divisor[i], factor);
            }
        }

        return r;
    }

    /// <summary>
    /// Evaluates a received block as a polynomial at α^i (all zero = no errors); used by the tests.
    /// </summary>
    internal static byte Syndrome(byte[] block, int i)
    {
        byte x = 1;
        for (int k = 0; k < i; k++)
        {
            x = Mul(x, 2);
        }

        byte s = 0;
        foreach (var b in block)
        {
            s
                            = (byte)(Mul(s, x) ^ b);
        }

        return s;
    }

    #region Reading back (used by the tests to prove a symbol decodes)

    /// <summary>
    /// Reads a symbol back: format (level, mask), codewords, Reed–Solomon check of every block, and the text.
    /// </summary>
    internal static (string Text, QrErrorCorrection Level, int Mask, bool EccOk, int Version) Decode(bool[,] sym)
    {
        int size = sym.GetLength(0);
        int ver = (size - 17) / 4;
        // function modules: draw an empty symbol of this version
        var blank = Draw(
            new byte[RawDataModules(ver) / 8],
            ver,
            QrErrorCorrection.L,
            0,
            out var fn);

        int fmt = 0;
        int[] fx = [8, 8, 8, 8, 8, 8, 8, 8, 7, 5, 4, 3, 2, 1, 0];
        int[] fy = [0, 1, 2, 3, 4, 5, 7, 8, 8, 8, 8, 8, 8, 8, 8];

        for (int i = 0; i < 15; i++)
        {
            if (sym[fy[i], fx[i]])
            {
                fmt |= 1 << i;
            }
        }

        QrErrorCorrection level = QrErrorCorrection.L;
        int mask = -1;

        foreach (var e in Enum.GetValues<QrErrorCorrection>())
        {
            for (int k = 0; k < 8; k++)
            {
                if (FormatBits(e, k) == fmt)
                {
                    level = e;
                    mask = k;
                }
            }
        }

        if (mask < 0)
        {
            return (string.Empty, level, -1, false, ver);
        }

        var m = (bool[,])sym.Clone();
        ApplyMask(m, fn, size, mask);

        var bytes = new byte[RawDataModules(ver) / 8];
        int bit = 0;

        for (int right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6)
            {
                right = 5;
            }

            for (int vert = 0; vert < size; vert++)
            {
                for (int j = 0; j < 2; j++)
                {
                    int x = right - j;
                    bool up = ((right + 1) & 2) == 0;
                    int y = up ? size - 1 - vert : vert;

                    if (fn[y, x] || bit >= bytes.Length * 8)
                    {
                        continue;
                    }

                    if (m[y, x])
                    {
                        bytes[bit >> 3] |= (byte)(0x80 >> (bit & 7));
                    }

                    bit++;
                }
            }
        }

        // de-interleave
        int numBlocks = Blocks[(int)level][ver];
        int eccLen = EccPerBlock[(int)level][ver];
        int raw = bytes.Length;

        int numShort = numBlocks - raw % numBlocks;
        int shortLen = raw / numBlocks;

        var blocks = Enumerable.Range(0, numBlocks)
            .Select(_ => new byte[shortLen + 1])
            .ToArray();

        int kk = 0;
        for (int i = 0; i < shortLen + 1; i++)
        {
            for (int j = 0; j < numBlocks; j++)
            {
                if (i != shortLen - eccLen || j >= numShort)
                {
                    blocks[j][i] = bytes[kk++];
                }
            }
        }

        bool ok = true;
        var data = new List<byte>();

        for (int j = 0; j < numBlocks; j++)
        {
            int dataLen = shortLen - eccLen + (j < numShort ? 0 : 1);

            var full = blocks[j]
                .Take(dataLen)
                .Concat(blocks[j]
                .Skip(j < numShort ? dataLen + 1 : dataLen)
                .Take(eccLen))
                .ToArray();

            for (int i = 0; i < eccLen; i++)
            {
                if (Syndrome(full, i) != 0)
                {
                    ok = false;
                }
            }

            data.AddRange(full.Take(dataLen));
        }

        // parse the bit stream
        int p = 0;
        int Read(int n)
        {
            int v = 0;
            for (int i = 0; i < n; i++, p++)
            {
                v = v << 1 | ((data[p >> 3] >> (7 - (p & 7))) & 1);
            }

            return v;
        }

        var sb = new StringBuilder();
        var utf = new List<byte>();

        while (p + 4 <= data.Count * 8)
        {
            int mode = Read(4);
            if (mode == 0)
            {
                break;
            }

            if (mode == 7)
            {
                Read(8);
                continue;
            }

            int cb = mode switch
            {
                1 => ver <= 9 ? 10 : ver <= 26 ? 12 : 14,
                2 => ver <= 9 ? 9 : ver <= 26 ? 11 : 13,
                _ => ver <= 9 ? 8 : 16
            };

            int count = Read(cb);

            if (mode == 1)
            {
                for (int i = 0; i < count; i += 3)
                {
                    int n = Math.Min(3, count - i);
                    sb.Append(Read(n * 3 + 1).ToString().PadLeft(n, '0'));
                }
            }

            else if (mode == 2)
            {
                for (int i = 0; i < count; i += 2)
                {
                    if (i + 1 < count)
                    {
                        int v = Read(11);
                        sb.Append(Alnum[v / 45]).Append(Alnum[v % 45]);
                    }
                    else
                    {
                        sb.Append(Alnum[Read(6)]);
                    }
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    utf.Add((byte)Read(8));
                }

                sb.Append(Encoding.UTF8.GetString([.. utf]));
                utf.Clear();
            }
        }

        return (sb.ToString(), level, mask, ok, ver);
    }

    #endregion

    #region Drawing

    private static bool[,] Draw(byte[] codewords, int ver, QrErrorCorrection ecl, int fixedMask) =>
        Draw(codewords, ver, ecl, fixedMask, out _);

    private static bool[,] Draw(byte[] codewords, int ver, QrErrorCorrection ecl, int fixedMask, out bool[,] functionMap)
    {
        int size = ver * 4 + 17;
        var m = new bool[size, size];      // [y, x]
        var fn = new bool[size, size];
        functionMap = fn;

        void Set(int x, int y, bool dark)
        {
            m[y, x] = dark;
            fn[y, x] = true;
        }

        for (int i = 0; i < size; i++)
        {
            Set(6, i, i % 2 == 0);
            Set(i, 6, i % 2 == 0);
        }

        void Finder(int cx, int cy)
        {
            for (int dy = -4; dy <= 4; dy++)
            {
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = cx + dx;
                    int y = cy + dy;
                    int d = Math.Max(Math.Abs(dx),
                                            Math.Abs(dy));

                    if (x >= 0 && x < size && y >= 0 && y < size)
                    {
                        Set(x, y, d != 2 && d != 4);
                    }
                }
            }
        }

        Finder(3, 3);
        Finder(size - 4, 3);
        Finder(3, size - 4);

        var align = AlignmentPositions(ver);

        for (int i = 0; i < align.Length; i++)
        {
            for (int j = 0; j < align.Length; j++)
            {
                if (i == 0 && j == 0 || i == 0 && j == align.Length - 1 || i == align.Length - 1 && j == 0)
                {
                    continue;
                }

                for (int dy = -2; dy <= 2; dy++)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        Set(align[i] + dx, align[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                    }
                }
            }
        }

        DrawFormat(m, fn, size, ecl, 0); // reserves the format area

        if (ver >= 7)
        {
            int rem = ver;
            for (int i = 0; i < 12; i++)
            {
                rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
            }

            long vb = (long)ver << 12 | (uint)rem;
            for (int i = 0; i < 18; i++)
            {
                bool bit = ((vb >> i) & 1) != 0;
                int a = size - 11 + i % 3;
                int b = i / 3;

                Set(a, b, bit);
                Set(b, a, bit);
            }
        }

        // codewords in the zig-zag order: two-module columns from the right, alternating up and down
        int bitIndex = 0;
        int total = codewords.Length * 8;

        for (int right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6)
            {
                right = 5;
            }

            for (int vert = 0; vert < size; vert++)
            {
                for (int j = 0; j < 2; j++)
                {
                    int x = right - j;
                    bool upward = ((right + 1) & 2) == 0;
                    int y = upward ? size - 1 - vert : vert;
                    if (fn[y, x] || bitIndex >= total)
                    {
                        continue;
                    }

                    m[y, x] = ((codewords[bitIndex >> 3] >> (7 - (bitIndex & 7))) & 1) != 0;
                    bitIndex++;
                }
            }
        }

        int mask = fixedMask;

        if (mask < 0)
        {
            int best = int.MaxValue;
            for (int k = 0; k < 8; k++)
            {
                ApplyMask(m, fn, size, k);
                DrawFormat(m, fn, size, ecl, k);

                int p = Penalty(m, size);
                if (p < best)
                {
                    best = p;
                    mask = k;
                }

                ApplyMask(m, fn, size, k); // undo (XOR)
            }
        }

        ApplyMask(m, fn, size, mask);
        DrawFormat(m, fn, size, ecl, mask);

        return m;
    }

    internal static int[] AlignmentPositions(int ver)
    {
        if (ver == 1)
        {
            return [];
        }

        int n = ver / 7 + 2;
        int size = ver * 4 + 17;
        int step = ver == 32
            ? 26
            : (ver * 4 + n * 2 + 1) / (n * 2 - 2) * 2;

        var r = new int[n];
        r[0] = 6;

        for (int i = n - 1, pos = size - 7; i >= 1; i--, pos -= step)
        {
            r[i] = pos;
        }

        return r;
    }

    private static void DrawFormat(bool[,] m, bool[,] fn, int size, QrErrorCorrection ecl, int mask)
    {
        int bits = FormatBits(ecl, mask);
        bool B(int i) => ((bits >> i) & 1) != 0;

        void Set(int x, int y, bool dark)
        {
            m[y, x] = dark;
            fn[y, x] = true;
        }

        for (int i = 0; i <= 5; i++)
        {
            Set(8, i, B(i));
        }

        Set(8, 7, B(6));
        Set(8, 8, B(7));
        Set(7, 8, B(8));

        for (int i = 9; i < 15; i++)
        {
            Set(14 - i, 8, B(i));
        }

        for (int i = 0; i < 8; i++)
        {
            Set(size - 1 - i, 8, B(i));
        }

        for (int i = 8; i < 15; i++)
        {
            Set(8, size - 15 + i, B(i));
        }

        Set(8, size - 8, true); // always dark
    }

    private static void ApplyMask(bool[,] m, bool[,] fn, int size, int mask)
    {
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (fn[y, x])
                {
                    continue;
                }

                bool invert = mask switch
                {
                    0 => (x + y) % 2 == 0,
                    1 => y % 2 == 0,
                    2 => x % 3 == 0,
                    3 => (x + y) % 3 == 0,
                    4 => (x / 3 + y / 2) % 2 == 0,
                    5 => x * y % 2 + x * y % 3 == 0,
                    6 => (x * y % 2 + x * y % 3) % 2 == 0,
                    _ => ((x + y) % 2 + x * y % 3) % 2 == 0,
                };

                if (invert)
                {
                    m[y, x] = !m[y, x];
                }
            }
        }
    }

    /// <summary>
    /// The standard penalty: long runs, 2×2 blocks, finder look-alikes and dark / light balance.
    /// </summary>
    internal static int Penalty(bool[,] m, int size)
    {
        int p = 0;
        bool At(int a, int b, bool rows) => rows ? m[a, b] : m[b, a];

        for (int pass = 0; pass < 2; pass++)
        {
            bool rows = pass == 0;

            for (int a = 0; a < size; a++)
            {
                int run = 1;

                for (int b = 1; b < size; b++)
                {
                    if (At(a, b, rows) == At(a, b - 1, rows))
                    {
                        run++;

                        if (run == 5)
                        {
                            p += 3;
                        }
                        else if (run > 5)
                        {
                            p++;
                        }
                    }

                    else
                    {
                        run = 1;
                    }
                }

                // 1:1:3:1:1 with four light modules on one side
                for (int b = 0; b + 10 < size; b++)
                {
                    bool core = At(a, b + 4, rows)
                        && !At(a, b + 5, rows)
                        && At(a, b + 6, rows)
                        && At(a, b + 7, rows)
                        && At(a, b + 8, rows)
                        && !At(a, b + 9, rows)
                        && At(a, b + 10, rows);

                    if (core && !At(a, b, rows)
                        && !At(a, b + 1, rows)
                        && !At(a, b + 2, rows)
                        && !At(a, b + 3, rows))
                    {
                        p += 40;
                    }

                    bool core2 = At(a, b, rows)
                        && !At(a, b + 1, rows)
                        && At(a, b + 2, rows)
                        && At(a, b + 3, rows)
                        && At(a, b + 4, rows)
                        && !At(a, b + 5, rows)
                        && At(a, b + 6, rows);

                    if (core2 && !At(a, b + 7, rows)
                        && !At(a, b + 8, rows)
                        && !At(a, b + 9, rows)
                        && !At(a, b + 10, rows))
                    {
                        p += 40;
                    }
                }
            }
        }

        int dark = 0;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (m[y, x])
                {
                    dark++;
                }

                if (x + 1 < size && y + 1 < size && m[y, x]
                    == m[y, x + 1]
                    && m[y, x] == m[y + 1, x]
                    && m[y, x] == m[y + 1, x + 1])
                {
                    p += 3;
                }
            }
        }

        int totalModules = size * size;

        int k = (Math.Abs(dark * 20 - totalModules * 10)
            + totalModules - 1) / totalModules - 1;

        return p + k * 10;
    }

    #endregion
}
