using XUI.Navigation;

namespace XUI.Icons;

/// <summary>
/// One named entry of the icon catalog.
/// </summary>
public sealed class IconInfo(string name, int code, string category, string keywords, IconSet set)
{
    public string Name { get; } = name;
    public int Code { get; } = code;
    public string Category { get; } = category;
    public string Keywords { get; } = keywords;
    public IconSet Set { get; } = set;

    /// <summary>
    /// The glyph as a string (what a Glyph property stores).
    /// </summary>
    public string Text => char.ConvertFromUtf32(Code);

    /// <summary>
    /// "E8C6" style hex code.
    /// </summary>
    public string Hex => Code.ToString(Code > 0xFFFF ? "X5" : "X4");

    public string FontName => Set == IconSet.Fluent ? GlyphPainter.FontName : XIcons.SymbolFontName;

    /// <summary>
    /// True when the query matches the name, category, keywords or hex code.
    /// </summary>
    public bool Matches(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        foreach (var word in query.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var w = word.TrimStart('U', 'u', '+');
            bool hit = Name.Contains(word, StringComparison.OrdinalIgnoreCase)
                    || Keywords.Contains(word, StringComparison.OrdinalIgnoreCase)
                    || Category.Equals(word, StringComparison.OrdinalIgnoreCase)
                    || (w.Length >= 2 && Hex.StartsWith(w, StringComparison.OrdinalIgnoreCase));
            if (!hit)
            {
                return false;
            }
        }

        return true;
    }

    public override string ToString() => $"{Name} (U+{Hex})";
}
