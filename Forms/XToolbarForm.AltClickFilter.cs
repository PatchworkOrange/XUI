namespace XUI.Forms;

public partial class XToolbarForm
{
    /// <summary>
    /// Notices mouse presses while Alt is held, so the Alt release that follows doesn't open the menu.
    /// </summary>
    private sealed class AltClickFilter(XToolbarForm owner) : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x0201 or 0x0204 or 0x0207 or 0x020A or 0x00A1 or 0x00A4:
                    if ((Control.ModifierKeys & Keys.Alt) != 0)
                    {
                        owner._altUsedWithMouse = true;
                    }

                    break;
                case WM_SYSKEYDOWN when ((Keys)(int)m.WParam & Keys.KeyCode) == Keys.Menu && ((long)m.LParam & (1L << 30)) == 0:
                    owner._altUsedWithMouse = false; // a fresh Alt press
                    break;
            }

            return false;
        }
    }
}
