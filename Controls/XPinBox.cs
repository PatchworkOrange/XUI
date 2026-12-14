using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A segmented PIN / one-time-code entry: a row of single-character cells with a themed focus cell and blinking
/// caret, backspace editing and paste support. Raises <see cref="ValueChanged"/> as it fills and
/// <see cref="Completed"/> when the last cell is entered.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Mask), nameof(MaskChar), nameof(InputKind), nameof(CellGap), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Value)), DefaultEvent(nameof(Completed))]
[Description("Segmented PIN / OTP entry with per-character cells, caret and paste.")]
public class XPinBox : XControl
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly AnimatedValue _caret;
    private readonly StringBuilder _value = new();
    private int _length = 6;
    private int _cellGap = 8;
    private bool _mask;
    private char _maskChar = '●';
    private PinInputKind _inputKind = PinInputKind.Digits;

    public XPinBox()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
        TabStop = true;
        AnimationDuration = 0;
        _caret = CreateAnimation();
        _caret.Easing = Easing.Linear;
    }

    protected override Size DefaultSize => new(240, 44);

    /// <summary>
    /// Raised whenever the entered value changes.
    /// </summary>
    public event EventHandler? ValueChanged;

    /// <summary>
    /// Raised when the final cell is filled.
    /// </summary>
    public event EventHandler? Completed;

    [Category("Behavior"), DefaultValue(6), Description("Number of cells / characters.")]
    public int Length
    {
        get => _length;
        set
        {
            _length = Math.Clamp(value, 1, 16);
            if (_value.Length > _length)
            {
                _value.Length = _length;
            }

            Invalidate();
        }
    }

    [Category("Behavior")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Description("The entered characters.")]
    public string Value
    {
        get => _value.ToString();
        set
        {
            string v = Sanitize(value ?? "");
            if (v.Length > _length)
            {
                v = v[.._length];
            }

            if (v == _value.ToString())
            {
                return;
            }

            _value.Clear();
            _value.Append(v);
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Hide characters behind a mask glyph (PIN entry).")]
    public bool Mask
    {
        get => _mask;
        set
        {
            _mask = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue('●'), Description("Glyph shown for masked characters.")]
    public char MaskChar
    {
        get => _maskChar;
        set
        {
            _maskChar = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(PinInputKind.Digits), Description("Which characters are accepted.")]
    public PinInputKind InputKind
    {
        get => _inputKind;
        set
        {
            _inputKind = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(8), Description("Gap between cells in logical pixels.")]
    public int CellGap
    {
        get => _cellGap;
        set
        {
            _cellGap = Math.Max(0, value);
            Invalidate();
        }
    }

    /// <summary>
    /// True when every cell is filled.
    /// </summary>
    [Browsable(false)]
    public bool IsComplete => _value.Length >= _length;

    private bool Accepts(char c) => _inputKind switch
    {
        PinInputKind.Digits => char.IsDigit(c),
        PinInputKind.Letters => char.IsLetter(c),
        _ => char.IsLetterOrDigit(c),
    };

    private string Sanitize(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
        {
            if (Accepts(c))
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Back or Keys.Delete or Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Focused)
        {
            Focus();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Control && e.KeyCode == Keys.V)
        {
            PasteFromClipboard();
            e.Handled = true;
            return;
        }

        if (e.KeyCode is Keys.Back or Keys.Delete)
        {
            if (_value.Length > 0)
            {
                _value.Length--;
                ValueChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }

            e.Handled = true;
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        char c = e.KeyChar;
        if (char.IsControl(c))
        {
            return;
        }

        e.Handled = true;
        if (_value.Length >= _length || !Accepts(c))
        {
            return;
        }

        _value.Append(c);
        ValueChanged?.Invoke(this, EventArgs.Empty);
        if (_value.Length >= _length)
        {
            Completed?.Invoke(this, EventArgs.Empty);
        }

        Invalidate();
    }

    private void PasteFromClipboard()
    {
        try
        {
            if (!Clipboard.ContainsText())
            {
                return;
            }

            string add = Sanitize(Clipboard.GetText());
            if (add.Length == 0)
            {
                return;
            }

            int room = _length - _value.Length;
            if (room <= 0)
            {
                return;
            }

            _value.Append(add.Length > room ? add[..room] : add);
            ValueChanged?.Invoke(this, EventArgs.Empty);
            if (_value.Length >= _length)
            {
                Completed?.Invoke(this, EventArgs.Empty);
            }

            Invalidate();
        }
        catch (ExternalException)
        { /* clipboard busy */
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

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        float gap = S(_cellGap);
        float cellW = (Width - gap * (_length - 1)) / _length;
        float cellH = Height - S(2);
        if (cellW <= 1)
        {
            return;
        }

        float radius = S((float)(CornerRadius > 0 ? CornerRadius : 8));
        int active = Math.Min(_value.Length, _length - 1);
        bool caretOn = false;
        if (Focused && Enabled)
        {
            if (!_caret.IsAnimating)
            {
                _caret.AnimateTo(_caret.Target >= 1 ? 0 : 1, 1060);
            }

            caretOn = _clock.Elapsed.TotalMilliseconds % 1060 < 530;
        }

        for (int i = 0; i < _length; i++)
        {
            float x = i * (cellW + gap);
            var r = new RectangleF(x, S(1), cellW, cellH);
            bool filled = i < _value.Length;
            bool isActive = Focused && Enabled && i == active && !IsComplete;
            bool lastActive = Focused && Enabled && IsComplete && i == _length - 1;

            Color fill = Enabled ? Theme.InputBack.Or(Theme.Surface) : Theme.SurfaceAlt;
            Painter.FillShape(g, fill, r, radius, CornerShape);
            Color border = !Enabled ? Theme.Border
                : (isActive || lastActive) ? Theme.BorderFocused.Or(Theme.Accent)
                : filled ? Theme.Border.Or(Theme.InputBorder) : Theme.InputBorder.Or(Theme.Border);
            float bw = Painter.BorderPixel;
            Painter.DrawShape(g, border, bw, r, radius, CornerShape);

            if (filled)
            {
                string ch = _mask ? _maskChar.ToString() : _value[i].ToString();
                using var f = new Font(Font.FontFamily, Math.Max(10f, cellH * 0.42f), FontStyle.Bold, GraphicsUnit.Pixel);
                TextRenderer.DrawText(g, ch, f, Rectangle.Round(r), Enabled ? Theme.Text : Theme.TextDisabled,
                    TextFormatFlags.HorizontalCenter
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.SingleLine
                        | TextFormatFlags.NoPadding);
            }
            else if (isActive && caretOn)
            {
                float cx = r.X + r.Width / 2f;
                float ch2 = r.Height * 0.42f;
                using var pen = new Pen(Theme.Accent, S(1.5f));
                g.DrawLine(pen, cx, r.Y + (r.Height - ch2) / 2, cx, r.Y + (r.Height + ch2) / 2);
            }
        }
    }

    /// <summary>
    /// Clear all entered characters.
    /// </summary>
    public void Clear()
    {
        if (_value.Length == 0)
        {
            return;
        }

        _value.Clear();
        ValueChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }
}
