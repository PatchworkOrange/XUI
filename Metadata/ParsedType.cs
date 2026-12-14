namespace XUI.Metadata;

/// <summary>
/// A type parsed from ECMA-335 metadata (.winmd / .dll / .exe), format-neutral.
/// </summary>
public sealed class ParsedType
{
    /// <summary>
    /// Short type name (no namespace, no generic arity).
    /// </summary>
    public string Name { get; init; } = "";

    public string FullName { get; init; } = "";
    public string Namespace { get; init; } = "";

    /// <summary>
    /// Class, Interface, Struct, Enum, Delegate.
    /// </summary>
    public string Kind { get; init; } = "Class";

    public string BaseType { get; init; } = "";
    public List<string> Interfaces { get; init; } = [];

    public bool IsSealed
 { get; init; }

    public bool IsAbstract
 { get; init; }

    public bool IsStatic
 { get; init; }

    public string? EnumUnderlying
 { get; init; }

    public List<ParsedMember> Members { get; init; } = [];
}
