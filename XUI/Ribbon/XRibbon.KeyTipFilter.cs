namespace XUI.Ribbon;

public partial class XRibbon
{
    private sealed class KeyTipFilter(XRibbon ribbon) : IMessageFilter
    {
        private const int WM_KEYDOWN = 256;

        private const int WM_KEYUP = 257;

        private const int WM_CHAR = 258;

        private const int WM_SYSKEYDOWN = 260;

        private const int WM_SYSKEYUP = 261;

        private const int WM_SYSCHAR = 262;

        private const int WM_LBUTTONDOWN = 513;

        private const int WM_RBUTTONDOWN = 516;

        private const int WM_NCLBUTTONDOWN = 161;

        private bool _altDown;

        private bool _otherKey;

        private bool Mine(nint hwnd)
        {
            Form? form = ribbon.FindForm();
            if (form == null || !form.Visible || Form.ActiveForm != form)
            {
                return false;
            }

            Control? control = Control.FromChildHandle(hwnd);
            return control != null && (control == form || control.FindForm() == form);
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (!ribbon._keyTipsEnabled || ribbon.IsDisposed)
            {
                return false;
            }

            switch (m.Msg)
            {
                case 256:
                case 260:
                    {
                        if (!Mine(m.HWnd))
                        {
                            return false;
                        }

                        Keys keys = (Keys)m.WParam;
                        if (ribbon._inKeyTips)
                        {
                            return keys == Keys.Menu || ribbon.ProcessKeyTip(keys);
                        }

                        if (keys == Keys.Menu)
                        {
                            if (!_altDown)
                            {
                                _altDown = true;
                                _otherKey = false;
                            }

                            return false;
                        }

                        if (_altDown)
                        {
                            _otherKey = true;
                        }

                        if (keys == Keys.F10 && Control.ModifierKeys == Keys.None && ribbon.Visible)
                        {
                            ribbon.ShowKeyTips();
                            return true;
                        }

                        if (keys == Keys.F1 && Control.ModifierKeys == Keys.Control && ribbon.Visible)
                        {
                            ribbon.Minimized = !ribbon.Minimized;
                            return true;
                        }

                        if (keys == Keys.Q && Control.ModifierKeys == Keys.Alt && ribbon.ShowSearch && ribbon.Visible)
                        {
                            _altDown = false;
                            ribbon.FocusSearch();
                            return true;
                        }

                        return false;
                    }

                case 257:
                case 261:
                    {
                        Keys keys2 = (Keys)m.WParam;
                        if (keys2 != Keys.Menu)
                        {
                            return ribbon._inKeyTips && Mine(m.HWnd);
                        }

                        bool flag = _altDown && !_otherKey;
                        _altDown = false;
                        if (!flag || !Mine(m.HWnd))
                        {
                            return false;
                        }

                        if (ribbon._inKeyTips)
                        {
                            ribbon.ExitKeyTips();
                        }
                        else
                        {
                            ribbon.ShowKeyTips();
                        }

                        return true;
                    }

                case 258:
                case 262:
                    return ribbon._inKeyTips && Mine(m.HWnd);
                case 161:
                case 513:
                case 516:
                    if (ribbon._inKeyTips)
                    {
                        ribbon.ExitKeyTips();
                    }

                    _altDown = false;
                    return false;
                default:
                    return false;
            }
        }
    }
}
