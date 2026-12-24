namespace XUI.Editors;

/// <summary>
/// A text the find / replace and spelling dialogs work on. Positions in <see cref="SearchText"/> match
/// <see cref="Select"/> (for RichEdit that means the raw text, table marks included).
/// </summary>
public interface ITextSearchTarget
{
    string SearchText
    { get; }

    int SelectionStart
    { get; }

    int SelectionLength
    { get; }

    bool ReadOnly
    { get; }

    void Select(int start, int length);

    /// <summary>
    /// Replaces the selection (keeps the formatting at that point in rich text).
    /// </summary>
    void ReplaceSelection(string text);

    /// <summary>
    /// The control to focus and to own dialogs.
    /// </summary>
    Control Control
    { get; }
}
