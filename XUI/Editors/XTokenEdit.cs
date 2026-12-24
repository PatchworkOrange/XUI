using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Editors;

/// <summary>
/// Tag / token input: type and press Enter, comma or semicolon to add; Backspace removes the last token;
/// click × to remove. Optional suggestions, duplicate rules, max count, and automatic height.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(TokensChanged)), DefaultProperty(nameof(Tokens))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Tokens), nameof(PlaceholderText), nameof(AllowDuplicates), nameof(MaxTokens), nameof(AutoHeight))]
[Description("Token / tag input with suggestions.")]
public class XTokenEdit : XControl
{
    private readonly List<string> _tokens = [];
    private readonly TextBox _input = new() { BorderStyle = BorderStyle.None };
    private readonly List<(Rectangle Chip, Rectangle Close)> _chipRects = [];
    private bool _allowDuplicates;
    private bool _autoHeight = true;
    private int _maxTokens;
    private int _hotChip = -1;
    private int _hotClose = -1;
    private int _radius = 4;
    private string[] _suggestions = [];
    private Color _chipBack;
    private Color _chipFore;

    public XTokenEdit()
    {
        _input.KeyDown += InputKeyDown;
        _input.KeyPress += (_, e) =>
        {
            if (e.KeyChar is ',' or ';')
            {
                CommitInput();
                e.Handled = true;
            }
        };
        _input.GotFocus += (_, _) => Invalidate();
        _input.LostFocus += (_, _) =>
        {
            CommitInput();
            Invalidate();
        };
        _input.TextChanged += (_, _) => LayoutTokens();
        Controls.Add(_input);
        SetStyle(ControlStyles.Selectable, true);
        Cursor = Cursors.IBeam;
        ApplyColors();
    }

    protected override Size DefaultSize => new(260, 36);

    public event EventHandler? TokensChanged;
    public event EventHandler<TokenAddingEventArgs>? TokenAdding;

    [Category("Data"), Description("The tokens.")]
    public string[] Tokens
    {
        get => _tokens.ToArray();
        set
        {
            _tokens.Clear();
            _tokens.AddRange(value ?? []);
            LayoutTokens();
            TokensChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool ShouldSerializeTokens() => _tokens.Count > 0;
    private void ResetTokens() => Tokens = [];

    [Category("Behavior"), DefaultValue(false)]
    public bool AllowDuplicates
    {
        get => _allowDuplicates;
        set => _allowDuplicates = value;
    }

    [Category("Behavior"), DefaultValue(0), Description("0 = unlimited.")]
    public int MaxTokens
    {
        get => _maxTokens;
        set => _maxTokens = Math.Max(0, value);
    }

    [Category("Layout"), DefaultValue(true), Description("Grow the height to fit all tokens.")]
    public bool AutoHeight
    {
        get => _autoHeight;
        set
        {
            _autoHeight = value;
            LayoutTokens();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    public string PlaceholderText
    {
        get => _input.PlaceholderText;
        set => _input.PlaceholderText = value ?? "";
    }

    [Category("Appearance"), DefaultValue(4)]
    public override int CornerRadius
    {
        get => _radius;
        set
        {
            _radius = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Behavior"), Description("Suggestions offered while typing.")]
    public string[] Suggestions
    {
        get => _suggestions;
        set
        {
            _suggestions = value ?? [];
            var src = new AutoCompleteStringCollection();
            src.AddRange(_suggestions);
            _input.AutoCompleteCustomSource = src;
            _input.AutoCompleteSource = AutoCompleteSource.CustomSource;
            _input.AutoCompleteMode = _suggestions.Length > 0 ? AutoCompleteMode.SuggestAppend : AutoCompleteMode.None;
        }
    }

    private bool ShouldSerializeSuggestions() => _suggestions.Length > 0;
    private void ResetSuggestions() => Suggestions = [];

    [Category("Colors")]
    public Color ChipBackColor
    {
        get => _chipBack;
        set
        {
            _chipBack = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color ChipForeColor
    {
        get => _chipFore;
        set
        {
            _chipFore = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeChipBackColor() => !_chipBack.IsEmpty;
    private bool ShouldSerializeChipForeColor() => !_chipFore.IsEmpty;
    private void ResetChipBackColor() => ChipBackColor = Color.Empty;
    private void ResetChipForeColor() => ChipForeColor = Color.Empty;

    /// <summary>
    /// Adds a token (raises TokenAdding). Returns false if rejected.
    /// </summary>
    public bool AddToken(string text)
    {
        text = text.Trim();
        if (text.Length == 0 || (_maxTokens > 0 && _tokens.Count >= _maxTokens))
        {
            return false;
        }

        var e = new TokenAddingEventArgs(text);
        TokenAdding?.Invoke(this, e);
        if (e.Cancel || e.Text.Trim().Length == 0)
        {
            return false;
        }

        if (!_allowDuplicates && _tokens.Contains(e.Text.Trim(), StringComparer.CurrentCultureIgnoreCase))
        {
            return false;
        }

        _tokens.Add(e.Text.Trim());
        LayoutTokens();
        TokensChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void RemoveToken(int index)
    {
        if (index < 0 || index >= _tokens.Count)
        {
            return;
        }

        _tokens.RemoveAt(index);
        LayoutTokens();
        TokensChanged?.Invoke(this, EventArgs.Empty);
    }

    private void CommitInput()
    {
        if (_input.Text.Trim().Length == 0)
        {
            return;
        }

        if (AddToken(_input.Text))
        {
            _input.Clear();
        }
    }

    private void InputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            CommitInput();
            e.SuppressKeyPress = true;
        }
        else if (e.KeyCode == Keys.Back && _input.TextLength == 0 && _tokens.Count > 0)
        {
            RemoveToken(_tokens.Count - 1);
            e.SuppressKeyPress = true;
        }
    }

    private void ApplyColors()
    {
        _input.BackColor = Theme.InputBack;
        _input.ForeColor = Theme.Text;
    }

    protected override void OnThemeChanged()
    {
        ApplyColors();
        base.OnThemeChanged();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutTokens();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _input.Font = Font;
        LayoutTokens();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        LayoutTokens();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _input.Focus();
    }

    private int ChipH => Font.Height + S(8);

    private void LayoutTokens()
    {
        _chipRects.Clear();
        int pad = S(6);
        int gap = S(4);
        int x = pad;
        int y = pad;
        int ch = ChipH;
        int maxX = Width - pad;
        using (var g = CreateGraphics())
        {
            foreach (var t in _tokens)
            {
                // text + left padding (10) + close button (20) + gaps
                int w = Math.Min(maxX - pad, TextRenderer.MeasureText(g, t, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(40));
                if (x + w > maxX && x > pad)
                {
                    x = pad;
                    y += ch + gap;
                }

                var r = new Rectangle(x, y, w, ch);
                _chipRects.Add((r, new Rectangle(r.Right - S(20), r.Top + (ch - S(16)) / 2, S(16), S(16))));
                x += w + gap;
            }
        }

        int inputW = Math.Max(S(60), TextRenderer.MeasureText(_input.Text + "WW", Font).Width);
        if (x + inputW > maxX && x > pad)
        {
            x = pad;
            y += ch + gap;
        }

        int ih = _input.PreferredHeight;
        _input.SetBounds(x + S(2), y + (ch - ih) / 2, Math.Max(S(40), maxX - x - S(2)), ih);
        if (_autoHeight)
        {
            int h = y + ch + pad;
            if (Height != h && IsHandleCreated)
            {
                Height = Math.Max(h, S(34));
            }
        }

        Invalidate();
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        bool focus = _input.Focused;
        var border = focus ? t.BorderFocused : IsHovered ? t.BorderHover : t.InputBorder;
        var r = new RectangleF(0, 0, Width, Height);
        Painter.FillShape(g, t.InputBack, r, S((float)_radius), CornerShape);
        Painter.DrawShape(g, border, S(1f), r, S((float)_radius), CornerShape);
        var chipBack = _chipBack.Or(ColorUtil.WithAlpha(t.Accent, 55));
        var chipFore = _chipFore.Or(t.Text);
        for (int i = 0; i < _chipRects.Count && i < _tokens.Count; i++)
        {
            var (chip, close) = _chipRects[i];
            Painter.FillShape(
                g,
                i == _hotChip ? ColorUtil.Blend(chipBack, t.Accent, 0.25f) : chipBack,
                chip,
                chip.Height / 2f,
                CornerShape);
            TextRenderer.DrawText(g, _tokens[i], Font, Rectangle.FromLTRB(
                chip.Left + S(10),
                chip.Top,
                close.Left - S(2),
                chip.Bottom), chipFore,
                TextFormatFlags.VerticalCenter
                    | TextFormatFlags.Left
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix
                    | TextFormatFlags.NoPadding);
            if (i == _hotClose)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 40), close, close.Width / 2f, CornerShape);
            }

            Painter.CloseGlyph(g, chipFore, close, S(7f), S(1.2f));
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int chip = _chipRects.FindIndex(c => c.Chip.Contains(e.Location));
        int close = _chipRects.FindIndex(c => c.Close.Contains(e.Location));
        Cursor = close >= 0 ? Cursors.Hand : chip >= 0 ? Cursors.Default : Cursors.IBeam;
        if (chip != _hotChip || close != _hotClose)
        {
            _hotChip = chip;
            _hotClose = close;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int close = _chipRects.FindIndex(c => c.Close.Contains(e.Location));
        if (close >= 0)
        {
            RemoveToken(close);
        }

        _input.Focus();
    }
}
