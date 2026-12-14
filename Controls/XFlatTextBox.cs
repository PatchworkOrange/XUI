using System.ComponentModel;
using System.Text;

namespace XUI.Controls;

/// <summary>
/// A flat, themed single-line text box that looks and behaves exactly like <see cref="XTextBox"/> — the same
/// rounded themed border as the IP address box, placeholder, optional icon and clear button — and adds an
/// <see cref="InputMode"/> that filters entry to numbers, decimals, letters, alphanumerics or hex. Both typing and
/// pasting are filtered. Leave <see cref="InputMode"/> at <see cref="TextInputMode.Any"/> for a plain flat text box.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(InputMode))]
[Description("Flat themed text box with an optional numeric / decimal / alphanumeric / hex input filter.")]
public class XFlatTextBox : XTextBox
{
    private TextInputMode _mode = TextInputMode.Any;
    private bool _filtering;

    [Category("Behavior"), DefaultValue(TextInputMode.Any)]
    [Description("Restricts what can be typed or pasted: Any, Integer, Decimal, Alphanumeric, Letters or Hex.")]
    public TextInputMode InputMode
    {
        get => _mode;
        set
        {
            _mode = value;
            if (value != TextInputMode.Any)
            {
                Sanitize();
            }
        }
    }

    /// <summary>
    /// The value parsed as a number for Integer/Decimal modes, or null when the text isn't numeric.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double? NumericValue => double.TryParse(Text, out var v) ? v : null;

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (_mode != TextInputMode.Any && !char.IsControl(e.KeyChar) && !Allowed(e.KeyChar, Text ?? ""))
        {
            e.Handled = true;
        }

        base.OnKeyPress(e);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (_mode != TextInputMode.Any && !_filtering)
        {
            Sanitize();
        }
    }

    /// <summary>
    /// Strip any characters not allowed by the current mode (handles pasted text).
    /// </summary>
    private void Sanitize()
    {
        string current = Text ?? "";
        var sb = new StringBuilder(current.Length);
        foreach (char c in current)
        {
            if (Allowed(c, sb.ToString()))
            {
                sb.Append(c);
            }
        }

        string cleaned = sb.ToString();
        if (cleaned == current)
        {
            return;
        }

        _filtering = true;
        int removed = current.Length - cleaned.Length;
        int caret = Math.Max(0, SelectionStart - removed);
        Text = cleaned;
        try
        {
            SelectionStart = Math.Min(caret, cleaned.Length);
        }
        catch
        { /* ignore */
        }

        _filtering = false;
    }

    private bool Allowed(char c, string soFar) => _mode switch
    {
        TextInputMode.Integer => char.IsDigit(c) || (c == '-' && !soFar.Contains('-')),
        TextInputMode.Decimal => char.IsDigit(c) || (c == '.' && !soFar.Contains('.')) || (c == '-' && !soFar.Contains('-')),
        TextInputMode.Alphanumeric => char.IsLetterOrDigit(c),
        TextInputMode.Letters => char.IsLetter(c),
        TextInputMode.Hex => Uri.IsHexDigit(c),
        _ => true,
    };
}
