namespace XUI.Controls;

/// <summary>
/// One entry in the IntelliSense list.
/// </summary>
public sealed record CompletionItem(
    string Text,
    CompletionItemKind Kind = CompletionItemKind.Text,
    string? Detail = null);
