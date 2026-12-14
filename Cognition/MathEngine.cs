using System.Globalization;
using System.Text.RegularExpressions;

namespace XUI.Cognition;

/// <summary>
/// Deterministic mathematics cell: a full expression evaluator (operators,
/// powers, functions, constants) plus everyday patterns like "15% of 200".
/// No LLM guessing — the answer is computed.
/// </summary>
public static partial class MathEngine
{
    public static bool TryEvaluate(string text, out double value, out string display)
    {
        value = 0;
        display = "";
        string cleaned = Clean(text);
        if (cleaned.Length == 0)
        {
            return false;
        }

        // "15% of 200" / "what is 15 percent of 200"
        var pct = PercentPattern().Match(cleaned);
        if (pct.Success
            && double.TryParse(pct.Groups[1].Value, CultureInfo.InvariantCulture, out double p)
            && double.TryParse(pct.Groups[2].Value, CultureInfo.InvariantCulture, out double of))
        {
            value = p / 100.0 * of;
            display = $"{p}% of {of} = {Fmt(value)}";
            return true;
        }

        if (!LooksMathematical(cleaned))
        {
            return false;
        }

        try
        {
            var parser = new Parser(cleaned);
            value = parser.ParseAll();
            display = $"{cleaned} = {Fmt(value)}";
            return true;
        }
        catch (Exception ex) when (ex is FormatException or DivideByZeroException or OverflowException or ArgumentException)
        {
            return false;
        }
    }

    public static string Fmt(double value)
    {
        if (Math.Abs(value - Math.Round(value)) < 1e-9 && Math.Abs(value) < 1e15)
        {
            return ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture);
        }

        return value.ToString("0.######", CultureInfo.InvariantCulture);
    }

    private static string Clean(string text)
    {
        string t = text.Trim().TrimEnd('?', '.', '!');
        t = Regex
            .Replace(
                t,
                @"^(please\s+)?(what is|what's|calculate|compute|evaluate|solve|how much is|maths?\s*:\s*|math\s*:\s*)",
                "",
                RegexOptions.IgnoreCase)
            .Trim();
        // Strip thousands separators (1,000 -> 1000) but keep argument commas (gcd(12,18)).
        t = Regex.Replace(t, @"(?<=\d),(?=\d{3}(?:\D|$))", "");
        t = t.Replace('×', '*').Replace('÷', '/').Replace('−', '-').Replace("π", "pi");
        t = Regex.Replace(t, @"\s+", " ");
        return t.Trim();
    }

    private static bool LooksMathematical(string t)
    {
        if (t.Length == 0 || t.Length > 200)
        {
            return false;
        }

        if (!t.Any(char.IsDigit))
        {
            return false;
        }

        if (!Regex.IsMatch(t, @"^[0-9a-z\s+\-*/%^().,]+$", RegexOptions.IgnoreCase))
        {
            return false;
        }

        // Must contain an operator/function/constant beyond a bare number.
        return Regex.IsMatch(
            t,
            @"[+\-*/%^]|sqrt|pow|sin|cos|tan|log|ln|exp|abs|min|max|gcd|lcm|floor|ceil|round|pi|\btau\b|\be\b",
            RegexOptions.IgnoreCase);
    }

    [GeneratedRegex(@"(\d+(?:\.\d+)?)\s*(?:%|percent)\s+of\s+(-?\d+(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex PercentPattern();
}
