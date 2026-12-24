using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

public sealed partial class XTearOffWindow
{
    private sealed class TearOffPanel : XControl
    {
        private readonly XTearOffWindow _win;
        private readonly List<(Rectangle Bounds, ToolStripItem Item)> _rows = [];
        private int _hot = -1;
        private string _signature = "";

        public TearOffPanel(XTearOffWindow win)
        {
            _win = win;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AnimationDuration = 0;
            _signature = Signature();
        }

        private int RowH => Math.Max(Font.Height + S(8), S(26));
        private int SepH => S(9);

        private string Signature() => string.Join(
            "|",
            _win.Items.Select(i => $"{i.Text}{(i as ToolStripMenuItem)?.Checked}{i.Enabled}{i.Image?.GetHashCode()}"));

        public bool SignatureChanged()
        {
            var s = Signature();
            if (s == _signature)
            {
                return false;
            }

            _signature = s;
            return true;
        }

        private static string Shortcut(ToolStripItem item) => item is ToolStripMenuItem mi
            ? mi.ShortcutKeyDisplayString ?? (mi.ShortcutKeys != Keys.None && mi.ShowShortcutKeys
                ? TypeDescriptor.GetConverter(typeof(Keys)).ConvertToString(mi.ShortcutKeys) ?? ""
                : "")
            : "";

        public Size MeasureContent()
        {
            int w = S(160);
            int h = S(4);
            foreach (var item in _win.Items)
            {
                if (item is ToolStripSeparator)
                {
                    h += SepH;
                    continue;
                }

                var text = TextRenderer.MeasureText(
                    item.Text ?? "",
                    Font,
                    Size.Empty,
                    TextFormatFlags.HidePrefix | TextFormatFlags.SingleLine).Width;
                var sc = Shortcut(item);
                int sw = sc.Length > 0 ? TextRenderer.MeasureText(sc, Font).Width + S(24) : 0;
                w = Math.Max(w, S(36) + text + sw + S(28));
                h += RowH;
            }

            return new Size(w, h + S(4));
        }

        private void LayoutRows()
        {
            _rows.Clear();
            int y = S(4);
            foreach (var item in _win.Items)
            {
                int rh = item is ToolStripSeparator ? SepH : RowH;
                _rows.Add((new Rectangle(0, y, Width, rh), item));
                y += rh;
            }
        }

        protected override void PaintControl(PaintEventArgs e)
        {
            var g = e.Graphics;
            var t = Theme;
            using (var b = new SolidBrush(t.MenuBack))
            {
                g.FillRectangle(b, ClientRectangle);
            }

            LayoutRows();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < _rows.Count; i++)
            {
                var (r, item) = _rows[i];
                if (item is ToolStripSeparator)
                {
                    using var p = new Pen(t.MenuSeparator);
                    g.DrawLine(p, S(8), r.Top + r.Height / 2, r.Right - S(8), r.Top + r.Height / 2);
                    continue;
                }

                bool enabled = item.Enabled && item is not ToolStripControlHost;
                if (i == _hot && enabled)
                {
                    Painter.FillShape(g, t.MenuHover, Rectangle.Inflate(r, -S(4), -S(1)), S(4), CornerShape.Rounded);
                }

                var fore = enabled ? t.Text : t.TextDisabled;
                var icon = new Rectangle(r.Left + S(10), r.Top + (r.Height - S(16)) / 2, S(16), S(16));
                bool check = item is ToolStripMenuItem { Checked: true };
                if (check)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 60), Rectangle.Inflate(icon, S(3), S(3)), S(3), CornerShape.Rounded);
                }

                if (item.Image != null)
                {
                    Painter.DrawImage(g, item.Image, icon, enabled);
                }
                else if (check)
                {
                    using var pen = new Pen(fore, S(1.6f))
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round
                    };
                    g.DrawLines(
                        pen,
                        [
                            new PointF(icon.X + icon.Width * .2f, icon.Y + icon.Height * .52f),
                            new PointF(icon.X + icon.Width * .42f, icon.Y + icon.Height * .74f),
                            new PointF(icon.X + icon.Width * .82f, icon.Y + icon.Height * .3f)]);
                }

                var textRect = Rectangle.FromLTRB(icon.Right + S(10), r.Top, r.Right - S(24), r.Bottom);
                TextRenderer.DrawText(
                    g,
                    item.Text,
                    Font,
                    textRect,
                    fore,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HidePrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                var sc = Shortcut(item);
                if (sc.Length > 0)
                {
                    TextRenderer.DrawText(
                        g,
                        sc,
                        Font,
                        textRect,
                        enabled ? t.TextMuted : t.TextDisabled,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.SingleLine);
                }

                if (item is ToolStripDropDownItem { HasDropDownItems: true })
                {
                    Painter.Chevron(
                        g,
                        t.TextMuted,
                        new RectangleF(r.Right - S(20), r.Top, S(12), r.Height),
                        S(7f),
                        ArrowDirection.Right,
                        S(1.2f));
                }
            }
        }

        private int RowAt(Point p)
        {
            LayoutRows();
            return _rows.FindIndex(x => x.Bounds.Contains(p) && x.Item is not ToolStripSeparator);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = RowAt(e.Location);
            if (h != _hot)
            {
                _hot = h;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hot = -1;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && RowAt(e.Location) is >= 0 and var i)
            {
                Activate(i);
            }
        }

        public void Activate(int index)
        {
            LayoutRows();
            if (index < 0 || index >= _rows.Count)
            {
                return;
            }

            var (r, item) = _rows[index];
            if (!item.Enabled || item is ToolStripSeparator or ToolStripControlHost)
            {
                return;
            }

            if (item is ToolStripDropDownItem { HasDropDownItems: true } dd)
            {
                dd.DropDown.Show(PointToScreen(new Point(Width - S(4), r.Top)));
            }
            else
            {
                item.PerformClick();
            }

            _signature = "";
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Up or Keys.Down || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            LayoutRows();
            if (_rows.Count == 0)
            {
                return;
            }

            int step = e.KeyCode == Keys.Down ? 1 : e.KeyCode == Keys.Up ? -1 : 0;
            if (step != 0)
            {
                int i = _hot;
                for (int n = 0; n < _rows.Count; n++)
                {
                    i = (i + step + _rows.Count) % _rows.Count;
                    if (_rows[i].Item is not ToolStripSeparator)
                    {
                        break;
                    }
                }

                _hot = i;
                Invalidate();
                e.Handled = true;
            }
            else if (e.KeyCode is Keys.Enter or Keys.Space && _hot >= 0)
            {
                Activate(_hot);
                e.Handled = true;
            }
        }
    }
}
