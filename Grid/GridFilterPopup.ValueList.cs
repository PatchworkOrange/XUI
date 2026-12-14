using XUI.Controls;
using XUI.Drawing;

namespace XUI.Grid;

internal sealed partial class GridFilterPopup
{
    /// <summary>
    /// Virtual checklist with a "(Select All)" row, themed, scrollable.
    /// </summary>
    internal sealed class ValueList : XControl
    {
        private readonly List<ValueItem> _all;
        private List<ValueItem> _visible;
        private readonly XScrollBar _bar = new() { Orientation = Orientation.Vertical };
        private string _filter = "";
        private int _top;
        private int _hot = -1;

        public ValueList(List<ValueItem> items)
        {
            _all = items;
            _visible = items;
            SetStyle(ControlStyles.Selectable, true);
            _bar.Scroll += (_, _) =>
            {
                _top = _bar.Value;
                Invalidate();
            };
            Controls.Add(_bar);
        }

        private int RowH => S(26);
        private int Count => _visible.Count + 1; // + Select All
        private int Capacity => Math.Max(1, Height / RowH);

        [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string Filter
        {
            get => _filter;
            set
            {
                _filter = value ?? "";
                _visible = _filter.Length == 0
                    ? _all
                    : _all.Where(i => i.Text.Contains(_filter, StringComparison.CurrentCultureIgnoreCase)).ToList();
                if (_filter.Length > 0)
                {
                    foreach (var i in _all)
                    {
                        i.Checked = _visible.Contains(i); // Excel: searching selects the matches
                    }
                }

                _top = 0;
                UpdateBar();
                Invalidate();
            }
        }

        public bool AllChecked => _all.All(i => i.Checked);

        public IEnumerable<string> CheckedVisible() => _visible.Where(i => i.Checked).Select(i => i.Text);

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _bar.SetBounds(Width - S(12), 0, S(12), Height);
            UpdateBar();
        }

        private void UpdateBar()
        {
            _bar.Maximum = Math.Max(0, Count - 1);
            _bar.LargeChange = Capacity;
            _bar.Visible = Count > Capacity;
            _bar.Value = Math.Clamp(_top, 0, _bar.MaxValue);
        }

        protected override void PaintControl(PaintEventArgs e)
        {
            var g = e.Graphics;
            var t = Theme;
            using (var b = new SolidBrush(t.InputBack))
            {
                g.FillRectangle(b, ClientRectangle);
            }

            int rh = RowH;
            int s = S(16);
            for (int i = _top; i < Math.Min(Count, _top + Capacity + 1); i++)
            {
                int y = (i - _top) * rh;
                if (i == _hot)
                {
                    using (var hb = new SolidBrush(t.MenuHover))
                    {
                        g.FillRectangle(hb, 0, y, Width, rh);
                    }
                }

                bool? state = i == 0
                    ? (_visible.All(v => v.Checked) ? true : _visible.Any(v => v.Checked) ? null : false)
                    : _visible[i - 1].Checked;
                var box = new Rectangle(S(6), y + (rh - s) / 2, s, s);
                if (state == true)
                {
                    Painter.FillShape(g, t.Accent, box, S(3f), CornerShape);
                    using var pen = new Pen(t.AccentText, S(1.6f));
                    g.DrawLines(
                        pen,
                        [
                            new PointF(box.X + s * .25f, box.Y + s * .52f),
                            new PointF(box.X + s * .43f, box.Y + s * .70f),
                            new PointF(box.X + s * .76f, box.Y + s * .32f)]);
                }
                else
                {
                    Painter.DrawShape(g, t.TextMuted, S(1.2f), box, S(3f), CornerShape);
                    if (state == null)
                    {
                        Painter.FillShape(g, t.Accent, Rectangle.Inflate(box, -S(4), -S(4)), S(1f), CornerShape);
                    }
                }

                string text = i == 0 ? (_filter.Length > 0 ? "(Select All Search Results)" : "(Select All)") : _visible[i - 1].Text;
                var tr = Rectangle.FromLTRB(box.Right + S(8), y, Width - S(16), y + rh);
                TextRenderer.DrawText(
                    g,
                    text,
                    Font,
                    tr,
                    t.Text,
                    TextFormatFlags.VerticalCenter
                        | TextFormatFlags.Left
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPrefix
                        | TextFormatFlags.PreserveGraphicsClipping);
                if (i > 0)
                {
                    TextRenderer.DrawText(
                        g,
                        _visible[i - 1].Count.ToString("N0"),
                        Font,
                        tr,
                        t.TextMuted,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.PreserveGraphicsClipping);
                }
            }

            if (_visible.Count == 0)
            {
                TextRenderer.DrawText(
                    g,
                    "No matches",
                    Font,
                    new Rectangle(0, rh, Width, rh),
                    t.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = _top + e.Y / RowH;
            if (h >= Count)
            {
                h = -1;
            }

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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i = _top + e.Y / RowH;
            if (i >= Count)
            {
                return;
            }

            if (i == 0)
            {
                bool all = !_visible.All(v => v.Checked);
                foreach (var v in _visible)
                {
                    v.Checked = all;
                }
            }
            else
            {
                _visible[i - 1].Checked = !_visible[i - 1].Checked;
            }

            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _top = Math.Clamp(_top - Math.Sign(e.Delta) * 3, 0, Math.Max(0, Count - Capacity));
            UpdateBar();
            Invalidate();
        }
    }
}
