namespace XUI.Editors;

public partial class XRichTextEditor
{
    /// <summary>
    /// Hover a grid of cells to choose a table size; click to insert.
    /// </summary>
    private sealed class TableSizePicker : Controls.XControl
    {
        private const int Cols = 10;
        private const int Rows = 8;

        private readonly XRichTextEditor _owner;
        private Size _hot = new(0, 0);

        public event EventHandler<Size>? Picked;

        public TableSizePicker(XRichTextEditor owner)
        {
            _owner = owner;
            AnimationDuration = 0;
            Font = owner.Font;
            Size = new Size(owner.LogicalToDeviceUnits(Cols * 20 + 12), owner.LogicalToDeviceUnits(Rows * 20 + 36));
        }

        private int Cell => S(20);

        private Rectangle CellRect(int c, int r) => new(S(6) + c * Cell, S(30) + r * Cell, Cell - S(3), Cell - S(3));

        protected override void PaintControl(PaintEventArgs e)
        {
            var g = e.Graphics;
            var t = Theme;
            using (var b = new SolidBrush(t.MenuBack))
            {
                g.FillRectangle(b, ClientRectangle);
            }

            string label = _hot.Width > 0 ? $"{_hot.Width} × {_hot.Height} table" : "Insert table";
            TextRenderer.DrawText(
                g,
                label,
                Font,
                new Rectangle(S(6), 0, Width - S(12), S(28)),
                t.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    var rc = CellRect(c, r);
                    bool on = c < _hot.Width && r < _hot.Height;
                    if (on)
                    {
                        using (var b = new SolidBrush(Theming.ColorUtil.WithAlpha(t.Accent, 90)))
                        {
                            g.FillRectangle(b, rc);
                        }
                    }

                    using var p = new Pen(on ? t.Accent : Theming.ColorUtil.WithAlpha(t.Text, 70));
                    g.DrawRectangle(p, rc);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int c = Math.Clamp((e.X - S(6)) / Cell + 1, 0, Cols);
            int r = Math.Clamp((e.Y - S(30)) / Cell + 1, 0, Rows);
            if (e.Y < S(30))
            {
                c = r = 0;
            }

            var hot = new Size(c, r);
            if (hot != _hot)
            {
                _hot = hot;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hot = Size.Empty;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && _hot.Width > 0 && _hot.Height > 0)
            {
                Picked?.Invoke(this, _hot);
            }
        }
    }
}
