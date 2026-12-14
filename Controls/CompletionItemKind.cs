namespace XUI.Controls;

/// <summary>
/// What a completion entry represents (drives its badge colour and letter).
/// </summary>
public enum CompletionItemKind
{
    Text,
    Keyword,
    Type,
    Function,
    Variable,
    Literal,
    Snippet,
    Module,
    Property,
    Field
}
