using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Spreadsheet;

internal sealed class PickList : XControl
{
    private List<PickItem> _items = new List<PickItem>();

    private readonly XScrollBar _bar = new XScrollBar
    {
        Orientation = Orientation.Vertical
    };

    private int _top;

    private int _selected = -1;

    public IReadOnlyList<PickItem> Items => _items;

    public int RowHeight => Math.Max(S(22), Font.Height + S(6));

    private int Capacity => Math.Max(1, (Height - 2) / RowHeight);

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get
        {
            return _selected;
        }
        set
        {
            _selected = Math.Clamp(value, -1, _items.Count - 1);
            if (_selected >= 0)
            {
                if (_selected < _top)
                {
                    _top = _selected;
                }
                else if (_selected >= _top + Capacity)
                {
                    _top = _selected - Capacity + 1;
                }
            }

            UpdateBar();
            Invalidate();
        }
    }

    public event EventHandler? Picked;

    public PickList()
    {
        SetStyle(ControlStyles.Selectable, value: false);
        _bar.Scroll += (object? _, ScrollEventArgs _) =>
        {
            _top = _bar.Value;
            Invalidate();
        };
        Controls.Add(_bar);
    }

    public void SetItems(List<PickItem> items)
    {
        _items = items;
        _top = 0;
        _selected = ((items.Count <= 0) ? (-1) : 0);
        UpdateBar();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _bar.SetBounds(Width - S(11) - 1, 1, S(11), Height - 2);
        UpdateBar();
    }

    private void UpdateBar()
    {
        _bar.Maximum = Math.Max(0, _items.Count - 1);
        _bar.LargeChange = Capacity;
        _bar.Visible = _items.Count > Capacity;
        _top = Math.Clamp(_top, 0, Math.Max(0, _items.Count - Capacity));
        _bar.Value = Math.Clamp(_top, 0, _bar.MaxValue);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(theme.MenuBack))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        int rowHeight = RowHeight;
        int num = Width - 1 - (_bar.Visible ? (_bar.Width + S(2)) : 0);
        for (int i = _top; i < Math.Min(_items.Count, _top + Capacity + 1); i++)
        {
            Rectangle rect = new Rectangle(1, 1 + (i - _top) * rowHeight, num - 1, rowHeight);
            if (i == _selected)
            {
                using SolidBrush brush2 = new SolidBrush(theme.MenuHover);
                graphics.FillRectangle(brush2, rect);
            }

            PickItem pickItem = _items[i];
            Rectangle bounds = Rectangle.FromLTRB(rect.Left + S(8), rect.Top, rect.Right - S(6), rect.Bottom);
            if (pickItem.Detail.Length > 0)
            {
                Rectangle rectangle = new Rectangle(bounds.Left, rect.Top + (rowHeight - S(16)) / 2, S(16), S(16));
                Painter.FillShape(
                    graphics,
                    ColorUtil.WithAlpha(pickItem.IsName ? theme.Success : theme.Accent, 40),
                    rectangle,
                    S(3),
                    CornerShape);
                TextRenderer.DrawText(
                    graphics,
                    pickItem.IsName ? "N" : "ƒ",
                    Font,
                    rectangle,
                    pickItem.IsName ? theme.Success : theme.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                bounds.X += S(22);
                bounds.Width -= S(22);
            }

            TextRenderer.DrawText(
                graphics,
                pickItem.Text,
                Font,
                bounds,
                theme.Text,
                TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.PreserveGraphicsClipping);
            if (pickItem.IsName)
            {
                TextRenderer.DrawText(
                    graphics,
                    pickItem.Detail,
                    Font,
                    bounds,
                    theme.TextMuted,
                    TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPrefix
                        | TextFormatFlags.Right
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.PreserveGraphicsClipping);
            }
        }

        using Pen pen = new Pen(theme.MenuBorder);
        graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int num = _top + (e.Y - 1) / RowHeight;
        if (num < _items.Count && num != _selected && e.X < Width - (_bar.Visible ? _bar.Width : 0))
        {
            _selected = num;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int num = _top + (e.Y - 1) / RowHeight;
        if (e.Button == MouseButtons.Left && num >= 0 && num < _items.Count)
        {
            _selected = num;
            Picked?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _top -= Math.Sign(e.Delta) * 3;
        UpdateBar();
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData)
    {
        Keys keys = keyData & Keys.KeyCode;
        return keys == Keys.Return || keys == Keys.Up || keys == Keys.Down || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Down)
        {
            SelectedIndex = Math.Min(_items.Count - 1, _selected + 1);
        }
        else if (e.KeyCode == Keys.Up)
        {
            SelectedIndex = Math.Max(0, _selected - 1);
        }
        else if (e.KeyCode == Keys.Return && _selected >= 0)
        {
            Picked?.Invoke(this, EventArgs.Empty);
        }
    }
}
