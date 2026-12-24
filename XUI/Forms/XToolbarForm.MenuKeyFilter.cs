namespace XUI.Forms;

public partial class XToolbarForm
{
    private sealed class MenuKeyFilter(XToolbarForm owner) : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_KEYDOWN && m.Msg != WM_SYSKEYDOWN)
            {
                return false;
            }

            return owner.HandleMenuKey((Keys)(int)m.WParam & Keys.KeyCode);
        }
    }
}
