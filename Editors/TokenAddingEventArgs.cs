using System.ComponentModel;

namespace XUI.Editors;

public class TokenAddingEventArgs(string text) : CancelEventArgs
{
    /// <summary>
    /// The token text; change it to normalize (e.g. lower-case).
    /// </summary>
    public string Text { get; set; } = text;
}
