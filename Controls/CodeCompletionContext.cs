using XUI.Syntax;

namespace XUI.Controls;

/// <summary>
/// Context handed to a completion provider: what the user has typed and where.
/// </summary>
public sealed class CodeCompletionContext
{
    public required string Prefix
 { get; init; }

    public TextPos Caret
 { get; init; }

    public required string LineText
 { get; init; }

    public required LanguageDefinition Language
 { get; init; }

    public required CodeDocument Document
 { get; init; }
}
