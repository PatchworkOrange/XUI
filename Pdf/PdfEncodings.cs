using System.Globalization;
using System.Text;

namespace XUI.Pdf;

internal static class PdfEncodings
{
    public static readonly string?[] WinAnsi = BuildWinAnsi();

    public static readonly string?[] MacRoman = BuildMacRoman();

    public static readonly string?[] Standard = BuildStandard();

    private static readonly Dictionary<string, string> s_names = new Dictionary<string, string>
    {
        ["space"] = " ",
        ["exclam"] = "!",
        ["quotedbl"] = "\"",
        ["numbersign"] = "#",
        ["dollar"] = "$",
        ["percent"] = "%",
        ["ampersand"] = "&",
        ["quotesingle"] = "'",
        ["quoteright"] = "’",
        ["quoteleft"] = "‘",
        ["parenleft"] = "(",
        ["parenright"] = ")",
        ["asterisk"] = "*",
        ["plus"] = "+",
        ["comma"] = ",",
        ["hyphen"] = "-",
        ["minus"] = "−",
        ["period"] = ".",
        ["slash"] = "/",
        ["zero"] = "0",
        ["one"] = "1",
        ["two"] = "2",
        ["three"] = "3",
        ["four"] = "4",
        ["five"] = "5",
        ["six"] = "6",
        ["seven"] = "7",
        ["eight"] = "8",
        ["nine"] = "9",
        ["colon"] = ":",
        ["semicolon"] = ";",
        ["less"] = "<",
        ["equal"] = "=",
        ["greater"] = ">",
        ["question"] = "?",
        ["at"] = "@",
        ["bracketleft"] = "[",
        ["backslash"] = "\\",
        ["bracketright"] = "]",
        ["asciicircum"] = "^",
        ["underscore"] = "_",
        ["grave"] = "`",
        ["braceleft"] = "{",
        ["bar"] = "|",
        ["braceright"] = "}",
        ["asciitilde"] = "~",
        ["bullet"] = "•",
        ["endash"] = "–",
        ["emdash"] = "—",
        ["quotedblleft"] = "“",
        ["quotedblright"] = "”",
        ["quotesinglbase"] = "‚",
        ["quotedblbase"] = "„",
        ["ellipsis"] = "…",
        ["fi"] = "fi",
        ["fl"] = "fl",
        ["ff"] = "ff",
        ["ffi"] = "ffi",
        ["ffl"] = "ffl",
        ["copyright"] = "©",
        ["registered"] = "®",
        ["trademark"] = "™",
        ["degree"] = "°",
        ["plusminus"] = "±",
        ["multiply"] = "×",
        ["divide"] = "÷",
        ["Euro"] = "€",
        ["sterling"] = "£",
        ["yen"] = "¥",
        ["cent"] = "¢",
        ["section"] = "§",
        ["paragraph"] = "¶",
        ["dagger"] = "†",
        ["daggerdbl"] = "‡",
        ["periodcentered"] = "·",
        ["germandbls"] = "ß",
        ["ae"] = "æ",
        ["AE"] = "Æ",
        ["oe"] = "œ",
        ["OE"] = "Œ",
        ["oslash"] = "ø",
        ["Oslash"] = "Ø",
        ["eth"] = "ð",
        ["Eth"] = "Ð",
        ["thorn"] = "þ",
        ["Thorn"] = "Þ",
        ["dotlessi"] = "ı",
        ["lslash"] = "ł",
        ["Lslash"] = "Ł",
        ["guillemotleft"] = "«",
        ["guillemotright"] = "»",
        ["guilsinglleft"] = "‹",
        ["guilsinglright"] = "›",
        ["exclamdown"] = "¡",
        ["questiondown"] = "¿",
        ["nbspace"] = "\u00a0",
        ["sfthyphen"] = "\u00ad",
        ["florin"] = "ƒ",
        ["perthousand"] = "‰",
        ["onehalf"] = "½",
        ["onequarter"] = "¼",
        ["threequarters"] = "¾",
        ["mu"] = "µ",
        ["ordfeminine"] = "ª",
        ["ordmasculine"] = "º",
        ["currency"] = "¤",
        ["brokenbar"] = "¦",
        ["logicalnot"] = "¬",
        ["macron"] = "\u00af",
        ["acute"] = "\u00b4",
        ["cedilla"] = "\u00b8",
        ["dieresis"] = "\u00a8",
        ["circumflex"] = "ˆ",
        ["tilde"] = "\u02dc",
        ["arrowright"] = "→",
        ["arrowleft"] = "←",
        ["checkmark"] = "✓"
    };

    private static readonly Dictionary<string, char> s_accents = new Dictionary<string, char>
    {
        ["acute"] = '\u0301',
        ["grave"] = '\u0300',
        ["circumflex"] = '\u0302',
        ["dieresis"] = '\u0308',
        ["tilde"] = '\u0303',
        ["ring"] = '\u030a',
        ["cedilla"] = '\u0327',
        ["caron"] = '\u030c',
        ["macron"] = '\u0304',
        ["breve"] = '\u0306',
        ["ogonek"] = '\u0328',
        ["dotaccent"] = '\u0307',
        ["hungarumlaut"] = '\u030b'
    };

    private static readonly int[] s_helvetica = new int[95]
    {
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333,
        389, 584, 278, 333, 278, 278, 556, 556, 556, 556,
        556, 556, 556, 556, 556, 556, 278, 278, 584, 584,
        584, 556, 1015, 667, 667, 722, 722, 667, 611, 778,
        722, 278, 500, 667, 556, 833, 722, 778, 667, 778,
        722, 667, 611, 722, 667, 944, 667, 667, 611, 278,
        278, 278, 469, 556, 333, 556, 556, 500, 556, 556,
        278, 556, 556, 222, 222, 500, 222, 833, 556, 556,
        556, 556, 333, 500, 278, 556, 500, 722, 500, 500,
        500, 334, 260, 334, 584
    };

    private static readonly int[] s_helveticaBold = new int[95]
    {
        278, 333, 474, 556, 556, 889, 722, 238, 333, 333,
        389, 584, 278, 333, 278, 278, 556, 556, 556, 556,
        556, 556, 556, 556, 556, 556, 333, 333, 584, 584,
        584, 611, 975, 722, 722, 722, 722, 667, 611, 778,
        722, 278, 556, 722, 611, 833, 722, 778, 667, 778,
        722, 667, 611, 722, 667, 944, 667, 667, 611, 333,
        278, 333, 584, 556, 333, 556, 611, 556, 611, 556,
        333, 611, 611, 278, 278, 556, 278, 889, 611, 611,
        611, 611, 389, 556, 333, 611, 556, 778, 556, 556,
        500, 389, 280, 389, 584
    };

    private static readonly int[] s_times = new int[95]
    {
        250, 333, 408, 500, 500, 833, 778, 180, 333, 333,
        500, 564, 250, 333, 250, 278, 500, 500, 500, 500,
        500, 500, 500, 500, 500, 500, 278, 278, 564, 564,
        564, 444, 921, 722, 667, 667, 722, 611, 556, 722,
        722, 333, 389, 722, 611, 889, 722, 722, 556, 722,
        667, 556, 611, 722, 722, 944, 722, 722, 611, 333,
        278, 333, 469, 500, 333, 444, 500, 444, 500, 444,
        333, 500, 500, 278, 278, 500, 278, 778, 500, 500,
        500, 500, 333, 389, 278, 500, 500, 722, 500, 500,
        444, 480, 200, 480, 541
    };

    private static string?[] BuildWinAnsi()
    {
        string[] array = new string[256];
        for (int i = 32; i < 256; i++)
        {
            array[i] = ((char)i).ToString();
        }

        for (int j = 0; j < 32; j++)
        {
            array[128 + j] = (("€\0‚ƒ„…†‡ˆ‰Š‹Œ\0Ž\0\0‘’“”•–—\u02dc™š›œ\0žŸ"[j] == '\0')
                ? null
                : "€\0‚ƒ„…†‡ˆ‰Š‹Œ\0Ž\0\0‘’“”•–—\u02dc™š›œ\0žŸ"[j].ToString());
        }

        array[127] = null;
        return array;
    }

    private static string?[] BuildMacRoman()
    {
        string[] array = new string[256];
        for (int i = 32; i < 127; i++)
        {
            array[i] = ((char)i).ToString();
        }

        for (int j = 0; j < "ÄÅÇÉÑÖÜáàâäãåçéèêëíìîïñóòôöõúùûü†°¢£§•¶ß®©™\u00b4\u00a8≠ÆØ∞±≤≥¥µ∂∑∏π∫ªºΩæø¿¡¬√ƒ≈∆«»… ÀÃÕŒœ–—“”‘’÷◊ÿŸ⁄€‹›ﬁﬂ‡·‚„‰ÂÊÁËÈÍÎÏÌÓÔ\uf8ffÒÚÛÙıˆ\u02dc\u00af\u02d8\u02d9\u02da\u00b8\u02dd\u02dbˇ".Length
            && j < 128; j++)
        {
            array[128 + j] = "ÄÅÇÉÑÖÜáàâäãåçéèêëíìîïñóòôöõúùûü†°¢£§•¶ß®©™\u00b4\u00a8≠ÆØ∞±≤≥¥µ∂∑∏π∫ªºΩæø¿¡¬√ƒ≈∆«»… ÀÃÕŒœ–—“”‘’÷◊ÿŸ⁄€‹›ﬁﬂ‡·‚„‰ÂÊÁËÈÍÎÏÌÓÔ\uf8ffÒÚÛÙıˆ\u02dc\u00af\u02d8\u02d9\u02da\u00b8\u02dd\u02dbˇ"[j].ToString();
        }

        return array;
    }

    private static string?[] BuildStandard()
    {
        string[] array = new string[256];
        for (int i = 32; i < 127; i++)
        {
            array[i] = ((char)i).ToString();
        }

        array[39] = "’";
        array[96] = "‘";
        Dictionary<int, string> dictionary = new Dictionary<int, string>
        {
            [161] = "¡",
            [162] = "¢",
            [163] = "£",
            [164] = "⁄",
            [165] = "¥",
            [166] = "ƒ",
            [167] = "§",
            [168] = "¤",
            [169] = "'",
            [170] = "“",
            [171] = "«",
            [172] = "‹",
            [173] = "›",
            [174] = "ﬁ",
            [175] = "ﬂ",
            [177] = "–",
            [178] = "†",
            [179] = "‡",
            [180] = "·",
            [182] = "¶",
            [183] = "•",
            [184] = "‚",
            [185] = "„",
            [186] = "”",
            [187] = "»",
            [188] = "…",
            [189] = "‰",
            [191] = "¿",
            [193] = "`",
            [194] = "\u00b4",
            [195] = "ˆ",
            [196] = "\u02dc",
            [197] = "\u00af",
            [198] = "\u02d8",
            [199] = "\u02d9",
            [200] = "\u00a8",
            [202] = "\u02da",
            [203] = "\u00b8",
            [205] = "\u02dd",
            [206] = "\u02db",
            [207] = "ˇ",
            [208] = "—",
            [225] = "Æ",
            [227] = "ª",
            [232] = "Ł",
            [233] = "Ø",
            [234] = "Œ",
            [235] = "º",
            [241] = "æ",
            [245] = "ı",
            [248] = "ł",
            [249] = "ø",
            [250] = "œ",
            [251] = "ß"
        };
        foreach (KeyValuePair<int, string> item in dictionary)
        {
            array[item.Key] = item.Value;
        }

        return array;
    }

    public static string? GlyphToUnicode(string name)
    {
        if (s_names.TryGetValue(name, out string value))
        {
            return value;
        }

        if (name.Length == 1)
        {
            return name;
        }

        int num = name.IndexOf('.');
        if (num > 0)
        {
            name = name.Substring(0, num);
        }

        if (name.StartsWith("uni", StringComparison.Ordinal)
            && name.Length >= 7
            && int.TryParse(name.Substring(3, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result))
        {
            return char.ConvertFromUtf32(result);
        }

        int result2 = name.Length;
        if ((result2 == 5 || result2 == 6 || result2 == 7)
            && name[0] == 'u'
            && int.TryParse(name.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result3)
            && result3 < 1114112)
        {
            return char.ConvertFromUtf32(result3);
        }

        if (name.Length > 1 && char.IsLetter(name[0]) && s_accents.TryGetValue(name.Substring(1), out var value2))
        {
            return string.Concat(new ReadOnlySpan<char>(name[0]), new ReadOnlySpan<char>((char)value2)).Normalize(NormalizationForm.FormC);
        }

        if (name.StartsWith('g') && int.TryParse(name.Substring(1), out result2))
        {
            return null;
        }

        return s_names.TryGetValue(name, out value) ? value : null;
    }

    public static int[]? StandardWidths(string baseFont)
    {
        if (baseFont.StartsWith("Courier", StringComparison.Ordinal))
        {
            return Enumerable.Repeat(600, 95).ToArray();
        }

        if (baseFont.StartsWith("Helvetica", StringComparison.Ordinal) || baseFont.StartsWith("Arial", StringComparison.Ordinal))
        {
            return baseFont.Contains("Bold", StringComparison.Ordinal) ? s_helveticaBold : s_helvetica;
        }

        if (baseFont.StartsWith("Times", StringComparison.Ordinal))
        {
            return s_times;
        }

        return null;
    }
}
