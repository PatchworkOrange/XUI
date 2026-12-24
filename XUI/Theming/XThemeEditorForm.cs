using System.ComponentModel;
using XUI.Forms;

namespace XUI.Theming;

/// <summary>
/// A dialog around <see cref="XThemeEditor"/>: returns the edited theme on OK.
/// </summary>
public partial class XThemeEditorForm : XForm
{
    public XThemeEditorForm()
    {
        InitializeComponent();
    }

    public XThemeEditor Editor => _editor;

    private void XThemeEditorForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _editor.StopTrying();
    }

    /// <summary>
    /// Shows the editor on a copy of <paramref name="start"/> (default: the current theme). Returns the result, or null.
    /// </summary>
    public static XTheme? Edit(IWin32Window? owner = null, XTheme? start = null)
    {
        using var f = new XThemeEditorForm();
        var s = start ?? ThemeManager.Current;
        f.Editor.LoadTheme(s, s.Name);
        return f.ShowDialog(owner) == DialogResult.OK ? f.Editor.GetTheme() : null;
    }
}
