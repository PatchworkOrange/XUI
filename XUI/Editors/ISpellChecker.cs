namespace XUI.Editors;

/// <summary>
/// The spell-check hook. <see cref="WindowsSpellChecker"/> is the built-in implementation; plug in Hunspell, a
/// web service or a domain dictionary by implementing this and assigning it to <see cref="XSpellChecker.Checker"/>.
/// </summary>
public interface ISpellChecker
{
    bool IsAvailable
    { get; }

    IReadOnlyList<SpellingError> Check(string text);
    IReadOnlyList<string> Suggest(string word);

    /// <summary>
    /// Ignore the word for the rest of the session.
    /// </summary>
    void Ignore(string word);

    /// <summary>
    /// Add the word to the user's permanent dictionary.
    /// </summary>
    void Add(string word);
}
