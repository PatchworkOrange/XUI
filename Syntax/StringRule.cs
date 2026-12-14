namespace XUI.Syntax;

public sealed class StringRule
{
    public string Start { get; set; } = "\"";

    public string End { get; set; } = "\"";

    public string Escape { get; set; } = "\\";

    public bool DoubledEndEscapes
 { get; set; }

    public bool Multiline
 { get; set; }

    public string Prefixes { get; set; } = "";

    public TokenKind Kind { get; set; } = TokenKind.String;
}
