namespace XUI.Editors;

public sealed class SpellingWordEventArgs(string word) : EventArgs
{
    public string Word { get; } = word;
}
