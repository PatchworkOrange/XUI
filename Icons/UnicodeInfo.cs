using System.Globalization;
using System.Text;

namespace XUI.Icons;

public static class UnicodeInfo
{
    private static readonly UnicodeBlock[] s_blocks = Parse("0000 007F Basic Latin|0080 00FF Latin-1 Supplement|0100 017F Latin Extended-A|0180 024F Latin Extended-B|0250 02AF IPA Extensions\n02B0 02FF Spacing Modifier Letters|0300 036F Combining Diacritical Marks|0370 03FF Greek and Coptic|0400 04FF Cyrillic\n0500 052F Cyrillic Supplement|0530 058F Armenian|0590 05FF Hebrew|0600 06FF Arabic|0700 074F Syriac|0750 077F Arabic Supplement\n0780 07BF Thaana|07C0 07FF NKo|0800 083F Samaritan|0900 097F Devanagari|0980 09FF Bengali|0A00 0A7F Gurmukhi|0A80 0AFF Gujarati\n0B00 0B7F Oriya|0B80 0BFF Tamil|0C00 0C7F Telugu|0C80 0CFF Kannada|0D00 0D7F Malayalam|0D80 0DFF Sinhala|0E00 0E7F Thai|0E80 0EFF Lao\n0F00 0FFF Tibetan|1000 109F Myanmar|10A0 10FF Georgian|1100 11FF Hangul Jamo|1200 137F Ethiopic|13A0 13FF Cherokee\n1400 167F Canadian Aboriginal Syllabics|1680 169F Ogham|16A0 16FF Runic|1700 171F Tagalog|1780 17FF Khmer|1800 18AF Mongolian\n1D00 1D7F Phonetic Extensions|1D80 1DBF Phonetic Extensions Supplement|1DC0 1DFF Combining Diacritical Marks Supplement\n1E00 1EFF Latin Extended Additional|1F00 1FFF Greek Extended|2000 206F General Punctuation|2070 209F Superscripts and Subscripts\n20A0 20CF Currency Symbols|20D0 20FF Combining Marks for Symbols|2100 214F Letterlike Symbols|2150 218F Number Forms|2190 21FF Arrows\n2200 22FF Mathematical Operators|2300 23FF Miscellaneous Technical|2400 243F Control Pictures|2440 245F Optical Character Recognition\n2460 24FF Enclosed Alphanumerics|2500 257F Box Drawing|2580 259F Block Elements|25A0 25FF Geometric Shapes|2600 26FF Miscellaneous Symbols\n2700 27BF Dingbats|27C0 27EF Miscellaneous Mathematical Symbols-A|27F0 27FF Supplemental Arrows-A|2800 28FF Braille Patterns\n2900 297F Supplemental Arrows-B|2980 29FF Miscellaneous Mathematical Symbols-B|2A00 2AFF Supplemental Mathematical Operators\n2B00 2BFF Miscellaneous Symbols and Arrows|2C00 2C5F Glagolitic|2C60 2C7F Latin Extended-C|2C80 2CFF Coptic|2D00 2D2F Georgian Supplement\n2D30 2D7F Tifinagh|2DE0 2DFF Cyrillic Extended-A|2E00 2E7F Supplemental Punctuation|2E80 2EFF CJK Radicals Supplement|2F00 2FDF Kangxi Radicals\n3000 303F CJK Symbols and Punctuation|3040 309F Hiragana|30A0 30FF Katakana|3100 312F Bopomofo|3130 318F Hangul Compatibility Jamo\n3190 319F Kanbun|31A0 31BF Bopomofo Extended|31C0 31EF CJK Strokes|31F0 31FF Katakana Phonetic Extensions|3200 32FF Enclosed CJK Letters and Months\n3300 33FF CJK Compatibility|3400 4DBF CJK Unified Ideographs Extension A|4DC0 4DFF Yijing Hexagram Symbols|4E00 9FFF CJK Unified Ideographs\nA000 A48F Yi Syllables|A490 A4CF Yi Radicals|A4D0 A4FF Lisu|A500 A63F Vai|A640 A69F Cyrillic Extended-B|A700 A71F Modifier Tone Letters\nA720 A7FF Latin Extended-D|A800 A82F Syloti Nagri|A830 A83F Common Indic Number Forms|A840 A87F Phags-pa|A880 A8DF Saurashtra\nA8E0 A8FF Devanagari Extended|A900 A92F Kayah Li|A930 A95F Rejang|A960 A97F Hangul Jamo Extended-A|A980 A9DF Javanese|AA00 AA5F Cham\nAA60 AA7F Myanmar Extended-A|AB00 AB2F Ethiopic Extended-A|AB30 AB6F Latin Extended-E|AC00 D7AF Hangul Syllables|D7B0 D7FF Hangul Jamo Extended-B\nE000 F8FF Private Use Area|F900 FAFF CJK Compatibility Ideographs|FB00 FB4F Alphabetic Presentation Forms|FB50 FDFF Arabic Presentation Forms-A\nFE00 FE0F Variation Selectors|FE10 FE1F Vertical Forms|FE20 FE2F Combining Half Marks|FE30 FE4F CJK Compatibility Forms|FE50 FE6F Small Form Variants\nFE70 FEFF Arabic Presentation Forms-B|FF00 FFEF Halfwidth and Fullwidth Forms|FFF0 FFFF Specials");

    private static readonly Dictionary<int, string> s_entities = new Dictionary<int, string>
    {
        [38] = "amp",
        [60] = "lt",
        [62] = "gt",
        [34] = "quot",
        [160] = "nbsp",
        [169] = "copy",
        [174] = "reg",
        [8482] = "trade",
        [8364] = "euro",
        [163] = "pound",
        [165] = "yen",
        [162] = "cent",
        [176] = "deg",
        [177] = "plusmn",
        [215] = "times",
        [247] = "divide",
        [182] = "para",
        [167] = "sect",
        [183] = "middot",
        [8226] = "bull",
        [8230] = "hellip",
        [8211] = "ndash",
        [8212] = "mdash",
        [8216] = "lsquo",
        [8217] = "rsquo",
        [8220] = "ldquo",
        [8221] = "rdquo",
        [8592] = "larr",
        [8593] = "uarr",
        [8594] = "rarr",
        [8595] = "darr",
        [8596] = "harr",
        [8658] = "rArr",
        [8660] = "hArr",
        [9829] = "hearts",
        [9824] = "spades",
        [9827] = "clubs",
        [9830] = "diams",
        [8734] = "infin",
        [8800] = "ne",
        [8804] = "le",
        [8805] = "ge",
        [8721] = "sum",
        [8730] = "radic",
        [189] = "frac12",
        [188] = "frac14",
        [190] = "frac34",
        [960] = "pi",
        [937] = "Omega",
        [945] = "alpha",
        [946] = "beta",
        [8776] = "asymp",
        [8801] = "equiv",
        [8706] = "part",
        [8747] = "int",
        [8709] = "empty",
        [8712] = "isin",
        [8745] = "cap",
        [8746] = "cup"
    };

    public static IReadOnlyList<UnicodeBlock> Blocks => s_blocks;

    private static UnicodeBlock[] Parse(string table)
    {
        return (from e in table.Split(new char[2] { '|', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                select new UnicodeBlock(
                    int.Parse(e.Substring(0, 4), NumberStyles.HexNumber),
                    int.Parse(e.Substring(5, 4), NumberStyles.HexNumber),
                    e.Substring(10))).ToArray();
    }

    public static UnicodeBlock? BlockOf(int code)
    {
        int num = 0;
        int num2 = s_blocks.Length - 1;
        while (num <= num2)
        {
            int num3 = (num + num2) / 2;
            UnicodeBlock value = s_blocks[num3];
            if (code < value.First)
            {
                num2 = num3 - 1;
                continue;
            }

            if (code > value.Last)
            {
                num = num3 + 1;
                continue;
            }

            return value;
        }

        return null;
    }

    public static string CategoryName(int code)
    {
        string text = ((code <= 65535)
            ? CharUnicodeInfo.GetUnicodeCategory((char)code)
            : CharUnicodeInfo.GetUnicodeCategory(code)).ToString();
        StringBuilder stringBuilder = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            if (i > 0 && char.IsUpper(text[i]))
            {
                stringBuilder.Append(' ').Append(char.ToLowerInvariant(text[i]));
            }
            else
            {
                stringBuilder.Append(text[i]);
            }
        }

        return stringBuilder.ToString();
    }

    public static string? HtmlEntityName(int code)
    {
        return s_entities.GetValueOrDefault(code);
    }

    public static string Utf16(int code)
    {
        return string.Join(" ", char.ConvertFromUtf32(code).Select((char c) =>
        {
            int num = c;
            return num.ToString("X4");
        }));
    }

    public static string Utf8(int code)
    {
        return string.Join(" ", from b in Encoding.UTF8.GetBytes(char.ConvertFromUtf32(code))
                                select b.ToString("X2"));
    }

    public static string Format(int code, CharCopyFormat format)
    {
        string text = code.ToString((code > 65535) ? "X5" : "X4");
        if (1 == 0)
        {
        }

        string result;
        switch (format)
        {
            case CharCopyFormat.CSharpEscape:
                result = ((code > 65535) ? $"\\U{code:X8}" : $"\\u{code:X4}");
                break;
            case CharCopyFormat.Hex:
                result = text;
                break;
            case CharCopyFormat.CodePoint:
                result = "U+" + text;
                break;
            case CharCopyFormat.Html:
                {
                    string text2 = HtmlEntityName(code);
                    result = ((text2 != null) ? ("&" + text2 + ";") : ("&#x" + text + ";"));
                    break;
                }

            case CharCopyFormat.Xml:
                result = "&#x" + text + ";";
                break;
            case CharCopyFormat.Css:
                result = "\\" + text;
                break;
            case CharCopyFormat.XConstant:
                {
                    IconInfo iconInfo = XIcons.FromCode(code);
                    result = ((iconInfo != null)
                        ? (((iconInfo.Set == IconSet.Fluent) ? "XIcons." : "XSymbols.") + iconInfo.Name)
                        : Format(code, CharCopyFormat.CSharpEscape));
                    break;
                }

            default:
                result = char.ConvertFromUtf32(code);
                break;
        }

        if (1 == 0)
        {
        }

        return result;
    }

    public static string Format(string text, CharCopyFormat format)
    {
        if (format == CharCopyFormat.Character)
        {
            return text;
        }

        StringBuilder stringBuilder = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            int num = char.ConvertToUtf32(text, i);
            if (num > 65535)
            {
                i++;
            }

            if (stringBuilder.Length > 0
                && (format == CharCopyFormat.Hex || format == CharCopyFormat.CodePoint || format == CharCopyFormat.XConstant))
            {
                stringBuilder.Append(' ');
            }

            stringBuilder.Append(Format(num, format));
        }

        return stringBuilder.ToString();
    }
}
