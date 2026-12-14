namespace XUI.Resources;

/// <summary>
/// One PE/.res resource. Type and Name are either integer IDs or strings
/// (exactly one of each pair is set).
/// </summary>
public sealed class ResourceEntry
{
    public int? TypeId
 { get; init; }

    public string? TypeName
 { get; init; }

    public int? NameId
 { get; init; }

    public string? NameString
 { get; init; }

    public int LanguageId { get; init; } = 1033;

    public int CodePage
 { get; init; }

    public required byte[] Data
 { get; init; }

    public string? SourcePath
 { get; init; }

    public string DisplayType =>
        TypeId is { } id ? ResourceTypeIds.NameFor(id) : $"\"{TypeName}\"";

    public string DisplayName =>
        NameId is { } id ? id.ToString() : $"\"{NameString}\"";
}
