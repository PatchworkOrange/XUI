namespace XUI.Controls;

/// <summary>
/// Restricts what may be typed or pasted into an <see cref="XFlatTextBox"/>.
/// </summary>
public enum TextInputMode
{
    /// <summary>
    /// Any character (a plain flat text box).
    /// </summary>
    Any,
    /// <summary>
    /// Digits only (optionally a leading minus).
    /// </summary>
    Integer,
    /// <summary>
    /// Digits with a single decimal point (optionally a leading minus).
    /// </summary>
    Decimal,
    /// <summary>
    /// Letters and digits.
    /// </summary>
    Alphanumeric,
    /// <summary>
    /// Letters only.
    /// </summary>
    Letters,
    /// <summary>
    /// Hexadecimal digits (0-9, a-f).
    /// </summary>
    Hex,
}
