namespace XUI.Search;

/// <summary>
/// Built-in country/region presets for metasearch engines.
/// </summary>
public static class SearchRegions
{
    public static readonly SearchRegion Global = new(
        "global", "Global (.com)", "com", "en", "US", "en-US", "us-en");

    public static IReadOnlyList<SearchRegion> All
 { get; } =
    [
        Global,
        new("us", "United States", "com", "en", "US", "en-US", "us-en"),
        new("gb", "United Kingdom", "co.uk", "en", "GB", "en-GB", "uk-en"),
        new("ca", "Canada", "ca", "en", "CA", "en-CA", "ca-en"),
        new("au", "Australia", "com.au", "en", "AU", "en-AU", "au-en"),
        new("nz", "New Zealand", "co.nz", "en", "NZ", "en-NZ", "nz-en"),
        new("ie", "Ireland", "ie", "en", "IE", "en-IE", "ie-en"),
        new("de", "Deutschland (Germany)", "de", "de", "DE", "de-DE", "de-de"),
        new("at", "Österreich (Austria)", "at", "de", "AT", "de-AT", "at-de"),
        new("ch", "Schweiz (Switzerland)", "ch", "de", "CH", "de-CH", "ch-de"),
        new("fr", "France", "fr", "fr", "FR", "fr-FR", "fr-fr"),
        new("be", "België (Belgium)", "be", "nl", "BE", "nl-BE", "be-nl"),
        new("nl", "Nederland (Netherlands)", "nl", "nl", "NL", "nl-NL", "nl-nl"),
        new("es", "España (Spain)", "es", "es", "ES", "es-ES", "es-es"),
        new("mx", "México (Mexico)", "com.mx", "es", "MX", "es-MX", "mx-es"),
        new("ar", "Argentina", "com.ar", "es", "AR", "es-AR", "ar-es"),
        new("cl", "Chile", "cl", "es", "CL", "es-CL", "cl-es"),
        new("co", "Colombia", "com.co", "es", "CO", "es-CO", "co-es"),
        new("it", "Italia (Italy)", "it", "it", "IT", "it-IT", "it-it"),
        new("pt", "Portugal", "pt", "pt", "PT", "pt-PT", "pt-pt"),
        new("br", "Brasil (Brazil)", "com.br", "pt-BR", "BR", "pt-BR", "br-pt"),
        new("pl", "Polska (Poland)", "pl", "pl", "PL", "pl-PL", "pl-pl"),
        new("cz", "Česko (Czechia)", "cz", "cs", "CZ", "cs-CZ", "cz-cs"),
        new("sk", "Slovensko (Slovakia)", "sk", "sk", "SK", "sk-SK", "sk-sk"),
        new("hu", "Magyarország (Hungary)", "hu", "hu", "HU", "hu-HU", "hu-hu"),
        new("ro", "România (Romania)", "ro", "ro", "RO", "ro-RO", "ro-ro"),
        new("gr", "Ελλάδα (Greece)", "gr", "el", "GR", "el-GR", "gr-el"),
        new("tr", "Türkiye (Türkiye)", "com.tr", "tr", "TR", "tr-TR", "tr-tr"),
        new("ru", "Россия (Russia)", "ru", "ru", "RU", "ru-RU", "ru-ru"),
        new("ua", "Україна (Ukraine)", "com.ua", "uk", "UA", "uk-UA", "ua-uk"),
        new("se", "Sverige (Sweden)", "se", "sv", "SE", "sv-SE", "se-sv"),
        new("no", "Norge (Norway)", "no", "nb", "NO", "nb-NO", "no-nb"),
        new("dk", "Danmark (Denmark)", "dk", "da", "DK", "da-DK", "dk-da"),
        new("fi", "Suomi (Finland)", "fi", "fi", "FI", "fi-FI", "fi-fi"),
        new("in", "India", "co.in", "en", "IN", "en-IN", "in-en"),
        new("id", "Indonesia", "co.id", "id", "ID", "id-ID", "id-id"),
        new("ph", "Philippines", "com.ph", "en", "PH", "en-PH", "ph-en"),
        new("vn", "Việt Nam (Vietnam)", "com.vn", "vi", "VN", "vi-VN", "vn-vi"),
        new("th", "ประเทศไทย (Thailand)", "co.th", "th", "TH", "th-TH", "th-th"),
        new("my", "Malaysia", "com.my", "en", "MY", "en-MY", "my-en"),
        new("sg", "Singapore", "com.sg", "en", "SG", "en-SG", "sg-en"),
        new("jp", "日本 (Japan)", "co.jp", "ja", "JP", "ja-JP", "jp-jp"),
        new("kr", "대한민국 (Korea)", "co.kr", "ko", "KR", "ko-KR", "kr-ko"),
        new("cn", "中国 (China)", "com.cn", "zh-CN", "CN", "zh-CN", "cn-zh"),
        new("tw", "台灣 (Taiwan)", "com.tw", "zh-TW", "TW", "zh-TW", "tw-zh"),
        new("hk", "香港 (Hong Kong)", "com.hk", "zh-TW", "HK", "zh-HK", "hk-zh"),
        new("za", "South Africa", "co.za", "en", "ZA", "en-ZA", "za-en"),
        new("ng", "Nigeria", "com.ng", "en", "NG", "en-NG", "ng-en"),
        new("ke", "Kenya", "co.ke", "en", "KE", "en-KE", "ke-en"),
        new("eg", "مصر (Egypt)", "com.eg", "ar", "EG", "ar-EG", "eg-ar"),
        new("sa", "السعودية (Saudi Arabia)", "com.sa", "ar", "SA", "ar-SA", "sa-ar"),
        new("ae", "الإمارات (UAE)", "ae", "ar", "AE", "ar-AE", "ae-ar"),
        new("il", "ישראל (Israel)", "co.il", "he", "IL", "he-IL", "il-he"),
    ];

    public static SearchRegion ById(string id) =>
        All.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase)) ?? Global;
}
