namespace XUI.Metadata;

/// <summary>
/// One member (method, property, event, field) of a parsed type.
/// </summary>
public sealed class ParsedMember
{
    /// <summary>
    /// Method, Property get, Property set, Event, Field.
    /// </summary>
    public string Kind { get; init; } = "";

    public string Name { get; init; } = "";

    /// <summary>
    /// Raw reconstructed signature (format-neutral).
    /// </summary>
    public string RawSignature { get; init; } = "";

    /// <summary>
    /// Return type (methods) or value type (properties/fields/events).
    /// </summary>
    public string TypeName { get; init; } = "";

    public List<ParsedParam> Parameters { get; init; } = [];

    public bool IsStatic
 { get; init; }

    public bool HasSetter
 { get; init; }

    /// <summary>
    /// Constant literal text for fields/enum members (null when not constant).
    /// </summary>
    public string? ConstValue
 { get; init; }
}
