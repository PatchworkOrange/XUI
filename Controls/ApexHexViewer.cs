using System.ComponentModel;
using System.Text;

namespace XUI.Controls;

/// <summary>
/// A themed, scrollable hex dump viewer: offset gutter, hex columns, and an ASCII pane, with selection highlight and
/// mouse-wheel scrolling. Monospaced and timer-free. Point it at any <see cref="Data"/> buffer — handy for binary,
/// resource and file-format work.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Data), nameof(BytesPerRow), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Data))]
[Description("Scrollable hex dump viewer (offset / hex / ASCII).")]
public class XHexViewer : XControl
{
    private byte[] _data = [];
    private int _bytesPerRow = 16;
    private int _topRow;
    private int _selected = -1;
    private Font? _mono;

    public XHexViewer()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
        Size = new Size(560, 320);
    }

    protected override Size DefaultSize => new(560, 320);

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public byte[] Data
    {
        get => _data;
        set
        {
            _data = value ?? [];
            _topRow = 0;
            _selected = -1;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(16), Description("Bytes shown per row (8, 16 or 32 are typical).")]
    public int BytesPerRow
    {
        get => _bytesPerRow;
        set
        {
            _bytesPerRow = Math.Clamp(value, 4, 64);
            Invalidate();
        }
    }

    /// <summary>
    /// Load a file's bytes into the viewer.
    /// </summary>
    public void LoadFile(string path) => Data = File.ReadAllBytes(path);

    [Browsable(false)]
    public int SelectedOffset => _selected;

    private Font Mono => _mono ??= new Font("Consolas", Font.Size, FontStyle.Regular, GraphicsUnit.Point);
    private int RowCount => _data.Length == 0 ? 0 : (_data.Length + _bytesPerRow - 1) / _bytesPerRow;

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var bg = new SolidBrush(t.Surface))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var f = Mono;
        int rowH = (int)Math.Ceiling(f.GetHeight(g)) + S(2);
        int charW = (int)Math.Ceiling(g.MeasureString("0", f).Width * 0.62f);
        if (charW < 1)
        {
            charW = S(8);
        }

        int pad = S(8);
        int offsetW = charW * 9;                 // "00000000 "
        int hexX = pad + offsetW;
        int hexW = _bytesPerRow * charW * 3;
        int asciiX = hexX + hexW + charW;

        // header
        using (var hb = new SolidBrush(t.TextMuted))
        {
            g.DrawString("Offset", f, hb, pad, S(4));
            var sb = new StringBuilder();
            for (int i = 0; i < _bytesPerRow; i++)
            {
                sb.Append(i.ToString("X2")).Append(' ');
            }

            g.DrawString(sb.ToString(), f, hb, hexX, S(4));
            g.DrawString("ASCII", f, hb, asciiX, S(4));
        }

        int headerH = rowH + S(4);
        using (var pen = new Pen(t.Border))
        {
            g.DrawLine(pen, 0, headerH, Width, headerH);
        }

        int visRows = Math.Max(0, (Height - headerH) / rowH);
        int lastRow = Math.Min(RowCount, _topRow + visRows);

        using var offBrush = new SolidBrush(t.Accent);
        using var byteBrush = new SolidBrush(t.Text);
        using var zeroBrush = new SolidBrush(t.TextDisabled);
        using var asciiBrush = new SolidBrush(t.TextMuted);
        using var selBrush = new SolidBrush(t.Selection);

        for (int row = _topRow; row < lastRow; row++)
        {
            int y = headerH + (row - _topRow) * rowH + S(1);
            int rowStart = row * _bytesPerRow;
            g.DrawString(rowStart.ToString("X8"), f, offBrush, pad, y);

            var ascii = new StringBuilder();
            for (int col = 0; col < _bytesPerRow; col++)
            {
                int idx = rowStart + col;
                if (idx >= _data.Length)
                {
                    break;
                }

                byte bv = _data[idx];
                int bx = hexX + col * charW * 3;
                if (idx == _selected)
                {
                    g.FillRectangle(selBrush, bx - S(1), y, charW * 2 + S(2), rowH - S(2));
                }

                g.DrawString(bv.ToString("X2"), f, bv == 0 ? zeroBrush : byteBrush, bx, y);
                ascii.Append(bv is >= 32 and < 127 ? (char)bv : '.');
            }

            g.DrawString(ascii.ToString(), f, asciiBrush, asciiX, y);
        }

        // scrollbar hint
        if (RowCount > visRows && visRows > 0)
        {
            int trackH = Height - headerH;
            float thumb = Math.Max(S(20), trackH * (visRows / (float)RowCount));
            float ty = headerH + (trackH - thumb) * (_topRow / (float)Math.Max(1, RowCount - visRows));
            using var sb2 = new SolidBrush(t.Border);
            g.FillRectangle(sb2, Width - S(6), ty, S(4), thumb);
        }

        // footer: size + selection
        string info = _data.Length == 0
            ? "(no data)"
            : $"{_data.Length:N0} bytes" + (_selected >= 0
                ? $"   •   offset 0x{_selected:X}  ({_selected})  = 0x{_data[_selected]:X2} {_data[_selected]}"
                : "");
        using (var ib = new SolidBrush(t.TextMuted))
        {
            g.DrawString(info, Font, ib, pad, Height - Font.Height - S(2));
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        int rows = Math.Max(1, SystemInformation.MouseWheelScrollLines);
        _topRow = Math.Clamp(_topRow - Math.Sign(e.Delta) * rows, 0, Math.Max(0, RowCount - 1));
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        using var g = CreateGraphics();
        var f = Mono;
        int rowH = (int)Math.Ceiling(f.GetHeight(g)) + S(2);
        int charW = (int)Math.Ceiling(g.MeasureString("0", f).Width * 0.62f);
        if (charW < 1)
        {
            charW = S(8);
        }

        int pad = S(8);
        int offsetW = charW * 9;
        int hexX = pad + offsetW;
        int headerH = rowH + S(4);
        if (e.Y < headerH)
        {
            return;
        }

        int row = _topRow + (e.Y - headerH) / rowH;
        int col = (e.X - hexX) / (charW * 3);
        if (col < 0 || col >= _bytesPerRow)
        {
            return;
        }

        int idx = row * _bytesPerRow + col;
        _selected = idx >= 0 && idx < _data.Length ? idx : -1;
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int visRows = Math.Max(1, Height / 18);
        switch (e.KeyCode)
        {
            case Keys.Down:
                _topRow = Math.Min(_topRow + 1, Math.Max(0, RowCount - 1));
                Invalidate();
                break;
            case Keys.Up:
                _topRow = Math.Max(0, _topRow - 1);
                Invalidate();
                break;
            case Keys.PageDown:
                _topRow = Math.Min(_topRow + visRows, Math.Max(0, RowCount - 1));
                Invalidate();
                break;
            case Keys.PageUp:
                _topRow = Math.Max(0, _topRow - visRows);
                Invalidate();
                break;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _mono?.Dispose();
        }

        base.Dispose(disposing);
    }
}
