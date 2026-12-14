namespace XUI.Editors;

/// <summary>
/// A spelling error inside a checked text.
/// </summary>
public readonly record struct SpellingError(int Start, int Length, SpellingAction Action, string Replacement = "");
