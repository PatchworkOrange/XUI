using XUI.Syntax;

namespace XUI.Controls;

/// <summary>
/// A selection of the editor: the caret end and the anchor end (equal when nothing is selected).
/// </summary>
public readonly record struct CodeSelection(TextPos Caret, TextPos Anchor)
{
    public TextPos Start => TextPos.Min(Caret, Anchor);
    public TextPos End => TextPos.Max(Caret, Anchor);
    public bool IsEmpty => Caret == Anchor;
}
