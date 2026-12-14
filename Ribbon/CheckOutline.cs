using System.ComponentModel;
using System.Runtime.CompilerServices;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Ribbon;

internal sealed partial class CheckOutline : XControl
{
    private List<Row> _rows = new List<Row>();

    private readonly XScrollBar _bar = new XScrollBar
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private int _top;

    private int _sel = -1;

    private int _hot = -1;

    private Font? _bold;

    public IReadOnlyList<Row> Rows => _rows;

    public Row? SelectedRow => (_sel >= 0 && _sel < _rows.Count) ? _rows[_sel] : null;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get
        {
            return _sel;
        }
        set
        {
            _sel = Math.Clamp(value, -1, _rows.Count - 1);
            if (_sel >= 0 && _sel < _top)
            {
                _top = _sel;
            }
            else if (_sel >= _top + Capacity)
            {
                _top = _sel - Capacity + 1;
            }

            UpdateBar();
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private Font Bold => (_bold != null && _bold.Size == Font.Size) ? _bold : (_bold = new Font(Font, FontStyle.Bold));

    private int RowH => Math.Max(S(28), Font.Height + S(10));

    private int Capacity => Math.Max(1, (Height - 2) / RowH);

    public event EventHandler<int>? CheckChanged;

    public event EventHandler? SelectionChanged;

    public event EventHandler? RowDoubleClick;

    public CheckOutline()
    {
        SetStyle(ControlStyles.Selectable, value: true);
        _bar.Scroll += (object? _, ScrollEventArgs _) =>
        {
            _top = _bar.Value;
            Invalidate();
        };
        Controls.Add(_bar);
    }

    public void SetRows(List<Row> rows)
    {
        _rows = rows;
        _sel = Math.Min(_sel, rows.Count - 1);
        UpdateBar();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _bold?.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _bar.SetBounds(Width - S(12) - 1, 1, S(12), Height - 2);
        UpdateBar();
    }

    private void UpdateBar()
    {
        _bar.Maximum = Math.Max(0, _rows.Count - 1);
        _bar.LargeChange = Capacity;
        _bar.Visible = _rows.Count > Capacity;
        _top = Math.Clamp(_top, 0, Math.Max(0, _rows.Count - Capacity));
        _bar.Value = Math.Clamp(_top, 0, _bar.MaxValue);
    }

    private Rectangle BoxOf(int i, Rectangle row)
    {
        int num = S(16);
        return new Rectangle(row.Left + S(8) + _rows[i].Level * S(20), row.Top + (row.Height - num) / 2, num, num);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(theme.InputBack))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        int num = Width - 1 - (_bar.Visible ? (_bar.Width + S(2)) : 0);
        for (int i = _top; i < Math.Min(_rows.Count, _top + Capacity + 1); i++)
        {
            Rectangle rectangle = new Rectangle(1, 1 + (i - _top) * RowH, num - 1, RowH);
            if (i == _sel)
            {
                Painter.FillShape(
                    graphics,
                    ColorUtil.WithAlpha(theme.Accent, Focused ? 60 : 36),
                    Rectangle.Inflate(rectangle, -S(2), -1),
                    S(4),
                    CornerShape);
            }
            else if (i == _hot)
            {
                Painter.FillShape(graphics, theme.MenuHover, Rectangle.Inflate(rectangle, -S(2), -1), S(4), CornerShape);
            }

            Row row = _rows[i];
            Rectangle rectangle2 = BoxOf(i, rectangle);
            if (row.Checked)
            {
                Painter.FillShape(graphics, theme.Accent, rectangle2, S(3), CornerShape);
                using Pen pen = new Pen(theme.AccentText, S(1.6f));
                InlineArray3<PointF> buffer = default;
                buffer[0] = new PointF(
                    (float)rectangle2.X + (float)rectangle2.Width * 0.25f,
                    (float)rectangle2.Y + (float)rectangle2.Height * 0.52f);
                buffer[1] = new PointF(
                    (float)rectangle2.X + (float)rectangle2.Width * 0.43f,
                    (float)rectangle2.Y + (float)rectangle2.Height * 0.7f);
                buffer[2] = new PointF(
                    (float)rectangle2.X + (float)rectangle2.Width * 0.76f,
                    (float)rectangle2.Y + (float)rectangle2.Height * 0.32f);
                graphics.DrawLines(pen, buffer);
            }
            else
            {
                Painter.DrawShape(graphics, theme.TextMuted, 1.2f, rectangle2, S(3), CornerShape);
            }

            int num2 = rectangle2.Right + S(8);
            if (row.Image != null)
            {
                Painter.DrawImage(
                    graphics,
                    row.Image,
                    new Rectangle(num2, rectangle.Top + (rectangle.Height - S(16)) / 2, S(16), S(16)),
                    enabled: true);
                num2 += S(22);
            }

            TextRenderer.DrawText(
                graphics,
                row.Text,
                (row.Level == 0 && _rows.Any((Row q) => q.Level > 0)) ? Bold : Font,
                Rectangle.FromLTRB(num2, rectangle.Top, rectangle.Right - S(6), rectangle.Bottom),
                row.Checked ? theme.Text : theme.TextMuted,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
        }

        using Pen pen2 = new Pen(Focused ? theme.BorderFocused : theme.InputBorder);
        graphics.DrawRectangle(pen2, 0, 0, Width - 1, Height - 1);
    }

    private int IndexAt(int y)
    {
        int num = _top + (y - 1) / RowH;
        return (num >= 0 && num < _rows.Count) ? num : (-1);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int num = IndexAt(e.Y);
        if (num != _hot)
        {
            _hot = num;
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
        Focus();
        int num = IndexAt(e.Y);
        if (num >= 0)
        {
            if (num != _sel)
            {
                SelectedIndex = num;
            }

            Rectangle row = new Rectangle(1, 1 + (num - _top) * RowH, Width, RowH);
            if (e.Clicks == 1 && Rectangle.Inflate(BoxOf(num, row), S(4), S(4)).Contains(e.Location))
            {
                Toggle(num);
            }
            else if (e.Clicks >= 2)
            {
                RowDoubleClick?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    internal void Toggle(int i)
    {
        _rows[i].Checked = !_rows[i].Checked;
        Invalidate();
        CheckChanged?.Invoke(this, i);
    }

    protected override bool IsInputKey(Keys keyData)
    {
        Keys keys = keyData & Keys.KeyCode;
        return keys == Keys.Space || keys == Keys.Up || keys == Keys.Down || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Down)
        {
            SelectedIndex = Math.Min(_rows.Count - 1, _sel + 1);
        }
        else if (e.KeyCode == Keys.Up)
        {
            SelectedIndex = Math.Max(0, _sel - 1);
        }
        else if (e.KeyCode == Keys.Space && _sel >= 0)
        {
            Toggle(_sel);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _top -= Math.Sign(e.Delta) * 3;
        UpdateBar();
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }
}
