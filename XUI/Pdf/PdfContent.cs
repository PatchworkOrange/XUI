using System.Globalization;
using System.Text;

namespace XUI.Pdf;

internal static class PdfContent
{
    private static readonly Dictionary<char, int> s_win = new Dictionary<char, int>
    {
        ['€'] = 128,
        ['‚'] = 130,
        ['ƒ'] = 131,
        ['„'] = 132,
        ['…'] = 133,
        ['†'] = 134,
        ['‡'] = 135,
        ['ˆ'] = 136,
        ['‰'] = 137,
        ['Š'] = 138,
        ['‹'] = 139,
        ['Œ'] = 140,
        ['Ž'] = 142,
        ['‘'] = 145,
        ['’'] = 146,
        ['“'] = 147,
        ['”'] = 148,
        ['•'] = 149,
        ['–'] = 150,
        ['—'] = 151,
        ['\u02dc'] = 152,
        ['™'] = 153,
        ['š'] = 154,
        ['›'] = 155,
        ['œ'] = 156,
        ['ž'] = 158,
        ['Ÿ'] = 159
    };

    private static int[]? s_helv;

    private static int[]? s_helvBold;

    public static string N(double v)
    {
        return Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);
    }

    public static string Literal(string s)
    {
        StringBuilder stringBuilder = new StringBuilder("(");
        foreach (char ch in s)
        {
            int num = WinAnsi(ch);
            if (num == 40 || num == 41 || num == 92)
            {
                stringBuilder.Append('\\').Append((char)num);
            }
            else if (num < 32 || num > 126)
            {
                stringBuilder.Append('\\').Append(Convert.ToString(num, 8).PadLeft(3, '0'));
            }
            else
            {
                stringBuilder.Append((char)num);
            }
        }

        return stringBuilder.Append(')').ToString();
    }

    public static int WinAnsi(char ch)
    {
        int result;
        if ((ch >= ' ' && ch <= '~') || (ch >= '\u00a0' && ch <= 'ÿ'))
        {
            result = ch;
        }
        else
        {
            result = (s_win.TryGetValue(ch, out var value) ? value : 63);
        }

        return result;
    }

    public static double Width(string s, double size, bool bold = false)
    {
        object obj;
        if (!bold)
        {
            obj = s_helv;
            if (obj == null)
            {
                obj = PdfEncodings.StandardWidths("Helvetica") ?? new int[256];
                s_helv = (int[]?)obj;
            }
        }
        else
        {
            obj = s_helvBold;
            if (obj == null)
            {
                obj = PdfEncodings.StandardWidths("Helvetica-Bold") ?? new int[256];
                s_helvBold = (int[]?)obj;
            }
        }

        int[] array = (int[])obj;
        double num = 0.0;
        foreach (char ch in s)
        {
            int num2 = WinAnsi(ch) - 32;
            num += (double)((num2 >= 0 && num2 < array.Length) ? array[num2] : 556);
        }

        return num * size / 1000.0;
    }

    public static string Fit(string s, double size, double width, bool bold = false)
    {
        if (Width(s, size, bold) <= width)
        {
            return s;
        }

        double num = Width("…", size, bold);
        int num2 = s.Length;
        while (num2 > 0 && Width(s.Substring(0, num2), size, bold) + num > width)
        {
            num2--;
        }

        return (num2 <= 0) ? "" : (s.Substring(0, num2).TrimEnd() + "…");
    }

    public static List<string> Wrap(string text, double size, double width)
    {
        List<string> list = new List<string>();
        string[] array = text.Replace("\r\n", "\n").Split('\n');
        foreach (string text2 in array)
        {
            string text3 = "";
            string[] array2 = text2.Split(' ');
            foreach (string text4 in array2)
            {
                string text5 = ((text3.Length == 0) ? text4 : (text3 + " " + text4));
                if (Width(text5, size) <= width || text3.Length == 0)
                {
                    text3 = text5;
                    while (Width(text3, size) > width && text3.Length > 1)
                    {
                        int num = text3.Length - 1;
                        while (num > 1 && Width(text3.Substring(0, num), size) > width)
                        {
                            num--;
                        }

                        list.Add(text3.Substring(0, num));
                        text3 = text3.Substring(num);
                    }
                }
                else
                {
                    list.Add(text3);
                    text3 = text4;
                }
            }

            list.Add(text3);
        }

        return list;
    }
}
