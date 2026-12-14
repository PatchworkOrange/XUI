namespace XUI.Search;

/// <summary>
/// One country/region selection driving per-engine regional parameters
/// (Google TLD + hl/gl, Bing cc/setlang, DuckDuckGo kl, Google News ceid).
/// </summary>
public sealed record SearchRegion(
    string Id,
    string Name,
    string Tld,
    string Language,
    string CountryCode,
    string SetLang,
    string DdgKl)
{
    /// <summary>
    /// Primary language subtag, e.g. "de" from "de-DE" or "pt-BR".
    /// </summary>
    public string LanguagePrimary => Language.Split('-')[0];

    /// <summary>
    /// Google News country edition, e.g. "DE:de".
    /// </summary>
    public string Ceid => $"{CountryCode.ToUpperInvariant()}:{LanguagePrimary}";

    public override string ToString() => Name;
}
