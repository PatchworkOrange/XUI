using static XUI.Native.NativeMethods;

namespace XUI.Forms;

public partial class XForm
{
    /// <summary>
    /// Lets clicks near the window edge fall through child controls so the form can be resized.
    /// </summary>
    private sealed class EdgeHook : NativeWindow
    {
        private readonly XForm _form;
        private readonly Control _control;

        public EdgeHook(XForm form, Control control)
        {
            _form = form;
            _control = control;
            if (control.IsHandleCreated)
            {
                AssignHandle(control.Handle);
            }

            control.HandleCreated += OnCreated;
            control.HandleDestroyed += OnDestroyed;
        }

        private void OnCreated(object? s, EventArgs e)
        {
            if (Handle == IntPtr.Zero)
            {
                AssignHandle(_control.Handle);
            }
        }

        private void OnDestroyed(object? s, EventArgs e) => ReleaseHandle();

        public void Detach()
        {
            _control.HandleCreated -= OnCreated;
            _control.HandleDestroyed -= OnDestroyed;
            ReleaseHandle();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST && _form.IsInResizeEdge(new Point(LoWord(m.LParam), HiWord(m.LParam))))
            {
                m.Result = HTTRANSPARENT;
                return;
            }

            base.WndProc(ref m);
        }
    }
}
