namespace XUI.Editors;

public partial class XRichTextEditor
{
    /// <summary>
    /// RichTextBox without the focus rectangle; reports zoom changes.
    /// </summary>
    private sealed class EditorBox(XRichTextEditor owner) : RichTextBox
    {
        protected override bool ShowFocusCues => false;

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if ((ModifierKeys & Keys.Control) != 0)
            {
                owner.BeginInvoke(owner.UpdateZoom);
            }
        }
    }
}
