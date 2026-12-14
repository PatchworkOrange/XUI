namespace XUI.Resources;

/// <summary>
/// Parsed VS_VERSIONINFO facts (strings by name, versions, language).
/// </summary>
public sealed class VersionInfoData
{
    public string? FileVersion
 { get; init; }

    public string? ProductVersion
 { get; init; }

    public int? LanguageId
 { get; init; }

    public Dictionary<string, string> Strings { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
