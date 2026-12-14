namespace XUI.Editors;

/// <summary>
/// What a spelling error asks for.
/// </summary>
public enum SpellingAction
{
    None,
    /// <summary>
    /// Misspelled: offer suggestions.
    /// </summary>
    Suggest,
    /// <summary>
    /// Known mistake with one replacement (autocorrect, e.g. "teh" → "the").
    /// </summary>
    Replace,
    /// <summary>
    /// Should be removed (a repeated word: "the the").
    /// </summary>
    Delete,
}
