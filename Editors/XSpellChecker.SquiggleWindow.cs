using System.ComponentModel;
using System.Runtime.InteropServices;
using XUI.Controls;

namespace XUI.Editors;

public partial class XSpellChecker
{
    /// <summary>
    /// Subclasses a text box: paints squiggles after it paints, and replaces its context menu.
    /// </summary>
    private sealed class SquiggleWindow : NativeWindow
    {
        private const int WM_PAINT = 0x000F;
        private const int WM_CONTEXTMENU = 0x007B;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_CHAR = 0x0102;
        private const int WM_LBUTTONDOWN = 0x0201;

        private readonly XSpellChecker _owner;
        private readonly TextBoxBase _box;
        private string _text = "";
        private bool _textValid;
        private (int A, int B) _range = (-1, -1);
        private List<SpellingError> _errors = [];
        private bool _typing;

        public SquiggleWindow(XSpellChecker owner, TextBoxBase box)
        {
            _owner = owner;
            _box = box;
            box.HandleCreated += Box_HandleCreated;
            box.HandleDestroyed += Box_HandleDestroyed;
            box.TextChanged += Box_TextChanged;
            if (box.IsHandleCreated)
            {
                AssignHandle(box.Handle);
            }

            box.Invalidate();
        }

        public IReadOnlyList<SpellingError> Errors => _errors;

        private void Box_HandleCreated(object? s, EventArgs e) => AssignHandle(_box.Handle);
        private void Box_HandleDestroyed(object? s, EventArgs e) => ReleaseHandle();

        private void Box_TextChanged(object? s, EventArgs e)
        {
            _textValid = false;
            _range = (-1, -1);
        }

        public void Detach()
        {
            _box.HandleCreated -= Box_HandleCreated;
            _box.HandleDestroyed -= Box_HandleDestroyed;
            _box.TextChanged -= Box_TextChanged;
            ReleaseHandle();
            _box.Invalidate();
        }

        public void Invalidate()
        {
            _range = (-1, -1);
            if (_box.IsHandleCreated)
            {
                _box.Invalidate();
            }
        }

        private string Text
        {
            get
            {
                if (!_textValid)
                {
                    _text = CheckableText(_box);
                    _textValid = true;
                }

                return _text;
            }
        }

        private void UpdateErrors()
        {
            var text = Text;
            if (text.Length == 0)
            {
                _errors = [];
                return;
            }

            int a = Math.Max(0, _box.GetCharIndexFromPosition(Point.Empty));
            int b = Math.Min(
                text.Length,
                _box.GetCharIndexFromPosition(new Point(_box.ClientSize.Width - 1, _box.ClientSize.Height - 1)) + 1);
            // widen to whitespace so partly visible words are checked whole
            while (a > 0 && !char.IsWhiteSpace(text[a - 1]))
            {
                a--;
            }

            while (b < text.Length && !char.IsWhiteSpace(text[b]))
            {
                b++;
            }

            if ((a, b) == _range)
            {
                return;
            }

            _range = (a, b);
            if (b <= a)
            {
                _errors = [];
                return;
            }

            _errors = _owner.Check(text[a..b]).Select(e => e with { Start = e.Start + a }).ToList();
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_CHAR:
                    _typing = char.IsLetter((char)(long)m.WParam);
                    break;
                case WM_KEYDOWN or WM_LBUTTONDOWN:
                    _typing = false;
                    _range = (-1, -1);
                    break;
                case WM_CONTEXTMENU when _owner.Checker.IsAvailable:
                    if (ShowMenu(m.LParam))
                    {
                        return;
                    }

                    break;
            }

            base.WndProc(ref m);
            if (m.Msg == WM_PAINT && _owner.AsYouType && _owner.Checker.IsAvailable)
            {
                PaintSquiggles();
            }
        }

        private void PaintSquiggles()
        {
            UpdateErrors();
            if (_errors.Count == 0)
            {
                return;
            }

            var text = Text;
            int caret = _box.SelectionStart;
            float dpi = _box.DeviceDpi / 96f;
            using var g = Graphics.FromHwnd(Handle);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(_owner.EffectiveSquiggle, Math.Max(1f, dpi));
            var client = _box.ClientRectangle;
            foreach (var e in _errors)
            {
                // don't nag about the word being typed right now
                if (_typing && _box.Focused && _box.SelectionLength == 0 && caret == e.Start + e.Length)
                {
                    continue;
                }

                if (e.Start >= text.Length)
                {
                    continue;
                }

                var p1 = _box.GetPositionFromCharIndex(e.Start);
                int endIdx = e.Start + e.Length;
                int x2 = endIdx < text.Length && _box.GetLineFromCharIndex(endIdx) == _box.GetLineFromCharIndex(e.Start)
                    ? _box.GetPositionFromCharIndex(endIdx).X
                    : p1.X + TextRenderer.MeasureText(
                        text.Substring(e.Start, e.Length),
                        _box.Font,
                        Size.Empty,
                        TextFormatFlags.NoPadding).Width;
                int line = _box.GetLineFromCharIndex(e.Start);
                int next = _box.GetFirstCharIndexFromLine(line + 1);
                int lineH = next > 0 ? _box.GetPositionFromCharIndex(next).Y - p1.Y : 0;
                if (lineH <= 0 || lineH > _box.Font.Height * 4)
                {
                    lineH = _box.Font.Height;
                }

                float y = p1.Y + lineH - 2.5f * dpi;
                if (y < 0 || p1.Y > client.Bottom)
                {
                    continue;
                }

                DrawWave(g, pen, p1.X, Math.Max(x2, p1.X + (int)(4 * dpi)), y, dpi);
            }
        }

        private static void DrawWave(Graphics g, Pen pen, float x1, float x2, float y, float dpi)
        {
            float step = 2f * dpi;
            float amp = 1.2f * dpi;
            var pts = new List<PointF>();
            bool up = true;
            for (float x = x1; x <= x2; x += step)
            {
                pts.Add(new PointF(x, y + (up ? -amp : amp)));
                up = !up;
            }

            if (pts.Count > 1)
            {
                g.DrawLines(pen, pts.ToArray());
            }
        }

        private bool ShowMenu(nint lParam)
        {
            int lp = (int)(long)lParam;
            var screen = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
            Point client;
            if (screen.X == -1 && screen.Y == -1)
            {
                client = _box.GetPositionFromCharIndex(_box.SelectionStart);
                screen = _box.PointToScreen(client);
            } // keyboard
            else
            {
                client = _box.PointToClient(screen);
            }

            int index = _box.GetCharIndexFromPosition(client);
            _range = (-1, -1);
            UpdateErrors();
            var hit = _errors.FirstOrDefault(e => index >= e.Start && index <= e.Start + e.Length && e.Length > 0);
            bool onError = hit.Length > 0;
            if (!onError && _box.ContextMenuStrip != null)
            {
                return false; // the app's own menu
            }

            var menu = new XContextMenuStrip();
            if (onError)
            {
                var text = Text;
                var word = text.Substring(hit.Start, Math.Min(hit.Length, text.Length - hit.Start));
                IEnumerable<string> suggestions = hit.Action switch
                {
                    SpellingAction.Replace => [hit.Replacement],
                    SpellingAction.Delete => [],
                    _ => _owner.Suggest(word).Take(6),
                };
                var bold = new Font(menu.Font, FontStyle.Bold);
                int count = 0;
                foreach (var s in suggestions)
                {
                    var replacement = s;
                    menu.Items.Add(new ToolStripMenuItem(replacement, null, (_, _) => Replace(hit, replacement)) { Font = bold });
                    count++;
                }

                if (hit.Action == SpellingAction.Delete)
                {
                    menu.Items.Add(new ToolStripMenuItem($"Delete repeated word \"{word}\"", null, (_, _) => Replace(hit with
                    {
                        Start = Math.Max(0, hit.Start - 1),
                        Length = hit.Length + (hit.Start > 0 ? 1 : 0)
                    }, ""))
                    {
                        Font = bold
                    });
                }
                else if (count == 0)
                {
                    menu.Items.Add(new ToolStripMenuItem("(no suggestions)") { Enabled = false });
                }

                if (hit.Action != SpellingAction.Delete)
                {
                    menu.Items.Add(new ToolStripSeparator());
                    menu.Items.Add("Ignore All", null, (_, _) => _owner.IgnoreAll(word));
                    menu.Items.Add("Add to Dictionary", null, (_, _) => _owner.AddToDictionary(word));
                }

                menu.Items.Add(new ToolStripSeparator());
                menu.Closed += (_, _) => bold.Dispose();
            }

            bool sel = _box.SelectionLength > 0;
            bool ro = _box.ReadOnly;
            menu.Items.Add(new ToolStripMenuItem("Cut", null, (_, _) => _box.Cut())
            {
                Enabled = sel && !ro,
                ShortcutKeyDisplayString = "Ctrl+X"
            });
            menu.Items.Add(new ToolStripMenuItem("Copy", null, (_, _) => _box.Copy())
            {
                Enabled = sel,
                ShortcutKeyDisplayString = "Ctrl+C"
            });
            menu.Items.Add(new ToolStripMenuItem("Paste", null, (_, _) => _box.Paste())
            {
                Enabled = !ro && Clipboard.ContainsText(),
                ShortcutKeyDisplayString = "Ctrl+V"
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Select All", null, (_, _) => _box.SelectAll()) { ShortcutKeyDisplayString = "Ctrl+A" });
            menu.Closed += (_, _) => _box.BeginInvoke(menu.Dispose);
            menu.Show(screen);
            return true;
        }

        private void Replace(SpellingError e, string with)
        {
            if (_box.ReadOnly)
            {
                return;
            }

            _box.Select(e.Start, e.Length);
            _box.SelectedText = with;
            _box.Focus();
        }
    }
}
