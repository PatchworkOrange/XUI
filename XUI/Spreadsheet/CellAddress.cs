using System.Globalization;
using System.Text;

namespace XUI.Spreadsheet;

public readonly record struct CellAddress(int Row, int Col)
{
    public const int MaxRows = 1048576;

    public const int MaxCols = 16384;

    public static string ColumnName(int col)
    {
        StringBuilder stringBuilder = new StringBuilder();
        for (int num = col + 1; num > 0; num = (num - 1) / 26)
        {
            stringBuilder.Insert(0, (char)(65 + (num - 1) % 26));
        }

        return stringBuilder.ToString();
    }

    public static int ColumnIndex(string letters)
    {
        int num = 0;
        string text = letters.ToUpperInvariant();
        foreach (char c in text)
        {
            if (c < 'A' || c > 'Z')
            {
                return -1;
            }

            num = num * 26 + (c - 65 + 1);
        }

        return num - 1;
    }

    public override string ToString()
    {
        return ColumnName(Col) + (Row + 1).ToString(CultureInfo.InvariantCulture);
    }

    public static bool TryParse(string s, out CellAddress a)
    {
        a = default;
        s = s.Trim().Replace("$", "");
        int i;
        for (i = 0; i < s.Length && char.IsLetter(s[i]); i++)
        {
        }

        if (i == 0 || i == s.Length || i > 3)
        {
            return false;
        }

        int num = ColumnIndex(s.Substring(0, i));
        if (!int.TryParse(s.Substring(i), NumberStyles.None, CultureInfo.InvariantCulture, out var result)
            || result < 1
            || result > 1048576
            || num < 0
            || num >= 16384)
        {
            return false;
        }

        a = new CellAddress(result - 1, num);
        return true;
    }

    public static CellAddress Parse(string s)
    {
        if (!TryParse(s, out var a))
        {
            throw new FormatException("\"" + s + "\" isn't a cell address.");
        }

        return a;
    }
}
