namespace XUI.Syntax;

public sealed class BlockRule
{
    public string Start { get; set; } = "";

    public string End { get; set; } = "";

    public TokenKind Kind { get; set; } = TokenKind.Comment;
}
