namespace XUI.Syntax;

public readonly record struct Token(int Start, int Length, TokenKind Kind);
