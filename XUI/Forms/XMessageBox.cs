namespace XUI.Forms;

/// <summary>
/// Themed replacement for <see cref="MessageBox"/>, using an XForm with no maximize/minimize.
/// </summary>
public static class XMessageBox
{
    public static DialogResult Show(string text) => Show(null, text, "", MessageBoxButtons.OK, MessageBoxIcon.None);
    public static DialogResult Show(string text, string caption) => Show(null, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None);
    public static DialogResult Show(
        string text,
        string caption,
        MessageBoxButtons buttons) => Show(null, text, caption, buttons, MessageBoxIcon.None);
    public static DialogResult Show(
        string text,
        string caption,
        MessageBoxButtons buttons,
        MessageBoxIcon icon) => Show(null, text, caption, buttons, icon);
    public static DialogResult Show(IWin32Window? owner, string text) => Show(owner, text, "", MessageBoxButtons.OK, MessageBoxIcon.None);
    public static DialogResult Show(IWin32Window? owner, string text, string caption) => Show(
        owner,
        text,
        caption,
        MessageBoxButtons.OK,
        MessageBoxIcon.None);
    public static DialogResult Show(
        IWin32Window? owner,
        string text,
        string caption,
        MessageBoxButtons buttons) => Show(owner, text, caption, buttons, MessageBoxIcon.None);

    public static DialogResult Show(IWin32Window? owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
    {
        using var f = new XMessageBoxForm(text, caption, buttons, icon);
        return owner != null ? f.ShowDialog(owner) : f.ShowDialog();
    }
}
