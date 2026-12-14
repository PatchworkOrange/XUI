using System.Text.RegularExpressions;

namespace XUI.Layout;

internal static partial class LayoutText
{
    [GeneratedRegex("(TextBox|ComboBox|Combo|ListBox|CheckBox|Box|Edit|Editor|Picker|Button|Txt|Cbo|Lbl|Label|Control|Ctrl)\\d*$", RegexOptions.IgnoreCase)]
    private static partial Regex Suffix();

    [GeneratedRegex("^(txt|cbo|cmb|lbl|chk|dtp|num|X)", RegexOptions.IgnoreCase)]
    private static partial Regex Prefix();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex Words();

    /// <summary>
    /// "firstNameTextBox" → "First name" (a label for a control nobody named).
    /// </summary>
    public static string Humanize(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "";
        }

        var s = Suffix().Replace(Prefix().Replace(name, ""), "");
        if (s.Length == 0)
        {
            s = name;
        }

        var words = Words().Split(s).Where(w => w.Length > 0).ToArray();
        if (words.Length == 0)
        {
            return name;
        }

        var text = string.Join(
            " ",
            words.Select((w, i) => i == 0
                ? char.ToUpper(w[0]) + w[1..].ToLowerInvariant()
                : w.All(char.IsUpper) ? w : w.ToLowerInvariant()));
        return text.Trim();
    }
}
