using System.ComponentModel;
using System.Text;

namespace XUI.Controls;

/// <summary>
/// A hex editor control: offset | 16 bytes in hex | the same bytes as characters. Only the visible rows are drawn,
/// so multi-megabyte resources scroll smoothly. Click/drag selects; type hex digits in the hex column or
/// characters in the text column. Insert toggles overwrite/insert mode; Delete/Backspace remove bytes.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(ReadOnly), nameof(TextEncoding))]
[Description("Hex editor: offset, hex bytes and characters, with caret, selection and clipboard support.")]
public class XHexEditor : XControl
{
    private byte[] _data = [];
    private readonly XScrollBar _scroll = new() { Dock = DockStyle.Right };
    private int _caret;               // byte index
    private int _anchor;              // selection anchor
    private bool _lowNibble;          // the next hex digit goes into the low nibble
    private bool _inText;             // caret in the character column
    private bool _insert;
    private int _charW = 8;
    private int _lineH = 16;

    private const int BytesPerRow = 16;

    private Encoding _textEncoding = Encoding.Latin1;

    public event EventHandler? DataChanged;
    public event EventHandler? SelectionChanged;

    public XHexEditor()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        BackColor = Theme.Window;
        ForeColor = Theme.Text;
        Controls.Add(_scroll);
        _scroll.Scroll += ScrollBar_Scroll;
        Cursor = Cursors.IBeam;
    }

    private void ScrollBar_Scroll(object? sender, ScrollEventArgs e) => Invalidate();

    [Category("Behavior"), DefaultValue(false), Description("Gets or sets whether the data can be edited.")]
    public bool ReadOnly
 { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public byte[] Data
    {
        get => _data;
        set
        {
            _data = value ?? [];
            _caret = _anchor = 0;
            _lowNibble = false;
            UpdateScroll();
            Invalidate();
        }
    }

    public int SelectionStart => Math.Min(_caret, _anchor);
    public int SelectionLength => Math.Abs(_caret - _anchor) + (_data.Length > 0 ? 1 : 0);
    public bool InsertMode => _insert;

    /// <summary>
    /// How bytes are shown in the character column (Latin-1 by default; any single-byte code page works).
    /// </summary>
    [Category("Appearance"), Description("How bytes are shown in the character column.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Encoding TextEncoding
    {
        get => _textEncoding;
        set
        {
            _textEncoding = value;
            Invalidate();
        }
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        var sz = TextRenderer.MeasureText("0000000000", Font, Size.Empty, TextFormatFlags.NoPadding);
        _charW = Math.Max(1, sz.Width / 10);
        _lineH = sz.Height + 2;
        UpdateScroll();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateScroll();
    }

    private int Rows => (_data.Length + BytesPerRow) / BytesPerRow;
    private int VisibleRows => Math.Max(1, ClientSize.Height / _lineH);
    private int HexX => 10 * _charW;
    private int TextX => HexX + (BytesPerRow * 3 + 2) * _charW;

    private void UpdateScroll()
    {
        _scroll.Minimum = 0;
        _scroll.Maximum = Math.Max(0, Rows - 1);
        _scroll.LargeChange = VisibleRows;
        _scroll.SmallChange = 1;
        if (_scroll.Value > Math.Max(0, _scroll.Maximum - _scroll.LargeChange + 1))
        {
            _scroll.Value = Math.Max(0, _scroll.Maximum - _scroll.LargeChange + 1);
        }
    }

    private int ColumnX(int col) => HexX + (col * 3 + (col >= 8 ? 1 : 0)) * _charW;

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        int first = _scroll.Value;
        int last = Math.Min(Rows, first + VisibleRows + 1);
        int selA = SelectionStart;
        int selB = selA + SelectionLength - 1;
        var gray = Theme.TextMuted;
        var selBack = Focused ? Theme.Accent : Theme.SurfaceHover;
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        using var guide = new Pen(Theme.Border);
        g.DrawLine(guide, HexX - _charW / 2, 0, HexX - _charW / 2, Height);
        g.DrawLine(guide, TextX - _charW, 0, TextX - _charW, Height);
        var chars = new byte[1];
        for (int row = first; row < last; row++)
        {
            int y = (row - first) * _lineH;
            TextRenderer.DrawText(g, (row * BytesPerRow).ToString("X8"), Font, new Point(0, y), gray, flags);
            for (int col = 0; col < BytesPerRow; col++)
            {
                int i = row * BytesPerRow + col;
                if (i >= _data.Length)
                {
                    break;
                }

                bool sel = i >= selA && i <= selB && _data.Length > 0;
                var hexRect = new Rectangle(ColumnX(col), y, _charW * 2, _lineH);
                var txtRect = new Rectangle(TextX + col * _charW, y, _charW, _lineH);
                if (sel)
                {
                    using var b = new SolidBrush(selBack);
                    g.FillRectangle(b, hexRect);
                    g.FillRectangle(b, txtRect);
                }

                var fore = sel ? Theme.AccentText : _data[i] == 0 ? gray : ForeColor;
                TextRenderer.DrawText(g, _data[i].ToString("X2"), Font, hexRect.Location, fore, flags);
                byte v = _data[i];
                char c;
                if (v < 0x20 || v == 0x7F)
                {
                    c = '·';
                }
                else
                {
                    chars[0] = v;
                    c = _textEncoding.GetString(chars)[0];
                    if (char.IsControl(c))
                    {
                        c = '·';
                    }
                }

                TextRenderer.DrawText(g, c.ToString(), Font, txtRect.Location, fore, flags);
            }
        }

        // Caret.
        if (Focused)
        {
            int crow = _caret / BytesPerRow - first;
            int ccol = _caret % BytesPerRow;
            if (crow >= 0 && crow <= VisibleRows)
            {
                int x = _inText ? TextX + ccol * _charW : ColumnX(ccol) + (_lowNibble ? _charW : 0);
                int y = crow * _lineH;
                using var p = new Pen(ForeColor, 2);
                if (_insert)
                {
                    g.DrawLine(p, x, y, x, y + _lineH - 1);
                }
                else
                {
                    g.DrawLine(p, x, y + _lineH - 2, x + _charW, y + _lineH - 2);
                }
            }
        }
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

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        int v = _scroll.Value - Math.Sign(e.Delta) * 3;
        _scroll.Value = Math.Clamp(v, 0, Math.Max(0, _scroll.Maximum - _scroll.LargeChange + 1));
        Invalidate();
    }

    private int HitTest(Point p, out bool inText)
    {
        int row = _scroll.Value + p.Y / _lineH;
        int col;
        inText = p.X >= TextX - _charW / 2;
        if (inText)
        {
            col = (p.X - TextX) / _charW;
        }
        else
        {
            int x = p.X - HexX;
            if (x > 8 * 3 * _charW)
            {
                x -= _charW;
            }

            col = x / (3 * _charW);
        }

        col = Math.Clamp(col, 0, BytesPerRow - 1);
        return Math.Clamp(row * BytesPerRow + col, 0, Math.Max(0, _data.Length - 1));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        int i = HitTest(e.Location, out _inText);
        _caret = i;
        if ((ModifierKeys & Keys.Shift) == 0)
        {
            _anchor = i;
        }

        _lowNibble = false;
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _caret = HitTest(e.Location, out _);
        EnsureVisible();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left
            or Keys.Right
            or Keys.Up
            or Keys.Down
            or Keys.PageUp
            or Keys.PageDown
            or Keys.Home
            or Keys.End
            or Keys.Tab
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        bool shift = e.Shift;
        int move = e.KeyCode switch
        {
            Keys.Left => -1,
            Keys.Right => 1,
            Keys.Up => -BytesPerRow,
            Keys.Down => BytesPerRow,
            Keys.PageUp => -BytesPerRow * VisibleRows,
            Keys.PageDown => BytesPerRow * VisibleRows,
            _ => 0,
        };
        if (move != 0)
        {
            MoveCaret(_caret + move, shift);
            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Home:
                MoveCaret(e.Control ? 0 : _caret - _caret % BytesPerRow, shift);
                e.Handled = true;
                return;
            case Keys.End:
                MoveCaret(
                    e.Control ? _data.Length - 1 : Math.Min(_data.Length - 1, _caret - _caret % BytesPerRow + BytesPerRow - 1),
                    shift);
                e.Handled = true;
                return;
            case Keys.Tab:
                _inText = !_inText;
                _lowNibble = false;
                Invalidate();
                e.Handled = true;
                return;
            case Keys.Insert:
                _insert = !_insert;
                Invalidate();
                SelectionChanged?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                return;
            case Keys.Delete:
            case Keys.Back:
                if (!ReadOnly && _data.Length > 0)
                {
                    int start = SelectionStart;
                    int len = SelectionLength;
                    if (e.KeyCode == Keys.Back && len == 1 && start > 0 && _caret == _anchor)
                    {
                        start--;
                    }

                    var list = _data.ToList();
                    list.RemoveRange(start, Math.Min(len, list.Count - start));
                    _data = [.. list];
                    _caret = _anchor = Math.Clamp(start, 0, Math.Max(0, _data.Length - 1));
                    Changed();
                }

                e.Handled = true;
                return;
        }

        if (e.Control && e.KeyCode == Keys.A)
        {
            _anchor = 0;
            _caret = Math.Max(0, _data.Length - 1);
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.C)
        {
            CopySelection();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.V && !ReadOnly)
        {
            PasteHex();
            e.Handled = true;
        }
    }

    private void MoveCaret(int to, bool extend)
    {
        _caret = Math.Clamp(to, 0, Math.Max(0, _data.Length - 1));
        if (!extend)
        {
            _anchor = _caret;
        }

        _lowNibble = false;
        EnsureVisible();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void GoTo(int offset) => MoveCaret(offset, false);

    public void Select(int start, int length)
    {
        _anchor = Math.Clamp(start, 0, Math.Max(0, _data.Length - 1));
        _caret = Math.Clamp(start + Math.Max(1, length) - 1, 0, Math.Max(0, _data.Length - 1));
        EnsureVisible();
        Invalidate();
    }

    private void EnsureVisible()
    {
        int row = _caret / BytesPerRow;
        if (row < _scroll.Value)
        {
            _scroll.Value = row;
        }
        else if (row >= _scroll.Value + VisibleRows)
        {
            _scroll.Value = Math.Min(_scroll.Maximum, row - VisibleRows + 1);
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (ReadOnly || e.KeyChar < ' ')
        {
            return;
        }

        if (_inText)
        {
            byte[] b = _textEncoding.GetBytes(e.KeyChar.ToString());
            if (b.Length != 1)
            {
                return;
            }

            WriteByte(b[0], whole: true);
        }
        else
        {
            int nib = Uri.IsHexDigit(e.KeyChar) ? Convert.ToInt32(e.KeyChar.ToString(), 16) : -1;
            if (nib < 0)
            {
                return;
            }

            if (!_lowNibble)
            {
                if (_insert || _data.Length == 0)
                {
                    InsertAt(_caret, 0);
                }

                _data[_caret] = (byte)((nib << 4) | (_data[_caret] & 0x0F));
                _lowNibble = true;
            }
            else
            {
                _data[_caret] = (byte)((_data[_caret] & 0xF0) | nib);
                _lowNibble = false;
                if (_caret < _data.Length - 1 || _insert)
                {
                    _caret++;
                }

                if (_caret >= _data.Length)
                {
                    InsertAt(_caret, 0, keepCaret: true);
                }
            }

            _anchor = _caret;
            Changed();
        }

        e.Handled = true;
    }

    private void WriteByte(byte v, bool whole)
    {
        if (_insert || _data.Length == 0)
        {
            InsertAt(_caret, v);
        }
        else
        {
            _data[_caret] = v;
        }

        if (whole && _caret < _data.Length - 1)
        {
            _caret++;
        }

        _anchor = _caret;
        _lowNibble = false;
        Changed();
    }

    private void InsertAt(int index, byte v, bool keepCaret = false)
    {
        index = Math.Clamp(index, 0, _data.Length);
        var n = new byte[_data.Length + 1];
        Array.Copy(_data, 0, n, 0, index);
        n[index] = v;
        Array.Copy(_data, index, n, index + 1, _data.Length - index);
        _data = n;
        if (!keepCaret)
        {
            _caret = index;
        }

        UpdateScroll();
    }

    private void Changed()
    {
        EnsureVisible();
        Invalidate();
        DataChanged?.Invoke(this, EventArgs.Empty);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public byte[] SelectedBytes() => _data.Length == 0
        ? []
        : _data.AsSpan(SelectionStart, Math.Min(SelectionLength, _data.Length - SelectionStart)).ToArray();

    public void CopySelection()
    {
        var b = SelectedBytes();
        if (b.Length == 0)
        {
            return;
        }

        Clipboard.SetText(_inText ? _textEncoding.GetString(b) : Convert.ToHexString(b));
    }

    /// <summary>
    /// Pastes hex text ("4D 5A 90 00" or "4d5a9000") over / into the data at the caret.
    /// </summary>
    public void PasteHex()
    {
        if (!Clipboard.ContainsText())
        {
            return;
        }

        string t = Clipboard.GetText();
        byte[] bytes;
        string hex = new string(t.Where(Uri.IsHexDigit).ToArray());
        if (!_inText && hex.Length > 0 && hex.Length % 2 == 0 && t.All(c => Uri.IsHexDigit(c) || char.IsWhiteSpace(c) || c == ','))
        {
            bytes = Convert.FromHexString(hex);
        }
        else
        {
            bytes = _textEncoding.GetBytes(t);
        }

        int at = _caret;
        if (_insert || at >= _data.Length)
        {
            var list = _data.ToList();
            list.InsertRange(Math.Min(at, list.Count), bytes);
            _data = [.. list];
        }
        else
        {
            if (at + bytes.Length > _data.Length)
            {
                Array.Resize(ref _data, at + bytes.Length);
            }

            bytes.CopyTo(_data, at);
        }

        _caret = _anchor = Math.Min(_data.Length - 1, at + bytes.Length);
        UpdateScroll();
        Changed();
    }
}
