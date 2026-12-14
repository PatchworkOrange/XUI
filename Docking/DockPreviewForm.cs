using XUI.Theming;
using static XUI.Native.NativeMethods;

namespace XUI.Docking;

/// <summary>
/// Translucent rectangle showing where the pane will dock.
/// </summary>
internal sealed class DockPreviewForm : Form
{
    public DockPreviewForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = ThemeManager.Current.Accent;
        Opacity = 0.32;
        TopMost = true;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOPMOST;
            return cp;
        }
    }

    public void ShowNoActivate()
    {
        BackColor = ThemeManager.Current.Accent;
        if (!Visible)
        {
            Show();
        }
    }
}
