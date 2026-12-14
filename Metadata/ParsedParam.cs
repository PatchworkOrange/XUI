namespace XUI.Metadata;

/// <summary>
/// One method parameter from parsed metadata.
/// </summary>
public sealed class ParsedParam
{
    public string Name { get; init; } = "";
    public string Type { get; init; } = "";
    public bool IsIn { get; init; } = true;

    public bool IsOut
 { get; init; }

    public bool IsRef
 { get; init; }

    public bool IsOptional
 { get; init; }
}
