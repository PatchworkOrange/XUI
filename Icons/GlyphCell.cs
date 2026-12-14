namespace XUI.Icons;

/// <summary>
/// One character shown by an <see cref="XGlyphGrid"/>.
/// </summary>
public readonly record struct GlyphCell(int Code, string FontName, string? Name = null)
{
    public string Text => char.ConvertFromUtf32(Code);
    public string Hex => Code.ToString(Code > 0xFFFF ? "X5" : "X4");
}
