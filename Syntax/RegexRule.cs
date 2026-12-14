namespace XUI.Syntax;

public sealed class RegexRule
{
    public string Pattern { get; set; } = "";

    public TokenKind Kind
 { get; set; }

    public bool LineStart
 { get; set; }

    public bool IgnoreCase
 { get; set; }
}
