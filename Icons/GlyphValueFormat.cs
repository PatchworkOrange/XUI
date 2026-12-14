namespace XUI.Icons;

/// <summary>
/// How the picker writes the chosen icon into a Glyph value.
/// </summary>
public enum GlyphValueFormat
{
    /// <summary>
    /// "E8C6": readable in designer code and resource files (default).
    /// </summary>
    Hex,
    /// <summary>
    /// "Cut": the catalog name (falls back to hex for unnamed glyphs).
    /// </summary>
    Name,
    /// <summary>
    /// The character itself.
    /// </summary>
    Character,
}
