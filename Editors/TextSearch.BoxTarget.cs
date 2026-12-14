namespace XUI.Editors;

public static partial class TextSearch
{
    /// <summary>
    /// Adapter for text boxes (RichTextBox positions come from its raw text, so they work inside tables).
    /// </summary>
    private sealed class BoxTarget(TextBoxBase box, Control owner) : ITextSearchTarget
    {
        public string SearchText => box is RichTextBox rtb ? XRichTextEditor.RawTextOf(rtb) : box.Text;
        public int SelectionStart => box.SelectionStart;
        public int SelectionLength => box.SelectionLength;
        public bool ReadOnly => box.ReadOnly;

        public void Select(int start, int length)
        {
            box.Select(start, length);
            box.ScrollToCaret();
        }

        public void ReplaceSelection(string text) => box.SelectedText = text;

        public Control Control => owner;
    }
}
