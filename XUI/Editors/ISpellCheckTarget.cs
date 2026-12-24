using System.ComponentModel;

namespace XUI.Editors;

/// <summary>
/// Controls that host a text box the spell checker should watch (XTextBox, XRichTextEditor).
/// </summary>
public interface ISpellCheckTarget
{
    [Browsable(false)]
    TextBoxBase SpellCheckBox
    { get; }
}
