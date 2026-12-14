namespace XUI.Barcodes;

/// <summary>
/// Code 128 (subsets B and C, switching to C for runs of digits), Code 39, EAN-13 / EAN-8 / UPC-A.
/// </summary>
public static class LinearEncoders
{
    #region Code 128

    // bar / space widths of the 107 symbols (each sums to 11 modules; the stop pattern to 13)
    internal static readonly string[] Code128Patterns =
    [
        "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312", "132212", "221213",
        "221312", "231212", "112232", "122132", "122231", "113222", "123122", "123221", "223211", "221132",
        "221231", "213212", "223112", "312131", "311222", "321122", "321221", "312212", "322112", "322211",
        "212123", "212321", "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313",
        "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121", "313121", "211331",
        "231131", "213113", "213311", "213131", "311123", "311321", "331121", "312113", "312311", "332111",
        "314111", "221411", "431111", "111224", "111422", "121124", "121421", "141122", "141221", "112214",
        "112412", "122114", "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111",
        "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112", "421211", "212141",
        "214121", "412121", "111143", "111341", "131141", "114113", "114311", "411113", "411311", "113141",
        "114131", "311141", "411131", "211412", "211214", "211232", "2331112",
    ];

    private const int StartB = 104;
    private const int StartC = 105;
    private const int CodeB = 100;
    private const int CodeC = 99;
    private const int Stop = 106;

    /// <summary>
    /// The symbol values (start, data, checksum, stop) for a text; printable ASCII only.
    /// </summary>
    public static List<int> Code128Values(string text)
    {
        if (text.Length == 0)
        {
            throw new ArgumentException("Code 128 needs some text.");
        }

        foreach (char ch in text)
        {
            if (ch < 32 || ch > 126)
            {
                throw new ArgumentException($"Code 128 here takes printable ASCII; \"{ch}\" can't be encoded.");
            }
        }

        int DigitRun(int i)
        {
            int n = 0;
            while (i + n < text.Length && char.IsAsciiDigit(text[i + n]))
            {
                n++;
            }

            return n;
        }

        var v = new List<int>();

        // start in C for a leading run of 4+ digits (or an all-digit text); an odd last digit finishes in B
        int lead = DigitRun(0);
        bool c = lead >= 4 || lead == text.Length && lead >= 2;

        v.Add(c ? StartC : StartB);

        int i = 0;
        while (i < text.Length)
        {
            int run = DigitRun(i);

            if (c)
            {
                if (run >= 2)
                {
                    v.Add(int.Parse(text.AsSpan(i, 2)));
                    i += 2;
                    continue;
                }

                v.Add(CodeB);
                c = false;
            }

            // switch to C for an even run of 4+ digits (or 6+ in the middle), to keep the symbol short
            if (run >= 4 && (i + run == text.Length || run >= 6))
            {
#pragma warning disable IDE0059 // Unnecessary assignment of a value
                if (run % 2 == 1)
                {
                    v.Add(text[i] - 32);
                    i++;
                    run--;
                }

                v.Add(CodeC);
                c = true;
                continue;
            }

            v.Add(text[i] - 32);
            i++;
        }

        int sum = v[0];
        for (int k = 1; k < v.Count; k++)
        {
            sum += v[k] * k;
        }

        v.Add(sum % 103);
        v.Add(Stop);
        return v;
    }

    public static LinearSymbol Code128(string text)
    {
        var mods = new List<bool>();

        foreach (var val in Code128Values(text))
        {
            AddWidths(mods, Code128Patterns[val]);
        }

        return new LinearSymbol
        {
            Modules = [.. mods],
            TextRuns = [(text, 0, mods.Count)],
            Encoded = text
        };
    }

    private static void AddWidths(List<bool> mods, string widths)
    {
        bool bar = true;

        foreach (char w in widths)
        {
            for (int k = 0; k < w - '0'; k++)
            {
                mods.Add(bar);
            }

            bar = !bar;
        }
    }

    #endregion

    #region Code 39

    /// <summary>
    /// The characters Code 39 can encode.
    /// </summary>
    public const string Code39Chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";

    // wide (1) / narrow (0) for bar, space, bar … (9 elements, 3 wide) — the last entry is the * start / stop
    internal static readonly string[] Code39Patterns =
    [
        "000110100", "100100001", "001100001", "101100000", "000110001", "100110000", "001110000", "000100101", "100100100", "001100100",
        "100001001", "001001001", "101001000", "000011001", "100011000", "001011000", "000001101", "100001100", "001001100", "000011100",
        "100000011", "001000011", "101000010", "000010011", "100010010", "001010010", "000000111", "100000110", "001000110", "000010110",
        "110000001", "011000001", "111000000", "010010001", "110010000", "011010000", "010000101", "110000100", "011000100", "010101000",
        "010100010", "010001010", "000101010", "010010100",
    ];

    public static LinearSymbol Code39(string text, bool checkDigit = false, int wideRatio = 3)
    {
        text = text.ToUpperInvariant();
        foreach (char c in text)
        {
            if (Code39Chars.IndexOf(c) < 0)
            {
                throw new ArgumentException($"Code 39 takes A–Z, 0–9 and - . space $ / + %; \"{c}\" can't be encoded.");
            }
        }

        if (checkDigit)
        {
            text += Code39Chars[text.Sum(c => Code39Chars.IndexOf(c)) % 43];
        }

        var mods = new List<bool>();
        void Char(string pattern)
        {
            for (int k = 0; k < 9; k++)
            {
                for (int n = 0; n < (pattern[k] == '1' ? wideRatio : 1); n++)
                {
                    mods.Add(k % 2 == 0);
                }
            }

            mods.Add(false); // inter-character gap
        }

        Char(Code39Patterns[^1]);
        foreach (char c in text)
        {
            Char(Code39Patterns[Code39Chars.IndexOf(c)]);
        }

        Char(Code39Patterns[^1]);
        mods.RemoveAt(mods.Count - 1);

        return new LinearSymbol
        {
            Modules = [.. mods],
            TextRuns = [("*" + text + "*", 0, mods.Count)],
            Encoded = text
        };
    }

    #endregion

    #region EAN / UPC

    private static readonly string[] L = [
        "0001101",
        "0011001",
        "0010011",
        "0111101",
        "0100011",
        "0110001",
        "0101111",
        "0111011",
        "0110111",
        "0001011"
    ];

    private static readonly string[] Parity = [
        "LLLLLL",
        "LLGLGG",
        "LLGGLG",
        "LLGGGL",
        "LGLLGG",
        "LGGLLG",
        "LGGGLL",
        "LGLGLG",
        "LGLGGL",
        "LGGLGL"
    ];

    private static string R(int d) =>
        new([.. L[d].Select(c => c == '0' ? '1' : '0')]);

    private static string G(int d) =>
        new([.. R(d).Reverse()]);

    /// <summary>
    /// The GS1 check digit for the digits before it (weights 3 and 1 from the right).
    /// </summary>
    public static int Gs1CheckDigit(string digits)
    {
        int sum = 0;
        for (int i = 0; i < digits.Length; i++)
        {
            sum += (digits[digits.Length - 1 - i] - '0') * (i % 2 == 0 ? 3 : 1);
        }

        return (10 - sum % 10) % 10;
    }

    /// <summary>
    /// Checks length and digits, adds the check digit (or verifies it when given).
    /// </summary>
    private static string WithCheck(string text, int length, string name)
    {
        if (!text.All(char.IsAsciiDigit) || text.Length != length - 1 && text.Length != length)
        {
            throw new ArgumentException($"{name} needs {length - 1} digits (or {length} with the check digit).");
        }

        int check = Gs1CheckDigit(text[..(length - 1)]);
        if (text.Length == length && text[^1] - '0' != check)
        {
            throw new ArgumentException($"The check digit should be {check}.");
        }

        return text[..(length - 1)] + check;
    }

    public static LinearSymbol Ean13(string text) =>
        Ean13Core(WithCheck(text, 13, "EAN-13"), upc: false);

    /// <summary>
    /// UPC-A: 11 digits (+ check); drawn as EAN-13 with a leading 0 and the digits laid out the UPC way.
    /// </summary>
    public static LinearSymbol UpcA(string text) =>
        Ean13Core("0" + WithCheck(text, 12, "UPC-A"), upc: true);

    private static LinearSymbol Ean13Core(string code, bool upc)
    {
        var mods = new List<bool>();
        var guards = new List<bool>();
        void Add(string bits, bool guard)
        {
            foreach (char c in bits)
            {
                mods.Add(c == '1');
                guards.Add(guard);
            }
        }

        int first = code[0] - '0';

        Add("101", true);

        for (int i = 1; i <= 6; i++)
        {
            Add(Parity[first][i - 1] == 'L'
                ? L[code[i] - '0']
                : G(code[i] - '0'), upc && i == 1);
        }

        Add("01010", true);

        for (int i = 7; i <= 12; i++)
        {
            Add(R(code[i] - '0'), upc && i == 12);
        }

        Add("101", true);

        List<(string, int, int)> runs = upc
            ? [(code[1].ToString(), -9, -2),
                (code[2..7], 10, 45),
                (code[7..12], 50, 85),
                (code[12].ToString(), 96, 103)]
            : [(code[0].ToString(), -9, -2),
                (code[1..7], 3, 45),
                (code[7..13], 50, 92)];

        return new LinearSymbol
        {
            Modules = [.. mods],
            Guards = [.. guards],
            TextRuns = runs,
            Encoded = upc ? code[1..] : code
        };
    }

    public static LinearSymbol Ean8(string text)
    {
        var code = WithCheck(text, 8, "EAN-8");
        var mods = new List<bool>();
        var guards = new List<bool>();

        void Add(string bits, bool guard)
        {
            foreach (char c in bits)
            {
                mods.Add(c == '1');
                guards.Add(guard);
            }
        }

        Add("101", true);

        for (int i = 0; i < 4; i++)
        {
            Add(L[code[i] - '0'], false);
        }

        Add("01010", true);

        for (int i = 4; i < 8; i++)
        {
            Add(R(code[i] - '0'), false);
        }

        Add("101", true);

        return new LinearSymbol
        {
            Modules = [.. mods],
            Guards = [.. guards],
            TextRuns = [(code[..4], 3, 31), (code[4..], 36, 64)],
            Encoded = code
        };
    }

    #endregion
}
