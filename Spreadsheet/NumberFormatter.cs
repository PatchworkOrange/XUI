using System.Globalization;
using System.Text;

namespace XUI.Spreadsheet;

public static class NumberFormatter
{
    public static string Format(object? value, string format)
    {
        if (value != null)
        {
            if (!(value is string result))
            {
                if (!(value is bool))
                {
                    if (!(value is CellError cellError))
                    {
                        if (value is double d)
                        {
                            return FormatNumber(d, format);
                        }

                        return value.ToString() ?? "";
                    }

                    return cellError.Code;
                }

                return ((bool)value) ? "TRUE" : "FALSE";
            }

            return result;
        }

        return "";
    }

    public static string FormatNumber(double d, string format)
    {
        CultureInfo currentCulture = CultureInfo.CurrentCulture;
        if (string.IsNullOrEmpty(format) || format.Equals("General", StringComparison.OrdinalIgnoreCase))
        {
            return General(d);
        }

        if (format == "@")
        {
            return General(d);
        }

        if (Worksheet.IsDateFormat(format))
        {
            if (d < -657435.0 || d > 2958465.0)
            {
                return new string('#', 6);
            }

            return DateTime.FromOADate(d).ToString(ToNetDate(format), currentCulture);
        }

        StringBuilder stringBuilder = new StringBuilder();
        for (int i = 0; i < format.Length; i++)
        {
            char c = format[i];
            if (c == '[')
            {
                int num = format.IndexOf(']', i);
                if (num > i)
                {
                    i = num;
                    continue;
                }
            }

            if (c == '_' || c == '*')
            {
                i++;
            }
            else
            {
                stringBuilder.Append(c);
            }
        }

        try
        {
            return d.ToString(stringBuilder.ToString(), currentCulture);
        }
        catch (FormatException)
        {
            return General(d);
        }
    }

    public static string General(double d)
    {
        CultureInfo currentCulture = CultureInfo.CurrentCulture;
        if (d == 0.0)
        {
            return "0";
        }

        double num = Math.Abs(d);
        if (num >= 100000000000.0 || num < 1E-09)
        {
            return d.ToString("0.#####E+00", currentCulture);
        }

        int num2 = ((!(num >= 1.0)) ? 1 : ((int)Math.Floor(Math.Log10(num)) + 1));
        return Math.Round(d, Math.Clamp(10 - num2, 0, 15)).ToString("0.###############", currentCulture);
    }

    internal static string ToNetDate(string f)
    {
        StringBuilder stringBuilder = new StringBuilder();
        bool flag = f.Contains("AM/PM", StringComparison.OrdinalIgnoreCase) || f.Contains("A/P", StringComparison.OrdinalIgnoreCase);
        bool flag2 = false;
        for (int i = 0; i < f.Length; i++)
        {
            char c = f[i];
            switch (c)
            {
                case '"':
                    {
                        int num = f.IndexOf('"', i + 1);
                        if (num < 0)
                        {
                            num = f.Length - 1;
                        }

                        stringBuilder.Append('\'').Append(f, i + 1, num - i - 1).Append('\'');
                        i = num;
                        continue;
                    }

                case '\\':
                    if (i + 1 < f.Length)
                    {
                        stringBuilder.Append('\\').Append(f[++i]);
                        continue;
                    }

                    break;
            }

            if (f.Length - i >= 5 && f.Substring(i, 5).Equals("AM/PM", StringComparison.OrdinalIgnoreCase))
            {
                stringBuilder.Append("tt");
                i += 4;
            }
            else
            {
                if (c == '[' || c == ']')
                {
                    continue;
                }

                int j;
                for (j = 1; i + j < f.Length && char.ToLowerInvariant(f[i + j]) == char.ToLowerInvariant(c); j++)
                {
                }

                char c2 = char.ToLowerInvariant(c);
                string text = f.Substring(i, j);
                switch (c2)
                {
                    case 'y':
                        stringBuilder.Append((j <= 2) ? "yy" : "yyyy");
                        break;
                    case 'd':
                        stringBuilder.Append(new string('d', Math.Min(j, 4)));
                        break;
                    case 'h':
                        stringBuilder.Append(flag ? new string('h', Math.Min(j, 2)) : new string('H', Math.Min(j, 2)));
                        flag2 = true;
                        break;
                    case 's':
                        stringBuilder.Append(new string('s', Math.Min(j, 2)));
                        break;
                    case 'm':
                        {
                            int k;
                            for (k = i + j; k < f.Length && !char.IsLetter(f[k]); k++)
                            {
                            }

                            bool flag3 = k < f.Length && char.ToLowerInvariant(f[k]) == 's';
                            if ((flag2 | flag3) && j <= 2)
                            {
                                stringBuilder.Append(new string('m', j));
                            }
                            else
                            {
                                stringBuilder.Append(new string('M', Math.Min(j, 4)));
                            }

                            flag2 = false;
                            break;
                        }

                    default:
                        stringBuilder.Append(text.Replace("'", "\\'"));
                        break;
                }

                i += j - 1;
            }
        }

        return stringBuilder.ToString();
    }
}
