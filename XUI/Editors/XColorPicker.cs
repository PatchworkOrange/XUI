using System.ComponentModel;
using System.Globalization;
using XUI.Drawing;

namespace XUI.Editors;

/// <summary>
/// Color editor: swatch + editable text (#RRGGBB, #AARRGGBB, names, "r, g, b"), drop-down with Office-style theme
/// colors and shades, standard colors, recent colors, and a custom HSV square with hue and alpha bars.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ColorChanged)), DefaultProperty(nameof(Color))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Color), nameof(AllowAlpha), nameof(ShowColorName), nameof(AllowEmpty))]
[Description("Color picker with palette, recent colors, HSV and alpha.")]
public class XColorPicker : XEditBase
{
    private Color _color = Color.FromArgb(0, 103, 192);
    private bool _alpha;
    private bool _names = true;
    private bool _allowEmpty;
    internal static readonly List<Color> Recent = [];

    public XColorPicker()
    {
        RefreshText();
    }

    protected override Size DefaultSize => new(180, 34);
    protected override int LeadingWidth => S(26);
    protected override int ButtonCount => 1;
    protected override bool CreatesPopup => true;

    public event EventHandler? ColorChanged;

    [Category("Appearance"), Bindable(true)]
    public Color Color
    {
        get => _color;
        set
        {
            if (!_alpha && !value.IsEmpty)
            {
                value = Color.FromArgb(255, value);
            }

            if (value.IsEmpty && !_allowEmpty)
            {
                value = _color;
            }

            if (value.ToArgb() == _color.ToArgb() && value.IsEmpty == _color.IsEmpty)
            {
                RefreshText();
                return;
            }

            _color = value;
            RefreshText();
            Invalidate();
            ColorChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool ShouldSerializeColor() => _color.ToArgb() != Color.FromArgb(0, 103, 192).ToArgb();
    private void ResetColor() => Color = Color.FromArgb(0, 103, 192);

    [Category("Behavior"), DefaultValue(false), Description("Edit transparency (alpha channel).")]
    public bool AllowAlpha
    {
        get => _alpha;
        set
        {
            _alpha = value;
            RefreshText();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Show known color names (\"Red\") instead of hex when possible.")]
    public bool ShowColorName
    {
        get => _names;
        set
        {
            _names = value;
            RefreshText();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Allow \"No color\" (Color.Empty).")]
    public bool AllowEmpty
    {
        get => _allowEmpty;
        set => _allowEmpty = value;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => Box.Text;
        set => Commit(value);
    }

    public static string ToText(Color c, bool alpha, bool names)
    {
        if (c.IsEmpty)
        {
            return "No color";
        }

        if (names && c.A == 255)
        {
            foreach (KnownColor k in Enum.GetValues<KnownColor>())
            {
                var kc = Color.FromKnownColor(k);
                if (!kc.IsSystemColor && kc.ToArgb() == c.ToArgb() && k != KnownColor.Transparent)
                {
                    return kc.Name;
                }
            }
        }

        return alpha && c.A < 255 ? $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.R:X2}{c.G:X2}{c.B:X2}";
    }

    /// <summary>
    /// Parses #RGB, #RRGGBB, #AARRGGBB, color names, or "r, g, b[, a]".
    /// </summary>
    public static bool TryParse(string? text, out Color color)
    {
        color = Color.Empty;
        text = text?.Trim() ?? "";
        if (text.Length == 0)
        {
            return false;
        }

        if (text.StartsWith('#') || text.All(Uri.IsHexDigit) && text.Length is 6 or 8)
        {
            var h = text.TrimStart('#');
            if (h.Length == 3)
            {
                h = string.Concat(h.Select(ch => $"{ch}{ch}"));
            }

            if (h.Length is 6 or 8 && int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v))
            {
                color = h.Length == 6 ? Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255) : Color.FromArgb(v);
                return true;
            }

            return false;
        }

        var parts = text.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is 3 or 4 && parts.All(p => byte.TryParse(p, out _)))
        {
            var b = parts.Select(byte.Parse).ToArray();
            color = b.Length == 3 ? Color.FromArgb(b[0], b[1], b[2]) : Color.FromArgb(b[3], b[0], b[1], b[2]);
            return true;
        }

        var named = Color.FromName(text);
        if (named.IsKnownColor)
        {
            color = Color.FromArgb(named.ToArgb());
            return true;
        }

        return false;
    }

    private void RefreshText() => SetBoxText(ToText(_color, _alpha, _names));

    private void Commit(string? text)
    {
        if (TryParse(text, out var c))
        {
            Color = c;
        }
        else if (_allowEmpty && string.IsNullOrWhiteSpace(text))
        {
            Color = Color.Empty;
        }

        RefreshText();
    }

    protected override void OnBoxFocusChanged(bool focused)
    {
        if (!focused)
        {
            Commit(Box.Text);
        }
    }

    protected override void OnBoxKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            Commit(Box.Text);
            Box.SelectAll();
            e.SuppressKeyPress = true;
            return;
        }

        if (e.KeyCode == Keys.Escape)
        {
            RefreshText();
            e.SuppressKeyPress = true;
            return;
        }

        base.OnBoxKeyDown(e);
    }

    protected override void PaintLeading(Graphics g, Rectangle r)
    {
        var sw = new Rectangle(r.Left, (Height - S(18)) / 2, S(18), S(18));
        ColorPickerPanel.PaintSwatch(g, sw, _color, S(3f), Theme, CornerShape);
    }

    protected override void PaintButton(Graphics g, int index, Rectangle b, Color glyph, bool hot, bool pressed) =>
        Painter.Chevron(g, glyph, b, S(8f), IsDropDownOpen ? ArrowDirection.Up : ArrowDirection.Down, S(1.4f));

    protected override void OnButtonClick(int index) => ToggleDropDown();

    protected override Control? CreatePopupContent()
    {
        Commit(Box.Text);
        var panel = new ColorPickerPanel(_color, _alpha, _allowEmpty);
        panel.Picked += (_, e) =>
        {
            Color = e.Color;
            if (!e.Color.IsEmpty)
            {
                Recent.RemoveAll(c => c.ToArgb() == e.Color.ToArgb());
                Recent.Insert(0, e.Color);
                if (Recent.Count > 10)
                {
                    Recent.RemoveAt(10);
                }
            }

            if (e.Close)
            {
                CloseDropDown();
            }
        };
        return panel;
    }
}
