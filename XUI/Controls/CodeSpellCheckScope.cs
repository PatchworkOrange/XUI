namespace XUI.Controls;

/// <summary>
/// What parts of code the spell checker looks at.
/// </summary>
[Flags]
public enum CodeSpellCheckScope
{
    None = 0,
    /// <summary>
    /// Line, block and documentation comments.
    /// </summary>
    Comments = 1,
    /// <summary>
    /// String and character literals.
    /// </summary>
    Strings = 2,
    /// <summary>
    /// Plain text outside tokens (prose languages such as Markdown or plain text).
    /// </summary>
    Text = 4,
}
