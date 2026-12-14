using System.Text.RegularExpressions;

namespace XUI.Editors;

/// <summary>
/// Search settings shared by the find bar, F3 and the dialogs.
/// </summary>
public sealed class TextSearchOptions
{
    public string Find { get; set; } = "";
    public string Replace { get; set; } = "";

    public bool MatchCase
 { get; set; }

    public bool WholeWord
 { get; set; }

    public bool UseRegex
 { get; set; }

    public bool SearchUp
 { get; set; }

    public bool Wrap { get; set; } = true;

    public TextSearchOptions Clone() => (TextSearchOptions)MemberwiseClone();

    /// <summary>
    /// The regex for these options, or null when the pattern is empty or invalid.
    /// </summary>
    public Regex? ToRegex()
    {
        if (Find.Length == 0)
        {
            return null;
        }

        string p = UseRegex ? Find : Regex.Escape(Find);
        if (WholeWord)
        {
            p = @"(?<![\p{L}\p{Nd}_])(?:" + p + @")(?![\p{L}\p{Nd}_])";
        }

        try
        {
            return new Regex(
                p,
                (MatchCase ? RegexOptions.None : RegexOptions.IgnoreCase) | RegexOptions.Multiline | RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(2));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
