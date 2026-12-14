using System.Runtime.CompilerServices;
using XUI.Native;
using XUI.Theming;

namespace XUI.Controls;

public static partial class ThemedScrollBars
{
    /// <summary>
    /// The overlay for one control: watches its messages, mirrors its native bars.
    /// </summary>
    private sealed class Skin : NativeWindow
    {
        private readonly Control _target;
        internal XScrollBar? V;
        internal XScrollBar? H;
        private Panel? _corner;
        private Control? _host;
        private readonly List<Control> _chain = [];
        private bool _syncing;

        public Skin(Control target)
        {
            _target = target;
            target.HandleCreated += (_, _) =>
            {
                AssignHandle(target.Handle);
                Sync();
            };
            target.HandleDestroyed += (_, _) => ReleaseHandle();
            target.Disposed += (_, _) => DisposeOverlays();
            target.VisibleChanged += (_, _) => Sync();
            target.ParentChanged += (_, _) =>
            {
                Rehost();
                Sync();
            };
            target.LocationChanged += (_, _) => Sync();
            target.SizeChanged += (_, _) => Sync();
            if (target.IsHandleCreated)
            {
                AssignHandle(target.Handle);
            }

            ThemeManager.ThemeChanged += OnTheme;
            Sync();
        }

        internal bool IsDead => _target.IsDisposed;

        /// <summary>
        /// Idle check: only touches the overlays when the native state changed.
        /// </summary>
        internal void IdleSync()
        {
            if (!_target.IsHandleCreated || !_target.Visible)
            {
                return;
            }

            var key = (Pos(NativeMethods.SB_VERT), Pos(NativeMethods.SB_HORZ), _target.Bounds, V?.Visible ?? false, H?.Visible ?? false);
            if (key.Equals(_last))
            {
                return;
            }

            _last = key;
            Sync();
        }

        private (int, int, Rectangle, bool, bool) _last;

        private int Pos(int bar)
        {
            var si = new NativeMethods.SCROLLINFO
            {
                cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.SCROLLINFO>(),
                fMask = NativeMethods.SIF_POS | NativeMethods.SIF_RANGE | NativeMethods.SIF_PAGE
            };
            return NativeMethods.GetScrollInfo(_target.Handle, bar, ref si) ? si.nPos * 31 + si.nMax * 7 + si.nPage : -1;
        }

        private void OnTheme(object? s, EventArgs e)
        {
            if (!_target.IsDisposed && _target.IsHandleCreated)
            {
                _target.BeginInvoke(Sync);
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            switch (m.Msg)
            {
                case 0x000F: // WM_PAINT
                case 0x0085: // WM_NCPAINT
                case NativeMethods.WM_VSCROLL:
                case NativeMethods.WM_HSCROLL:
                case 0x020A: // WM_MOUSEWHEEL
                case 0x020E: // WM_MOUSEHWHEEL
                case 0x0005: // WM_SIZE
                case 0x0047: // WM_WINDOWPOSCHANGED
                case 0x0101: // WM_KEYUP
                case 0x0202: // WM_LBUTTONUP
                    Sync();
                    break;
            }
        }

        /// <summary>
        /// The nearest ancestor that can hold the overlay without laying it out (not a Flow / Table layout panel).
        /// </summary>
        private void Rehost()
        {
            foreach (var c in _chain)
            {
                c.LocationChanged -= ChainMoved;
                c.SizeChanged -= ChainMoved;
                c.VisibleChanged -= ChainMoved;
            }

            _chain.Clear();
            var host = _target.Parent;
            while (host is FlowLayoutPanel or TableLayoutPanel)
            {
                _chain.Add(host);
                host = host.Parent;
            }

            foreach (var c in _chain)
            {
                c.LocationChanged += ChainMoved;
                c.SizeChanged += ChainMoved;
                c.VisibleChanged += ChainMoved;
            }

            if (host == _host)
            {
                return;
            }

            if (_host != null)
            {
                _host.Resize -= ChainMoved;
                foreach (var b in Overlays())
                {
                    _host.Controls.Remove(b);
                }
            }

            _host = host;
            if (_host != null)
            {
                _host.Resize += ChainMoved;
                foreach (var b in Overlays())
                {
                    _host.Controls.Add(b);
                }
            }
        }

        private void ChainMoved(object? s, EventArgs e) => Sync();

        private IEnumerable<Control> Overlays()
        {
            if (V != null)
            {
                yield return V;
            }

            if (H != null)
            {
                yield return H;
            }

            if (_corner != null)
            {
                yield return _corner;
            }
        }

        public void Sync()
        {
            if (_syncing || _target.IsDisposed)
            {
                return;
            }

            _syncing = true;
            try
            {
                if (_host == null || _host != NearestHost())
                {
                    Rehost();
                }

                bool shown = _target.IsHandleCreated && _target.Visible && _host != null;
                var vr = shown ? BarRect(NativeMethods.OBJID_VSCROLL) : Rectangle.Empty;
                var hr = shown ? BarRect(NativeMethods.OBJID_HSCROLL) : Rectangle.Empty;
                Update(ref V, vr, NativeMethods.SB_VERT, Orientation.Vertical);
                Update(ref H, hr, NativeMethods.SB_HORZ, Orientation.Horizontal);
                if (!vr.IsEmpty && !hr.IsEmpty)
                {
                    // the little square where the two bars meet
                    if (_corner == null)
                    {
                        _corner = new Panel { Tag = this };
                        _host!.Controls.Add(_corner);
                    }

                    _corner.BackColor = Back();
                    _corner.SetBounds(vr.Left, hr.Top, vr.Width, hr.Height);
                    Place(_corner);
                }
                else if (_corner != null)
                {
                    _corner.Visible = false;
                }
            }
            finally
            {
                _syncing = false;
            }
        }

        private Control? NearestHost()
        {
            var h = _target.Parent;
            while (h is FlowLayoutPanel or TableLayoutPanel)
            {
                h = h.Parent;
            }

            return h;
        }

        /// <summary>
        /// The native bar's rectangle in host coordinates (empty when hidden).
        /// </summary>
        private Rectangle BarRect(int id)
        {
            var info = new NativeMethods.SCROLLBARINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.SCROLLBARINFO>() };
            if (!NativeMethods.GetScrollBarInfo(_target.Handle, id, ref info))
            {
                return Rectangle.Empty;
            }

            if ((info.state0 & NativeMethods.STATE_SYSTEM_INVISIBLE) != 0)
            {
                return Rectangle.Empty; // disabled bars are still covered
            }

            var r = Rectangle.FromLTRB(info.rcScrollBar.Left, info.rcScrollBar.Top, info.rcScrollBar.Right, info.rcScrollBar.Bottom);
            if (r.Width <= 0 || r.Height <= 0)
            {
                return Rectangle.Empty;
            }

            return _host!.RectangleToClient(r);
        }

        private Color Back()
        {
            Control c = _target;
            while (c.BackColor.A < 255 && c.Parent != null)
            {
                c = c.Parent;
            }

            return c.BackColor.A == 255 ? c.BackColor : ThemeManager.Current.Window;
        }

        private void Update(ref XScrollBar? bar, Rectangle r, int which, Orientation o)
        {
            if (r.IsEmpty)
            {
                if (bar != null)
                {
                    bar.Visible = false;
                }

                return;
            }

            if (bar == null)
            {
                bar = new XScrollBar
                {
                    Orientation = o,
                    Tag = this,
                    AnimationDuration = 120
                };
                var b = bar;
                b.Scroll += (_, e) => ScrollTarget(o, b.Value, e.Type);
                _host!.Controls.Add(b);
            }

            var si = new NativeMethods.SCROLLINFO
            {
                cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.SCROLLINFO>(),
                fMask = NativeMethods.SIF_ALL
            };
            if (NativeMethods.GetScrollInfo(_target.Handle, which, ref si))
            {
                int page = Math.Max(1, si.nPage);
                bar.Minimum = si.nMin;
                bar.Maximum = Math.Max(si.nMin, si.nMax);
                bar.LargeChange = page;
                bar.SmallChange = _target is TextBoxBase and not RichTextBox ? 1 : Math.Max(1, page / 10);
                bar.Value = si.nPos;
            }

            bar.BackColor = Back();
            bar.Bounds = r;
            Place(bar);
        }

        /// <summary>
        /// Shows an overlay in front of the target, clipped to what the layout panels in between let show.
        /// </summary>
        private void Place(Control overlay)
        {
            var clip = _host!.ClientRectangle;
            for (Control? c = _target.Parent; c != null && c != _host; c = c.Parent)
            {
                clip.Intersect(_host.RectangleToClient(c.RectangleToScreen(c.ClientRectangle)));
            }

            var vis = Rectangle.Intersect(overlay.Bounds, clip);
            if (vis.IsEmpty)
            {
                overlay.Visible = false;
                return;
            }

            overlay.Region = vis == overlay.Bounds
                ? null
                : new Region(new Rectangle(vis.Left - overlay.Left, vis.Top - overlay.Top, vis.Width, vis.Height));
            overlay.Visible = true;
            if (_host.Controls.GetChildIndex(overlay) != 0)
            {
                overlay.BringToFront();
            }
        }

        /// <summary>
        /// Scrolls the control to a position chosen on the themed bar.
        /// </summary>
        private void ScrollTarget(Orientation o, int value, ScrollEventType type)
        {
            if (_syncing || !_target.IsHandleCreated)
            {
                return;
            }

            bool vertical = o == Orientation.Vertical;
            var h = _target.Handle;
            switch (_target)
            {
                case ScrollableControl sc when sc.AutoScroll:
                    {
                        var p = sc.AutoScrollPosition; // negative offsets
                        sc.AutoScrollPosition = vertical ? new Point(-p.X, value) : new Point(value, -p.Y);
                        break;
                    }

                case RichTextBox:
                    {
                        var p = new NativeMethods.POINT();
                        NativeMethods.SendMessage(h, NativeMethods.EM_GETSCROLLPOS, IntPtr.Zero, ref p);
                        if (vertical)
                        {
                            p.Y = value;
                        }
                        else
                        {
                            p.X = value;
                        }

                        NativeMethods.SendMessage(h, NativeMethods.EM_SETSCROLLPOS, IntPtr.Zero, ref p);
                        break;
                    }

                case TextBoxBase when vertical:
                    {
                        var si = new NativeMethods.SCROLLINFO
                        {
                            cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.SCROLLINFO>(),
                            fMask = NativeMethods.SIF_POS
                        };
                        NativeMethods.GetScrollInfo(h, NativeMethods.SB_VERT, ref si);
                        NativeMethods.SendMessage(h, NativeMethods.EM_LINESCROLL, IntPtr.Zero, value - si.nPos);
                        break;
                    }

                default:
                    {
                        int msg = vertical ? NativeMethods.WM_VSCROLL : NativeMethods.WM_HSCROLL;
                        NativeMethods.SendMessage(h, msg, (IntPtr)((value << 16) | NativeMethods.SB_THUMBPOSITION), IntPtr.Zero);
                        NativeMethods.SendMessage(h, msg, (IntPtr)NativeMethods.SB_ENDSCROLL, IntPtr.Zero);
                        break;
                    }
            }

            Sync();
        }

        private void DisposeOverlays()
        {
            ThemeManager.ThemeChanged -= OnTheme;
            foreach (var c in _chain)
            {
                c.LocationChanged -= ChainMoved;
                c.SizeChanged -= ChainMoved;
                c.VisibleChanged -= ChainMoved;
            }

            if (_host != null)
            {
                _host.Resize -= ChainMoved;
            }

            foreach (var b in Overlays().ToList())
            {
                b.Parent?.Controls.Remove(b);
                b.Dispose();
            }

            V = H = null;
            _corner = null;
            ReleaseHandle();
        }
    }
}
