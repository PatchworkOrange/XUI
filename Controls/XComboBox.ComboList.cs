using System.Diagnostics.CodeAnalysis;

namespace XUI.Controls;

public partial class XComboBox
{
    /// <summary>
    /// The drop-down: the combo's own item drawing, hover tracking, keyboard, and a themed scroll bar.
    /// </summary>
    internal sealed class ComboList : XControl
    {
        private readonly XComboBox _owner;

        private readonly XScrollBar _bar = new()
        {
            Orientation = Orientation.Vertical,
            Visible = false
        };

        private int _top;
        private int _hot;
        private readonly int _itemH;
        private readonly int _rows;

        public ComboList(XComboBox owner)
        {
            _owner = owner;
            Font = owner.Font;
            AnimationDuration = 0;
            SetStyle(ControlStyles.Selectable, true);
            _itemH = Math.Max(owner.ItemHeight, owner.Font.Height + S(8));
            _rows = Math.Max(1, Math.Min(owner.MaxDropDownItems, owner.Items.Count));
            _hot = Math.Max(0, owner.SelectedIndex);
            int w = Math.Max(owner.Width, owner.DropDownWidth);
            Size = new Size(w, _rows * _itemH + 2);
            if (owner.Items.Count > _rows)
            {
                _bar.Visible = true;
                _bar.SetBounds(w - S(12) - 1, 1, S(12), Height - 2);
                _bar.Maximum = owner.Items.Count - 1;
                _bar.LargeChange = _rows;
                _bar.SmallChange = 1;
                _bar.Scroll += (_, _) =>
                {
                    _top = _bar.Value;
                    Invalidate();
                };
                Controls.Add(_bar);
            }

            EnsureVisible(_hot);
        }

        internal int TopIndex => _top;
        internal int HotIndex => _hot;

        private void EnsureVisible(int i)
        {
            if (i < _top)
            {
                _top = i;
            }
            else if (i >= _top + _rows)
            {
                _top = i - _rows + 1;
            }

            _top = Math.Clamp(_top, 0, Math.Max(0, _owner.Items.Count - _rows));
            if (_bar.Visible)
            {
                _bar.Value = _top;
            }

            Invalidate();
        }

        protected override void PaintControl(PaintEventArgs e)
        {
            var g = e.Graphics;
            var t = Theme;
            using (var b = new SolidBrush(t.MenuBack))
            {
                g.FillRectangle(b, ClientRectangle);
            }

            int w = Width - 2 - (_bar.Visible ? S(12) : 0);
            for (int r = 0; r < _rows; r++)
            {
                int i = _top + r;
                if (i >= _owner.Items.Count)
                {
                    break;
                }

                var bounds = new Rectangle(1, 1 + r * _itemH, w, _itemH);
                var state = i == _hot ? DrawItemState.Selected : DrawItemState.None;
                _owner.OnDrawItem(new DrawItemEventArgs(g, Font, bounds, i, state, t.Text, t.MenuBack));
            }

            using var p = new Pen(t.MenuBorder);
            g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        private int IndexAt(Point p)
        {
            if (_bar.Visible && p.X >= _bar.Left)
            {
                return -1;
            }

            int i = _top + (p.Y - 1) / _itemH;
            return p.Y >= 1 && i < _owner.Items.Count ? i : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = IndexAt(e.Location);
            if (i >= 0 && i != _hot)
            {
                _hot = i;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int i = IndexAt(e.Location);
            if (e.Button == MouseButtons.Left && i >= 0)
            {
                Commit(i);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!_bar.Visible)
            {
                return;
            }

            _top = Math.Clamp(
                _top - Math.Sign(e.Delta) * Math.Max(1, SystemInformation.MouseWheelScrollLines),
                0,
                _owner.Items.Count - _rows);
            _bar.Value = _top;
            Invalidate();
        }

        internal void Commit(int i)
        {
            _owner.CloseList();
            if (_owner.SelectedIndex != i)
            {
                _owner.SelectedIndex = i;
                _owner.OnSelectionChangeCommitted(EventArgs.Empty);
            }

            _owner.Focus();
        }

        protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Up
            or Keys.Down
            or Keys.PageUp
            or Keys.PageDown
            or Keys.Home
            or Keys.End
            or Keys.Enter
            or Keys.Escape
            || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int n = _owner.Items.Count;
            int i = _hot;
            switch (e.KeyCode)
            {
                case Keys.Up:
                    i--;
                    break;
                case Keys.Down:
                    i++;
                    break;
                case Keys.PageUp:
                    i -= _rows;
                    break;
                case Keys.PageDown:
                    i += _rows;
                    break;
                case Keys.Home:
                    i = 0;
                    break;
                case Keys.End:
                    i = n - 1;
                    break;
                case Keys.Enter or Keys.F4:
                    Commit(_hot);
                    return;
                case Keys.Escape:
                    _owner.CloseList();
                    _owner.Focus();
                    return;
                default:
                    return;
            }

            _hot = Math.Clamp(i, 0, n - 1);
            EnsureVisible(_hot);
            e.Handled = true;
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (char.IsControl(e.KeyChar))
            {
                return;
            }

            // jump to the next item starting with the typed letter
            int n = _owner.Items.Count;
            for (int k = 1; k <= n; k++)
            {
                int i = (_hot + k) % n;
                if ((_owner.GetItemText(_owner.Items[i]) ?? "").StartsWith(e.KeyChar.ToString(), StringComparison.CurrentCultureIgnoreCase))
                {
                    _hot = i;
                    EnsureVisible(i);
                    break;
                }
            }
        }
    }
}
